/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.Collections.Generic;
using System.Linq;

/* ------------------------------------------------------------------------- */
///
/// PageSelector
///
/// <summary>
/// Parses page selectors such as 1,2,4,7-9, end, odd, and even.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal static class PageSelector
{
    #region Methods

    /* --------------------------------------------------------------------- */
    public static IReadOnlyList<int> Select(string selector, int count, bool distinct = true)
    {
        if (string.IsNullOrWhiteSpace(selector)) throw ArgumentList.Usage("Missing page selector.");

        var dest = new List<int>();
        foreach (var part in selector.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0))
        {
            var lower = part.ToLowerInvariant();
            if (lower == "all")
            {
                dest.AddRange(Enumerable.Range(1, count));
            }
            else if (lower == "odd")
            {
                dest.AddRange(Enumerable.Range(1, count).Where(e => e % 2 == 1));
            }
            else if (lower == "even")
            {
                dest.AddRange(Enumerable.Range(1, count).Where(e => e % 2 == 0));
            }
            else if (lower == "reverse")
            {
                dest.AddRange(Enumerable.Range(1, count).Reverse());
            }
            else if (part.Contains("-"))
            {
                var tokens = part.Split(new[] { '-' }, 2);
                var start = ParsePage(tokens[0], count);
                var end   = ParsePage(tokens[1], count);
                var step  = start <= end ? 1 : -1;
                for (var i = start; i != end + step; i += step) dest.Add(i);
            }
            else dest.Add(ParsePage(part, count));
        }

        foreach (var page in dest)
        {
            if (page < 1 || page > count) throw ArgumentList.Usage($"Page is out of range: {page}");
        }

        return distinct ? dest.Distinct().ToList() : dest;
    }

    /* --------------------------------------------------------------------- */
    public static int ParsePage(string src, int count)
    {
        if (src.Equals("end", StringComparison.OrdinalIgnoreCase)) return count;
        if (!int.TryParse(src, out var dest)) throw ArgumentList.Usage($"Invalid page: {src}");
        return dest;
    }

    #endregion
}
