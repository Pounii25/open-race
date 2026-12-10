using System;
using System.IO;
using System.Linq;

namespace OpenRace;

internal sealed class PreloaderWorkingDirectory : IDisposable
{
    private string? previous;

    public PreloaderWorkingDirectory()
    {
        string current = Environment.CurrentDirectory;
        if (IsAscii(current))
            return;

        string? temporary = Path.GetPathRoot(current);
        if (string.IsNullOrEmpty(temporary) || !IsAscii(temporary))
            throw new InvalidOperationException("No ASCII working directory is available for the Mono preloader.");

        // On Windows, Mono's Assembly.Load(byte[]) can read the working directory
        // in the system code page and later treat it as UTF-8 in Assembly.CodeBase.
        Environment.CurrentDirectory = temporary;
        previous = current;
    }

    public void Dispose()
    {
        if (previous == null)
            return;

        Environment.CurrentDirectory = previous;
        previous = null;
    }

    private static bool IsAscii(string path) => path.All(character => character <= 0x7f);
}
