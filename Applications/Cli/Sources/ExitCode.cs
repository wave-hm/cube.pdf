/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

/* ------------------------------------------------------------------------- */
///
/// ExitCode
///
/// <summary>
/// Represents exit codes of cubepdf-cli.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal enum ExitCode
{
    Success            = 0,
    UsageError         = 1,
    InputFileError     = 2,
    OutputExists       = 3,
    PasswordError      = 4,
    PdfProcessingError = 5,
    PartialFailure     = 6,
}
