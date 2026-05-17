/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;

/* ------------------------------------------------------------------------- */
///
/// CliException
///
/// <summary>
/// Represents a command line error with an exit code.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal class CliException : Exception
{
    #region Constructors

    /* --------------------------------------------------------------------- */
    public CliException(ExitCode code, string message) : base(message) => Code = code;

    #endregion

    #region Properties

    /* --------------------------------------------------------------------- */
    public ExitCode Code { get; }

    #endregion
}
