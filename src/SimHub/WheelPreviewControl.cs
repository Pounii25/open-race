using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OpenRace;

internal sealed class WheelPreviewControl : UserControl
{
    private static readonly BitmapSource WheelPhoto = LoadWheelPhoto();
    private readonly SolidColorBrush[] wheelLeds = new SolidColorBrush[ButtonFrame.LedCount];
    private readonly SolidColorBrush[] rpmAndFlagLeds = new SolidColorBrush[AtsrColors.RevAndFlagLedCount];

    public WheelPreviewControl()
    {
        var face = new Canvas { Width = WheelPhoto.PixelWidth, Height = WheelPhoto.PixelHeight, IsHitTestVisible = false };
        var photo = new Image { Source = WheelPhoto, Width = face.Width, Height = face.Height };
        RenderOptions.SetBitmapScalingMode(photo, BitmapScalingMode.HighQuality);
        face.Children.Add(photo);

        // LED centers on the RaceHub PCB, in ButtonFrame slot order.
        Point[] buttonLeds =
        {
            new Point(-97.9, 59.9), new Point(-80.6, 49.9), new Point(-71.7, 28.3),
            new Point(-68, -26.7), new Point(-47.3, -23.1),
            new Point(97.9, 59.9), new Point(80.6, 49.9), new Point(71.7, 28.3),
            new Point(68, -26.7), new Point(47.3, -23.1)
        };
        for (int i = 0; i < buttonLeds.Length; i++)
        {
            double angle = i < ButtonFrame.ButtonCount / 2 ? 20 : -20;
            wheelLeds[i] = AddLamp(face, ToPhoto(buttonLeds[i]), width: 8, height: 3.5, angle: angle);
        }

        wheelLeds[10] = AddLamp(face, ToPhoto(new Point(-83.5, 64)), width: 7, height: 3.5, angle: 20);
        wheelLeds[11] = AddLamp(face, ToPhoto(new Point(-101.5, 70.6)), width: 7, height: 3.5, angle: 20);
        wheelLeds[12] = AddLamp(face, ToPhoto(new Point(83.5, 64)), width: 7, height: 3.5, angle: -20);
        wheelLeds[13] = AddLamp(face, ToPhoto(new Point(101.5, 70.6)), width: 7, height: 3.5, angle: -20);
        wheelLeds[14] = AddRotaryRing(face, new Point(177, 152), diameter: 28);
        wheelLeds[15] = AddRotaryRing(face, new Point(229, 151), diameter: 28);
        wheelLeds[16] = AddRotaryRing(face, new Point(203, 197), diameter: 29);

        for (int i = 0; i < AtsrColors.FlagLedCountPerSide; i++)
        {
            rpmAndFlagLeds[i] = AddLamp(face, ToPhoto(new Point(-60.95, 76.2 - i * 5.4)), width: 7, height: 3, angle: -4);
            rpmAndFlagLeds[AtsrColors.FlagLedCountPerSide + AtsrColors.RevLedCount + i] =
                AddLamp(face, ToPhoto(new Point(60.95, 76.2 - i * 5.4)), width: 7, height: 3, angle: -4);
        }
        for (int i = 0; i < AtsrColors.RevLedCount; i++)
        {
            rpmAndFlagLeds[AtsrColors.FlagLedCountPerSide + i] =
                AddLamp(face, ToPhoto(new Point(-58.8 + i * 8.4, 84.2)), width: 8, height: 3.5, skew: -18);
        }

        Content = new Viewbox { Child = face, MaxHeight = 310 };
    }

    public void ShowColors(byte[] wheelFrame, uint?[] rpmAndFlagColors)
    {
        for (int i = 0; i < wheelLeds.Length; i++)
        {
            int offset = ButtonFrame.ColorOffset(wheelFrame, i);
            Color color = ButtonFrame.HasColor(wheelFrame, i)
                ? ActiveColor(wheelFrame[offset], wheelFrame[offset + 1], wheelFrame[offset + 2])
                : Colors.Transparent;
            SetColor(wheelLeds[i], color);
        }

        for (int i = 0; i < rpmAndFlagLeds.Length; i++)
        {
            Color color = rpmAndFlagColors[i] is uint value
                ? ActiveColor((byte)(value >> 16), (byte)(value >> 8), (byte)value)
                : Colors.Transparent;
            SetColor(rpmAndFlagLeds[i], color);
        }
    }

    private static BitmapSource LoadWheelPhoto()
    {
        using Stream stream = typeof(WheelPreviewControl).Assembly.GetManifestResourceStream("OpenRace.ForteFormulaPro.png")
            ?? throw new InvalidDataException("The embedded Forte Formula Pro image is missing.");
        var photo = new BitmapImage();
        photo.BeginInit();
        photo.CacheOption = BitmapCacheOption.OnLoad;
        photo.StreamSource = stream;
        photo.EndInit();
        photo.Freeze();
        return photo;
    }

    private static Color ActiveColor(byte red, byte green, byte blue) =>
        (red | green | blue) == 0 ? Colors.Transparent : Color.FromRgb(red, green, blue);

    private static void SetColor(SolidColorBrush brush, Color color)
    {
        if (brush.Color != color)
            brush.Color = color;
    }

    private static Point ToPhoto(Point pcbCenter)
    {
        const double pixelsPerMillimeter = 1.365;
        return new Point(202.4 + pcbCenter.X * pixelsPerMillimeter,
            133.6 - pcbCenter.Y * pixelsPerMillimeter - pcbCenter.X * 0.007);
    }

    private static SolidColorBrush AddRotaryRing(Canvas face, Point center, double diameter)
    {
        var stroke = new SolidColorBrush(Colors.Transparent);
        var ring = new Ellipse { Width = diameter, Height = diameter, Stroke = stroke, StrokeThickness = 3 };
        Place(face, ring, center);
        return stroke;
    }

    private static SolidColorBrush AddLamp(Canvas face, Point center, double width, double height,
        double angle = 0, double skew = 0)
    {
        var fill = new SolidColorBrush(Colors.Transparent);
        var transform = Matrix.Identity;
        transform.Skew(skew, 0);
        transform.Rotate(angle);
        var lamp = new Rectangle
        {
            Width = width,
            Height = height,
            RadiusX = 1,
            RadiusY = 1,
            Fill = fill,
            RenderTransform = new MatrixTransform(transform),
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        Place(face, lamp, center);
        return fill;
    }

    private static void Place(Canvas canvas, FrameworkElement element, Point center)
    {
        Canvas.SetLeft(element, center.X - element.Width / 2);
        Canvas.SetTop(element, center.Y - element.Height / 2);
        canvas.Children.Add(element);
    }
}
