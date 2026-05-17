/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.IO;

/* ------------------------------------------------------------------------- */
///
/// OutputTarget
///
/// <summary>
/// Handles normal and in-place output paths.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class OutputTarget
{
    #region Constructors

    /* --------------------------------------------------------------------- */
    private OutputTarget(string destination, string working, string source, GlobalOptions options)
    {
        Destination = destination;
        Working     = working;
        Source      = source;
        Options     = options;
    }

    #endregion

    #region Properties

    /* --------------------------------------------------------------------- */
    public string Destination { get; }

    /* --------------------------------------------------------------------- */
    public string Working { get; }

    /* --------------------------------------------------------------------- */
    public string Source { get; }

    /* --------------------------------------------------------------------- */
    public GlobalOptions Options { get; }

    #endregion

    #region Methods

    /* --------------------------------------------------------------------- */
    public static OutputTarget Create(GlobalOptions options, string source)
    {
        if (options.InPlace)
        {
            if (!string.IsNullOrEmpty(options.Output)) throw ArgumentList.Usage("--output cannot be used with --in-place.");
            if (string.IsNullOrEmpty(source)) throw ArgumentList.Usage("--in-place requires a primary input file.");

            var full = Path.GetFullPath(source);
            var dir  = Path.GetDirectoryName(full);
            var tmp  = Path.Combine(dir, $"{Path.GetFileName(full)}.{Guid.NewGuid():N}.tmp.pdf");
            return new(full, tmp, full, options);
        }

        if (string.IsNullOrEmpty(options.Output)) throw ArgumentList.Usage("Missing -o, --output.");

        var dest = Path.GetFullPath(options.Output);
        if (!string.IsNullOrEmpty(source) &&
            Path.GetFullPath(source).Equals(dest, StringComparison.OrdinalIgnoreCase))
        {
            throw ArgumentList.Usage("Use --in-place to update the input file.");
        }

        if (File.Exists(dest) && !options.Overwrite)
        {
            throw new CliException(ExitCode.OutputExists, $"Output file already exists: {dest}");
        }

        return new(dest, dest, source, options);
    }

    /* --------------------------------------------------------------------- */
    public void EnsureDirectory()
    {
        var dir = Path.GetDirectoryName(Working);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    }

    /* --------------------------------------------------------------------- */
    public void Commit()
    {
        if (!Options.InPlace) return;

        if (Options.Backup) Backup();
        File.Copy(Working, Destination, true);
        File.Delete(Working);
    }

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private void Backup()
    {
        var dir = string.IsNullOrEmpty(Options.BackupDirectory) ?
                  Path.GetDirectoryName(Source) :
                  Path.GetFullPath(Options.BackupDirectory);

        Directory.CreateDirectory(dir);

        var stamp = DateTime.Now.ToString("yyyyMMddHHmmss");
        var name  = $"{Path.GetFileName(Source)}.{stamp}.bak";
        var dest  = Path.Combine(dir, name);
        File.Copy(Source, dest, false);
    }

    #endregion
}
