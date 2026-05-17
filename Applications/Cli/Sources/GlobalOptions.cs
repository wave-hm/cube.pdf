/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

/* ------------------------------------------------------------------------- */
///
/// GlobalOptions
///
/// <summary>
/// Represents options shared by commands.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class GlobalOptions
{
    #region Properties

    /* --------------------------------------------------------------------- */
    public string Output { get; set; }

    /* --------------------------------------------------------------------- */
    public bool Overwrite { get; set; }

    /* --------------------------------------------------------------------- */
    public bool InPlace { get; set; }

    /* --------------------------------------------------------------------- */
    public bool Backup { get; set; }

    /* --------------------------------------------------------------------- */
    public string BackupDirectory { get; set; }

    /* --------------------------------------------------------------------- */
    public string InputPassword { get; set; }

    /* --------------------------------------------------------------------- */
    public bool DryRun { get; set; }

    /* --------------------------------------------------------------------- */
    public bool Json { get; set; }

    /* --------------------------------------------------------------------- */
    public bool Quiet { get; set; }

    /* --------------------------------------------------------------------- */
    public bool Verbose { get; set; }

    #endregion

    #region Methods

    /* --------------------------------------------------------------------- */
    public static GlobalOptions Parse(ArgumentList args)
    {
        var dest = new GlobalOptions
        {
            Output        = args.TakeValue("-o", "--output"),
            Overwrite     = args.TakeFlag("--overwrite"),
            InPlace       = args.TakeFlag("--in-place"),
            InputPassword = args.TakeValue("--input-password"),
            DryRun        = args.TakeFlag("--dry-run"),
            Json          = args.TakeFlag("--json"),
            Quiet         = args.TakeFlag("--quiet"),
            Verbose       = args.TakeFlag("--verbose"),
        };

        var backup = args.TakeOptionalValue("--backup");
        if (backup != null)
        {
            dest.Backup = true;
            if (backup.Length > 0) dest.BackupDirectory = backup;
        }

        var backupDir = args.TakeValue("--backup-dir");
        if (backupDir != null)
        {
            dest.Backup = true;
            dest.BackupDirectory = backupDir;
        }

        return dest;
    }

    #endregion
}
