using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using OpenRace;

if (args.Length != 1)
    throw new ArgumentException("Pass the unmodified RaceHub 4.5.2 Assembly-CSharp.dll path.");

byte[] original = File.ReadAllBytes(args[0]);
using (var app = AssemblyDefinition.ReadAssembly(args[0]))
using (var output = new MemoryStream())
{
    string[] assemblyReferences = app.MainModule.AssemblyReferences.Select(reference => reference.FullName).ToArray();
    LedAssemblyPatch.Apply(app.MainModule);
    LedAssemblyPatch.ApplyStatusCallback(app.MainModule);
    app.Write(output);
    output.Position = 0;
    using var patched = AssemblyDefinition.ReadAssembly(output);
    TypeDefinition service = patched.MainModule.GetType(RaceHubHook.WheelServiceType);
    Require(service.Fields.Any(field => field.Name == RaceHubHook.CallbackField), "Missing hook field in RaceHub.");
    var method = service.Methods.Single(candidate => candidate.Name == "SetAllLedColorsOnWheel");
    var calls = method.Body.Instructions.Where(instruction => instruction.Operand is MethodReference)
        .Select(instruction => (MethodReference)instruction.Operand).ToArray();
    int hook = Array.FindIndex(calls, call => call.Name == "Invoke" && call.DeclaringType.FullName == "System.Action`1<System.Object>");
    int originalColor = Array.FindIndex(calls, call => call.Name == "SetColor" && call.DeclaringType.Name == "HIO_LED");
    int send = Array.FindIndex(calls, call => call.Name == "SendDataNoRead");
    Require(originalColor >= 0 && hook > originalColor && send > hook, "Hook must sit between RaceHub color assignment and USB send.");
    TypeDefinition displayService = patched.MainModule.GetType(RaceHubHook.DisplayWheelServiceType);
    var statusCalls = displayService.Methods.Single(candidate => candidate.Name == "GetStatusPacket").Body.Instructions
        .Where(instruction => instruction.Operand is MethodReference)
        .Select(instruction => ((MethodReference)instruction.Operand).Name).ToArray();
    int check = Array.IndexOf(statusCalls, "CheckAndLogStatusPacketErrors");
    Require(check >= 0 && Array.IndexOf(statusCalls, "Invoke") > check, "Observe the status after RaceHub accepts it.");
    Require(patched.MainModule.AssemblyReferences.Select(reference => reference.FullName).SequenceEqual(assemblyReferences),
        "The hook must avoid new assembly dependencies.");
}
Require(File.ReadAllBytes(args[0]).SequenceEqual(original), "The installed RaceHub assembly must stay unchanged.");

using var fixture = AssemblyDefinition.ReadAssembly(Assembly.GetExecutingAssembly().Location);
using var patchedFixture = new MemoryStream();
LedAssemblyPatch.Apply(fixture.MainModule);
LedAssemblyPatch.ApplyStatusCallback(fixture.MainModule);
fixture.Write(patchedFixture);
Assembly loaded;
string originalDirectory = Environment.CurrentDirectory;
DirectoryInfo tempDirectory = Directory.CreateTempSubdirectory("openrace-preloader-");
try
{
    string unicodeDirectory = Directory.CreateDirectory(Path.Combine(tempDirectory.FullName, "RaceHub™")).FullName;
    Environment.CurrentDirectory = unicodeDirectory;
    using (new PreloaderWorkingDirectory())
    {
        Require(Environment.CurrentDirectory == Path.GetPathRoot(unicodeDirectory),
            "Use an ASCII working directory for the byte-array load.");
        loaded = Assembly.Load(patchedFixture.ToArray());
    }
    Require(Environment.CurrentDirectory == unicodeDirectory, "Restore the working directory before normal startup.");
    _ = loaded.GetName();
}
finally
{
    Environment.CurrentDirectory = originalDirectory;
    tempDirectory.Delete(recursive: true);
}
Type testService = loaded.GetType(RaceHubHook.WheelServiceType, throwOnError: true)!;
object instance = Activator.CreateInstance(testService)!;
var callback = testService.GetField(RaceHubHook.CallbackField, BindingFlags.Static | BindingFlags.NonPublic)!;
var sendColors = testService.GetMethod("SetAllLedColorsOnWheel")!;

Require(((int[])sendColors.Invoke(instance, null)!).SequenceEqual(new[] { 10, 11 }), "Run normally with the hook inactive.");
int hookCalls = 0;
callback.SetValue(null, new Action<object>(wheel =>
{
    hookCalls++;
    var leds = (IList)wheel;
    object led = leds[0]!;
    led.GetType().GetMethod("SetColor")!.Invoke(led, new object[] { 42 });
}));
Require(((int[])sendColors.Invoke(instance, null)!).SequenceEqual(new[] { 42, 11 }) && hookCalls == 1,
    "Apply exactly one override ahead of output.");
callback.SetValue(null, null);
Require(((int[])sendColors.Invoke(instance, null)!).SequenceEqual(new[] { 10, 11 }), "Return to the original output after clearing the hook.");

Type statusService = loaded.GetType(RaceHubHook.DisplayWheelServiceType, throwOnError: true)!;
object statusInstance = Activator.CreateInstance(statusService)!;
var statusCallback = statusService.GetField(RaceHubHook.StatusCallbackField, BindingFlags.Static | BindingFlags.NonPublic)!;
var getStatus = statusService.GetMethod("GetStatusPacket")!;
int statusCallsReceived = 0;
statusCallback.SetValue(null, new Action<object>(_ => statusCallsReceived++));
getStatus.Invoke(statusInstance, null);
Require(statusCallsReceived == 0, "Skip the callback when status is unavailable.");
statusService.GetProperty("HasStatus")!.SetValue(statusInstance, true);
getStatus.Invoke(statusInstance, null);
Require(statusCallsReceived == 1, "Observe each successful wheel status.");

Console.WriteLine("Passed shipped RaceHub patch validation and in-memory callback execution.");

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
