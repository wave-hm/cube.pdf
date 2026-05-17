/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.Collections.Generic;
using System.IO;

/* ------------------------------------------------------------------------- */
///
/// NaturalPathComparer
///
/// <summary>
/// Compares paths with a small natural-sort algorithm.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class NaturalPathComparer : IComparer<string>
{
    #region Methods

    /* --------------------------------------------------------------------- */
    public int Compare(string x, string y)
    {
        var a = Path.GetFileName(x) ?? string.Empty;
        var b = Path.GetFileName(y) ?? string.Empty;
        var ia = 0;
        var ib = 0;

        while (ia < a.Length && ib < b.Length)
        {
            if (char.IsDigit(a[ia]) && char.IsDigit(b[ib]))
            {
                var na = ReadNumber(a, ref ia);
                var nb = ReadNumber(b, ref ib);
                var nc = na.CompareTo(nb);
                if (nc != 0) return nc;
            }
            else
            {
                var ca = char.ToUpperInvariant(a[ia++]);
                var cb = char.ToUpperInvariant(b[ib++]);
                var cc = ca.CompareTo(cb);
                if (cc != 0) return cc;
            }
        }

        return a.Length.CompareTo(b.Length);
    }

    #endregion

    #region Implementations

    /* --------------------------------------------------------------------- */
    private static long ReadNumber(string src, ref int index)
    {
        long dest = 0;
        while (index < src.Length && char.IsDigit(src[index]))
        {
            dest = Math.Min((dest * 10) + (src[index] - '0'), long.MaxValue / 10);
            ++index;
        }
        return dest;
    }

    #endregion
}
