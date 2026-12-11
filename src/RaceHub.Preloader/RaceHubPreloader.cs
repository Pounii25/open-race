using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Logging;
using Mono.Cecil;

namespace OpenRace;

public static class RaceHubPreloader
{
    private const string TargetAssembly = "Assembly-CSharp.dll";
    private const string ExpectedHash = "F2DCA300E69320AAFDDAD0A74546FB9A44156A49E9D463DB5E1B59A2C978A15E";
    private static readonly ManualLogSource Log = Logger.CreateLogSource("OpenRace Preloader");
    private static PreloaderWorkingDirectory? workingDirectory;

    public static IEnumerable<string> TargetDLLs
    {
        get
        {
            string path = Path.Combine(Paths.ManagedPath, TargetAssembly);
            try
            {
                using var sha = SHA256.Create();
                using var file = File.OpenRead(path);
                string hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                if (hash == ExpectedHash)
                    return new[] { TargetAssembly };

                Log.LogWarning($"OpenRace requires the verified RaceHub 4.5.2 build. " +
                    $"Found SHA-256 {hash} at {path}.");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.LogWarning($"OpenRace could not verify {path}: {ex.Message}");
            }

            return Array.Empty<string>();
        }
    }

    public static void Patch(AssemblyDefinition assembly)
    {
        // Keep the ASCII directory in effect until BepInEx has called Assembly.Load.
        var directory = new PreloaderWorkingDirectory();
        try
        {
            LedAssemblyPatch.Apply(assembly.MainModule);
            LedAssemblyPatch.ApplyStatusCallback(assembly.MainModule);
            workingDirectory = directory;
        }
        catch
        {
            directory.Dispose();
            throw;
        }
        Log.LogInfo("OpenRace button LED hook prepared in memory.");
    }

    public static void Finish()
    {
        if (workingDirectory == null)
            return;

        workingDirectory.Dispose();
        workingDirectory = null;

        try
        {
            var raceHub = AppDomain.CurrentDomain.GetAssemblies()
                .Single(assembly => assembly.FullName.StartsWith("Assembly-CSharp,", StringComparison.Ordinal));
            _ = raceHub.GetName();
            Log.LogInfo("OpenRace verified the loaded RaceHub assembly metadata.");
        }
        catch (Exception ex)
        {
            Log.LogWarning($"OpenRace could not verify the loaded RaceHub assembly metadata: {ex}");
        }
    }
}
