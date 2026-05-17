/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System.IO;

/* ------------------------------------------------------------------------- */
///
/// Help
///
/// <summary>
/// Shows command help.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal static class Help
{
    #region Methods

    /* --------------------------------------------------------------------- */
    public static void ShowRoot(TextWriter output)
    {
        output.WriteLine("cubepdf-cli <operation> [arguments] [options]");
        output.WriteLine();
        output.WriteLine("Operations:");
        output.WriteLine("  merge      Merge PDF and image files.");
        output.WriteLine("  insert     Insert PDF or image files into a PDF.");
        output.WriteLine("  remove     Remove pages. Alias: delete.");
        output.WriteLine("  extract    Extract pages as PDF or PNG.");
        output.WriteLine("  split      Split a PDF into page or range groups.");
        output.WriteLine("  move       Move pages to another position.");
        output.WriteLine("  reorder    Rebuild page order.");
        output.WriteLine("  rotate     Rotate pages.");
        output.WriteLine("  metadata   Get, set, or clear document metadata.");
        output.WriteLine("  security   Get, set, or clear encryption settings.");
        output.WriteLine("  info       Show PDF information.");
        output.WriteLine("  collate    Collate odd/even scan PDFs.");
        output.WriteLine();
        output.WriteLine("Common options:");
        output.WriteLine("  -o, --output <path>       Output PDF or PNG path.");
        output.WriteLine("  --overwrite               Overwrite existing output.");
        output.WriteLine("  --in-place                Update the input file.");
        output.WriteLine("  --backup [dir]            Create a backup before --in-place.");
        output.WriteLine("  --input-password <spec>   Password spec: prompt, env:NAME, file:path, -, or literal.");
        output.WriteLine("  --dry-run                 Show what would be done.");
        output.WriteLine("  --json                    Print machine-readable JSON.");
        output.WriteLine();
        output.WriteLine("Page selectors: 1, 1,3,7-9, 2-end, all, odd, even, end");
        output.WriteLine("Run cubepdf-cli <operation> --help for examples.");
    }

    /* --------------------------------------------------------------------- */
    public static void Show(string operation, TextWriter output)
    {
        switch (operation)
        {
            case "merge":
                output.WriteLine("cubepdf-cli merge <input>... -o <output.pdf> [--sort none|name|natural|created|modified]");
                output.WriteLine("Example: cubepdf-cli merge cover.pdf body.pdf -o book.pdf");
                break;
            case "insert":
                output.WriteLine("cubepdf-cli insert <target.pdf> <insert-file>... (--before <page>|--after <page>|--at start|end) -o <output.pdf>");
                output.WriteLine("Example: cubepdf-cli insert main.pdf cover.pdf --at start -o out.pdf");
                break;
            case "remove":
            case "delete":
                output.WriteLine("cubepdf-cli remove <input.pdf> --pages <selector|blank> -o <output.pdf>");
                output.WriteLine("Example: cubepdf-cli remove in.pdf --pages 13 -o out.pdf");
                break;
            case "extract":
                output.WriteLine("cubepdf-cli extract <input.pdf> --pages <selector> [-o <output>] [--format pdf|png] [--split --output-dir <dir>]");
                output.WriteLine("Example: cubepdf-cli extract in.pdf --pages 2-5 -o part.pdf");
                break;
            case "split":
                output.WriteLine("cubepdf-cli split <input.pdf> (--every <pages>|--ranges <ranges>) --output-dir <dir>");
                output.WriteLine("Example: cubepdf-cli split in.pdf --every 1 --output-dir pages");
                break;
            case "move":
                output.WriteLine("cubepdf-cli move <input.pdf> --pages <selector> (--before <page>|--after <page>|--to start|end) -o <output.pdf>");
                break;
            case "reorder":
                output.WriteLine("cubepdf-cli reorder <input.pdf> --order <selector-list|reverse> -o <output.pdf>");
                output.WriteLine("Example: cubepdf-cli reorder in.pdf --order odd,even -o out.pdf");
                break;
            case "rotate":
                output.WriteLine("cubepdf-cli rotate <input.pdf> --pages <selector> --angle left|right|180|90|-90|270 -o <output.pdf>");
                break;
            case "metadata":
                output.WriteLine("cubepdf-cli metadata get <input.pdf>");
                output.WriteLine("cubepdf-cli metadata set <input.pdf> [--title text --author text --subject text --keywords text --creator text --layout name] -o <output.pdf>");
                output.WriteLine("cubepdf-cli metadata clear <input.pdf> -o <output.pdf>");
                break;
            case "security":
                output.WriteLine("cubepdf-cli security info <input.pdf>");
                output.WriteLine("cubepdf-cli security set <input.pdf> --owner-password <spec> [--user-password <spec> --require-open-password --encrypt aes-256 --allow print,copy] -o <output.pdf>");
                output.WriteLine("cubepdf-cli security clear <input.pdf> --owner-password <spec> -o <output.pdf>");
                break;
            case "info":
                output.WriteLine("cubepdf-cli info <input.pdf> [--json]");
                break;
            case "collate":
                output.WriteLine("cubepdf-cli collate --odd <odd.pdf> --even <even.pdf> -o <output.pdf> [--even-order reverse]");
                break;
            default:
                ShowRoot(output);
                break;
        }
    }

    #endregion
}
