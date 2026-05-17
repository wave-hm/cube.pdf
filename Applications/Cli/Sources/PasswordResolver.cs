/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.IO;

/* ------------------------------------------------------------------------- */
///
/// PasswordResolver
///
/// <summary>
/// Resolves password specifications used by command line options.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal static class PasswordResolver
{
    #region Methods

    /* --------------------------------------------------------------------- */
    public static string Resolve(string src, string label)
    {
        if (string.IsNullOrEmpty(src)) return string.Empty;

        if (src == "prompt")
        {
            Console.Error.Write($"{label}: ");
            return ReadHidden();
        }

        if (src == "-") return Console.In.ReadToEnd().TrimEnd('\r', '\n');

        if (src.StartsWith("env:", StringComparison.OrdinalIgnoreCase))
        {
            var name = src.Substring(4);
            var dest = Environment.GetEnvironmentVariable(name);
            if (dest == null) throw new CliException(ExitCode.PasswordError, $"Environment variable is not set: {name}");
            return dest;
        }

        if (src.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            var path = Path.GetFullPath(src.Substring(5));
            if (!File.Exists(path)) throw new CliException(ExitCode.InputFileError, $"Password file not found: {path}");
            return File.ReadAllText(path).TrimEnd('\r', '\n');
        }

        return src;
    }

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private static string ReadHidden()
    {
        var dest = string.Empty;
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.Error.WriteLine();
                return dest;
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (dest.Length > 0) dest = dest.Substring(0, dest.Length - 1);
                continue;
            }
            if (!char.IsControl(key.KeyChar)) dest += key.KeyChar;
        }
    }

    #endregion
}
