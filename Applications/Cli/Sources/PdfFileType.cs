/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.IO;

/* ------------------------------------------------------------------------- */
///
/// PdfFileType
///
/// <summary>
/// Provides file type helpers.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal static class PdfFileType
{
    #region Methods

    /* --------------------------------------------------------------------- */
    public static bool IsPdf(string path) =>
        ".pdf".Equals(Path.GetExtension(path), StringComparison.OrdinalIgnoreCase);

    /* --------------------------------------------------------------------- */
    public static bool IsImage(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".bmp":
            case ".gif":
            case ".jpg":
            case ".jpeg":
            case ".png":
            case ".tif":
            case ".tiff":
                return true;
            default:
                return false;
        }
    }

    /* --------------------------------------------------------------------- */
    public static void EnsureInput(string path)
    {
        if (!File.Exists(path)) throw new CliException(ExitCode.InputFileError, $"Input file not found: {path}");
        if (!IsPdf(path) && !IsImage(path)) throw ArgumentList.Usage($"Unsupported input file: {path}");
    }

    #endregion
}
