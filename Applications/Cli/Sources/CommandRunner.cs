/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.IO;
using System.Linq;

/* ------------------------------------------------------------------------- */
///
/// CommandRunner
///
/// <summary>
/// Dispatches subcommands.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class CommandRunner
{
    #region Constructors

    /* --------------------------------------------------------------------- */
    public CommandRunner(TextWriter output, TextWriter error)
    {
        _output = output;
        _error  = error;
    }

    #endregion

    #region Methods

    /* --------------------------------------------------------------------- */
    public int Run(string[] args)
    {
        if (args.Length == 0 || IsHelp(args[0]))
        {
            Help.ShowRoot(_output);
            return (int)ExitCode.Success;
        }

        var operation = args[0].ToLowerInvariant();
        var rest      = new ArgumentList(args.Skip(1));

        if (rest.TakeFlag("-h", "--help"))
        {
            Help.Show(operation, _output);
            return (int)ExitCode.Success;
        }

        var options = GlobalOptions.Parse(rest);
        var ops     = new PdfOperations(_output, _error);

        return operation switch
        {
            "merge"    => ops.Merge(rest, options),
            "insert"   => ops.Insert(rest, options),
            "remove"   => ops.Remove(rest, options),
            "delete"   => ops.Remove(rest, options),
            "extract"  => ops.Extract(rest, options),
            "split"    => ops.Split(rest, options),
            "move"     => ops.Move(rest, options),
            "reorder"  => ops.Reorder(rest, options),
            "rotate"   => ops.Rotate(rest, options),
            "metadata" => ops.Metadata(rest, options),
            "security" => ops.Security(rest, options),
            "info"     => ops.Info(rest, options),
            "collate"  => ops.Collate(rest, options),
            "workflow" => throw ArgumentList.Usage("workflow is reserved for recipe execution and is not implemented yet."),
            _          => throw ArgumentList.Usage($"Unknown operation: {operation}"),
        };
    }

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private static bool IsHelp(string src) => src == "-h" || src == "--help" || src == "help";

    #endregion

    #region Fields
    private readonly TextWriter _output;
    private readonly TextWriter _error;
    #endregion
}
