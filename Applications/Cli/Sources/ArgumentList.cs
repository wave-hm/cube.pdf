/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.Collections.Generic;
using System.Linq;

/* ------------------------------------------------------------------------- */
///
/// ArgumentList
///
/// <summary>
/// Provides simple option parsing helpers.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class ArgumentList
{
    #region Constructors

    /* --------------------------------------------------------------------- */
    public ArgumentList(IEnumerable<string> args) => _items = args.ToList();

    #endregion

    #region Properties

    /* --------------------------------------------------------------------- */
    public int Count => _items.Count;

    /* --------------------------------------------------------------------- */
    public IReadOnlyList<string> Rest => _items;

    #endregion

    #region Methods

    /* --------------------------------------------------------------------- */
    public string Pop(string name)
    {
        if (_items.Count <= 0) throw Usage($"Missing {name}.");
        var dest = _items[0];
        _items.RemoveAt(0);
        return dest;
    }

    /* --------------------------------------------------------------------- */
    public bool TakeFlag(params string[] names)
    {
        var index = IndexOf(names, out _);
        if (index < 0) return false;
        _items.RemoveAt(index);
        return true;
    }

    /* --------------------------------------------------------------------- */
    public string TakeValue(params string[] names)
    {
        var index = IndexOf(names, out var inline);
        if (index < 0) return null;
        if (inline != null)
        {
            _items.RemoveAt(index);
            return inline;
        }
        if (index + 1 >= _items.Count) throw Usage($"Missing value for {Display(names)}.");
        var dest = _items[index + 1];
        _items.RemoveAt(index + 1);
        _items.RemoveAt(index);
        return dest;
    }

    /* --------------------------------------------------------------------- */
    public string TakeOptionalValue(params string[] names)
    {
        var index = IndexOf(names, out var inline);
        if (index < 0) return null;
        if (inline != null)
        {
            _items.RemoveAt(index);
            return inline;
        }

        var dest = string.Empty;
        if (index + 1 < _items.Count && !_items[index + 1].StartsWith("-"))
        {
            dest = _items[index + 1];
            _items.RemoveAt(index + 1);
        }
        _items.RemoveAt(index);
        return dest;
    }

    /* --------------------------------------------------------------------- */
    public List<string> TakePositionals()
    {
        var unknown = _items.FirstOrDefault(e => e.StartsWith("-"));
        if (unknown != null) throw Usage($"Unknown option: {unknown}");
        var dest = _items.ToList();
        _items.Clear();
        return dest;
    }

    /* --------------------------------------------------------------------- */
    public void EnsureNoArguments()
    {
        if (_items.Count > 0) throw Usage($"Unexpected argument: {_items[0]}");
    }

    /* --------------------------------------------------------------------- */
    public static CliException Usage(string message) => new(ExitCode.UsageError, message);

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private int IndexOf(string[] names, out string inline)
    {
        inline = null;
        for (var i = 0; i < _items.Count; ++i)
        {
            foreach (var name in names)
            {
                if (_items[i] == name) return i;
                if (!name.StartsWith("--")) continue;

                var prefix = $"{name}=";
                if (_items[i].StartsWith(prefix, StringComparison.Ordinal))
                {
                    inline = _items[i].Substring(prefix.Length);
                    return i;
                }
            }
        }
        return -1;
    }

    /* --------------------------------------------------------------------- */
    private static string Display(IEnumerable<string> names) => names.FirstOrDefault() ?? "option";

    #endregion

    #region Fields
    private readonly List<string> _items;
    #endregion
}
