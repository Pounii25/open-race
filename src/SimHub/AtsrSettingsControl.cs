using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml;
using SimHub.Plugins;

namespace OpenRace;

internal sealed class AtsrSettingsControl : UserControl
{
    private readonly SimHubPlugin plugin;
    private readonly PluginManager pluginManager;
    private readonly ComboBox layouts = CreateLayoutPicker();
    private readonly ComboBox previewLayouts = CreateLayoutPicker();
    private readonly ComboBox language = new ComboBox
    {
        MinWidth = 110, MinHeight = 32, Padding = new Thickness(10, 4, 10, 4)
    };
    private readonly Label languageLabel;
    private readonly Label layoutLabel;
    private readonly Label previewLayoutLabel;
    private readonly WheelPreviewControl preview = new WheelPreviewControl();
    private readonly TextBlock wheelDescription = CreateDescription();
    private readonly TextBlock previewDescription = CreateDescription();
    private readonly Button apply = new Button { Padding = new Thickness(12, 4, 12, 4) };
    private readonly TextBlock status = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock previewStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly DispatcherTimer refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer previewTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly byte[] wheelFrame = new byte[ButtonFrame.Size];
    private readonly IList?[] previewLayers = new IList?[AtsrColors.LayerSuffixes.Length];
    private readonly uint?[] rpmAndFlagColors = new uint?[AtsrColors.RevAndFlagLedCount];
    private string[] shownDevices = Array.Empty<string>();
    private string? shownSetting;
    private string? shownPreviewSetting;
    private string? previewSource;
    private bool english;
    private bool? shownEnglish;
    private Feedback feedbackState;

    private enum Feedback { None, Saved, LayoutSaveFailed, LanguageSaveFailed }

    public AtsrSettingsControl(SimHubPlugin plugin, PluginManager pluginManager)
    {
        this.plugin = plugin;
        this.pluginManager = pluginManager;
        english = plugin.IsPageInEnglish();
        FontSize = 15;

        var panel = new StackPanel { Margin = new Thickness(20) };
        var topRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        languageLabel = new Label { Target = language, VerticalAlignment = VerticalAlignment.Center };
        language.Items.Add("Italiano");
        language.Items.Add("English");
        language.SelectedIndex = english ? 1 : 0;
        topRow.Children.Add(languageLabel);
        topRow.Children.Add(language);
        panel.Children.Add(topRow);

        preview.Margin = new Thickness(0, 24, 0, 48);
        panel.Children.Add(preview);
        panel.Children.Add(wheelDescription);
        panel.Children.Add(previewDescription);
        layoutLabel = AddLayoutPicker(panel, layouts, status);
        previewLayoutLabel = AddLayoutPicker(panel, previewLayouts, previewStatus);
        apply.HorizontalAlignment = HorizontalAlignment.Left;
        panel.Children.Add(apply);
        feedback.Margin = new Thickness(0, 4, 0, 0);
        panel.Children.Add(feedback);
        Content = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };

        LocalizePage();
        language.SelectionChanged += (_, _) => ChangeLanguage();
        layouts.SelectionChanged += (_, _) => SetFeedback(Feedback.None);
        previewLayouts.SelectionChanged += (_, _) => SetFeedback(Feedback.None);
        apply.Click += (_, _) => Apply();
        refreshTimer.Tick += (_, _) => Refresh();
        previewTimer.Tick += (_, _) => RefreshPreview();
        Loaded += (_, _) => UpdateTimers();
        IsVisibleChanged += (_, _) => UpdateTimers();
        Unloaded += (_, _) => StopTimers();
    }

    private static ComboBox CreateLayoutPicker() => new ComboBox
    {
        HorizontalAlignment = HorizontalAlignment.Left,
        MinWidth = 220,
        MaxWidth = 340,
        MinHeight = 32,
        Padding = new Thickness(10, 4, 10, 4)
    };

    private static TextBlock CreateDescription() =>
        new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };

    private static void SetDescription(TextBlock text, string title, string description)
    {
        text.Inlines.Clear();
        text.Inlines.Add(new Bold(new Run(title)));
        text.Inlines.Add(new Run(description));
    }

    private static Label AddLayoutPicker(Panel panel, ComboBox picker, TextBlock layoutStatus)
    {
        var label = new Label { Target = picker, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(label);
        panel.Children.Add(picker);
        layoutStatus.Margin = new Thickness(0, 4, 0, 12);
        panel.Children.Add(layoutStatus);
        return label;
    }

    private string Text(string italian, string englishText) => english ? englishText : italian;

    private void LocalizePage()
    {
        Language = XmlLanguage.GetLanguage(english ? "en" : "it");
        languageLabel.Content = Text("Lingua", "Language");
        layoutLabel.Content = Text("Layout ATSR del volante", "Wheel ATSR layout");
        previewLayoutLabel.Content = Text("Layout ATSR RPM e bandiere (solo anteprima)", "RPM and flag ATSR layout (preview only)");
        apply.Content = Text("Applica", "Apply");
        AutomationProperties.SetName(preview, Text("Anteprima dei LED del Forte Formula Pro", "Forte Formula Pro LED preview"));
        SetDescription(wheelDescription, Text("Volante fisico e anteprima.", "Physical wheel and preview."),
            Text(" Scegli il layout ATSR del volante per inviare tramite RaceHub i colori e gli effetti di pulsanti, switch e rotary al volante fisico. La stessa scelta alimenta l’anteprima di questa pagina.",
                 " Choose the wheel ATSR layout to send button, switch and rotary LED colors and effects to the physical wheel via RaceHub. The same layout drives the preview on this page."));
        SetDescription(previewDescription, Text("RPM e bandiere, solo anteprima.", "RPM and flags, preview only."),
            Text(" Seleziona il layout ATSR da mostrare nell’anteprima di questa pagina, qui sopra. Sul volante fisico, RPM e bandiere sono gestiti dal dispositivo Asetek ufficiale in SimHub.",
                 " Select the ATSR layout to show in the preview above. The official Asetek device in SimHub controls the physical RPM and flag LEDs."));
        SetFeedback(feedbackState);
    }

    private void ChangeLanguage()
    {
        english = language.SelectedIndex == 1;
        LocalizePage();
        Refresh();
        RefreshPreview();

        try
        {
            plugin.SavePageLanguage(english);
            if (feedbackState == Feedback.LanguageSaveFailed)
                SetFeedback(Feedback.None);
        }
        catch (Exception ex) when (IsSettingsWriteError(ex))
        {
            SimHub.Logging.Current.Warn("OpenRace could not save the page language.", ex);
            SetFeedback(Feedback.LanguageSaveFailed);
        }
    }

    private void SetFeedback(Feedback state)
    {
        feedbackState = state;
        feedback.Text = state switch
        {
            Feedback.Saved => Text("Scelta salvata.", "Selection saved."),
            Feedback.LayoutSaveFailed => Text("Impossibile salvare la scelta. Controlla il log di SimHub.",
                "Could not save the selection. Check the SimHub log."),
            Feedback.LanguageSaveFailed => Text("Lingua cambiata per questa sessione. Controlla il log di SimHub per l’errore di salvataggio.",
                "Language changed for this session. Check the SimHub log for the save error."),
            _ => ""
        };
    }

    private void UpdateTimers()
    {
        if (IsLoaded && IsVisible)
        {
            Refresh();
            RefreshPreview();
            refreshTimer.Start();
            previewTimer.Start();
        }
        else
        {
            StopTimers();
        }
    }

    private void StopTimers()
    {
        refreshTimer.Stop();
        previewTimer.Stop();
    }

    internal static ImageSource MenuIcon { get; } = CreateMenuIcon();

    private static ImageSource CreateMenuIcon()
    {
        var wheel = new GeometryGroup();
        wheel.Children.Add(new EllipseGeometry(new Point(12, 12), 10, 10));
        wheel.Children.Add(new LineGeometry(new Point(3, 10), new Point(21, 10)));
        wheel.Children.Add(new LineGeometry(new Point(12, 10), new Point(12, 22)));
        var icon = new DrawingImage(new GeometryDrawing(null, new Pen(Brushes.Black, 2), wheel));
        icon.Freeze();
        return icon;
    }

    private void Refresh()
    {
        var state = plugin.GetLayoutState();
        bool devicesChanged = !shownDevices.SequenceEqual(state.Devices);
        if (!layouts.IsDropDownOpen && !previewLayouts.IsDropDownOpen &&
            (shownSetting != state.ConfiguredDevice || shownPreviewSetting != state.PreviewDevice ||
                shownEnglish != english || devicesChanged))
        {
            Feedback message = feedbackState;
            RefreshPicker(layouts, Text("Automatico", "Automatic"), state.Devices, state.ConfiguredDevice, shownSetting);
            RefreshPicker(previewLayouts, Text("Disattivato", "Disabled"), state.Devices, state.PreviewDevice, shownPreviewSetting);
            shownDevices = state.Devices;
            shownSetting = state.ConfiguredDevice;
            shownPreviewSetting = state.PreviewDevice;
            shownEnglish = english;
            SetFeedback(message);
        }

        previewSource = state.Running && !string.IsNullOrWhiteSpace(state.PreviewDevice)
            ? AtsrColors.FindLayout(state.Devices, state.PreviewDevice)
            : null;
        layouts.IsEnabled = state.Running;
        previewLayouts.IsEnabled = state.Running;
        apply.IsEnabled = state.Running;
        status.Text = !state.Running
            ? Text("OpenRace non è in esecuzione. Controlla il log di SimHub.",
                "OpenRace is not running. Check the SimHub log.")
            : state.TestMode
                ? Text("Layout ATSR indisponibile durante la modalità test.", "ATSR layout unavailable in test mode.")
                : state.ActiveDevice == null
                    ? Text("Layout ATSR in lettura: indisponibile.", "Active ATSR layout: unavailable.")
                    : Text("Layout ATSR in lettura: ", "Active ATSR layout: ") + state.ActiveDevice;
    }

    private void RefreshPicker(ComboBox picker, string defaultOption, string[] devices, string configured, string? shown)
    {
        string saved = VisibleChoice(devices, configured);
        string selection = shown == configured && picker.SelectedItem is ComboBoxItem item
            ? VisibleChoice(devices, (string)item.Tag)
            : saved;
        picker.Items.Clear();
        picker.Items.Add(new ComboBoxItem { Content = defaultOption, Tag = "" });
        foreach (string device in devices)
            picker.Items.Add(new ComboBoxItem { Content = device, Tag = device });
        foreach (string device in new[] { saved, selection }.Distinct(StringComparer.OrdinalIgnoreCase))
            if (device.Length > 0 && !devices.Contains(device, StringComparer.OrdinalIgnoreCase))
                picker.Items.Add(new ComboBoxItem { Content = device + Text(" (indisponibile)", " (unavailable)"), Tag = device });

        picker.SelectedItem = picker.Items.OfType<ComboBoxItem>().First(option =>
            string.Equals((string)option.Tag, selection, StringComparison.OrdinalIgnoreCase));
    }

    private static string VisibleChoice(string[] devices, string? device) =>
        string.IsNullOrWhiteSpace(device) ? "" : AtsrColors.FindLayout(devices, device!) ?? device!;

    private void RefreshPreview()
    {
        plugin.CopyWheelPreview(wheelFrame);
        int count = 0;
        if (previewSource != null && SimHubPlugin.ReadAtsrLayers(pluginManager, previewSource, previewLayers))
        {
            count = AtsrColors.ComposeRevAndFlagColors(previewLayers, SimHubPlugin.ReadBrightness(pluginManager), rpmAndFlagColors);
        }
        else
        {
            Array.Clear(rpmAndFlagColors, 0, rpmAndFlagColors.Length);
        }

        preview.ShowColors(wheelFrame, rpmAndFlagColors);
        previewStatus.Text = count switch
        {
            AtsrColors.RevAndFlagLedCount => Text("Anteprima RPM e bandiere: ", "RPM and flag preview: ") + previewSource,
            AtsrColors.RevLedCount => Text("Anteprima solo RPM: ", "RPM-only preview: ") + previewSource,
            0 => string.IsNullOrWhiteSpace(shownPreviewSetting)
                ? Text("Anteprima RPM e bandiere disattivata.", "RPM and flag preview disabled.")
                : Text("Sorgente ATSR per RPM e bandiere indisponibile.", "ATSR source for RPM and flags unavailable."),
            _ => Text($"Anteprima indisponibile: il layout espone {count} LED. Seleziona un layout da 15 o 21 LED.",
                $"Preview unavailable: the layout exposes {count} LEDs. Select a layout with 15 or 21 LEDs.")
        };
    }

    private void Apply()
    {
        if (!(layouts.SelectedItem is ComboBoxItem item) || !(previewLayouts.SelectedItem is ComboBoxItem previewItem))
            return;

        try
        {
            string wheelChoice = (string)item.Tag;
            string rpmChoice = (string)previewItem.Tag;
            string? wheelChange = wheelChoice == VisibleChoice(shownDevices, shownSetting) ? null : wheelChoice;
            string? rpmChange = rpmChoice == VisibleChoice(shownDevices, shownPreviewSetting) ? null : rpmChoice;
            if (wheelChange == null && rpmChange == null)
                wheelChange = wheelChoice;

            plugin.ApplyLayouts(wheelChange, rpmChange);
            Refresh();
            RefreshPreview();
            SetFeedback(Feedback.Saved);
        }
        catch (Exception ex) when (IsSettingsWriteError(ex))
        {
            SimHub.Logging.Current.Warn("OpenRace could not save ATSR layout settings.", ex);
            SetFeedback(Feedback.LayoutSaveFailed);
        }
    }

    private static bool IsSettingsWriteError(Exception ex) =>
        ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
        ex is XmlException || ex is InvalidOperationException;
}
