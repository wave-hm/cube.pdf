/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/* ------------------------------------------------------------------------- */
///
/// Json
///
/// <summary>
/// Provides a tiny JSON serializer for CLI output.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal static class Json
{
    #region Methods

    /* --------------------------------------------------------------------- */
    public static string Serialize(object value)
    {
        var dest = new StringBuilder();
        Append(dest, value);
        return dest.ToString();
    }

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private static void Append(StringBuilder dest, object value)
    {
        switch (value)
        {
            case null:
                dest.Append("null");
                break;
            case string s:
                AppendString(dest, s);
                break;
            case bool b:
                dest.Append(b ? "true" : "false");
                break;
            case int or long or double or float or decimal:
                dest.Append(System.Convert.ToString(value, CultureInfo.InvariantCulture));
                break;
            case IDictionary<string, object> d:
                AppendDictionary(dest, d);
                break;
            case IEnumerable e:
                AppendArray(dest, e);
                break;
            default:
                AppendString(dest, value.ToString());
                break;
        }
    }

    /* --------------------------------------------------------------------- */
    private static void AppendDictionary(StringBuilder dest, IDictionary<string, object> src)
    {
        dest.Append('{');
        var i = 0;
        foreach (var kv in src)
        {
            if (i++ > 0) dest.Append(',');
            AppendString(dest, kv.Key);
            dest.Append(':');
            Append(dest, kv.Value);
        }
        dest.Append('}');
    }

    /* --------------------------------------------------------------------- */
    private static void AppendArray(StringBuilder dest, IEnumerable src)
    {
        dest.Append('[');
        var i = 0;
        foreach (var value in src)
        {
            if (i++ > 0) dest.Append(',');
            Append(dest, value);
        }
        dest.Append(']');
    }

    /* --------------------------------------------------------------------- */
    private static void AppendString(StringBuilder dest, string src)
    {
        dest.Append('"');
        foreach (var c in src ?? string.Empty)
        {
            switch (c)
            {
                case '\\': dest.Append("\\\\"); break;
                case '"':  dest.Append("\\\""); break;
                case '\r': dest.Append("\\r"); break;
                case '\n': dest.Append("\\n"); break;
                case '\t': dest.Append("\\t"); break;
                default:
                    if (c < 0x20) dest.AppendFormat("\\u{0:x4}", (int)c);
                    else dest.Append(c);
                    break;
            }
        }
        dest.Append('"');
    }

    #endregion
}
