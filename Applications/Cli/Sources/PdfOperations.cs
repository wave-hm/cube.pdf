/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Cube.Pdf.Extensions;
using Cube.Pdf.Itext;
using PdfiumRenderer = Cube.Pdf.Pdfium.DocumentRenderer;

/* ------------------------------------------------------------------------- */
///
/// PdfOperations
///
/// <summary>
/// Implements cubepdf-cli operations.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class PdfOperations
{
    #region Constructors

    /* --------------------------------------------------------------------- */
    public PdfOperations(TextWriter output, TextWriter error)
    {
        _output = output;
        _error  = error;
    }

    #endregion

    #region Methods

    /* --------------------------------------------------------------------- */
    public int Merge(ArgumentList args, GlobalOptions options)
    {
        var sort   = args.TakeValue("--sort") ?? "none";
        var inputs = Sort(Expand(args.TakePositionals()), sort);
        if (inputs.Count < 1) throw ArgumentList.Usage("merge requires at least one input file.");

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var sources  = inputs.Select(e => PdfSource.Open(e, password)).ToList();
        try
        {
            var pages = sources.SelectMany(e => e.Pages).ToList();
            SavePdf("merge", sources[0].Path, pages, sources, FirstMetadata(sources), new Encryption(), options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Insert(ArgumentList args, GlobalOptions options)
    {
        var pagesSelector = args.TakeValue("--pages");
        var before        = args.TakeValue("--before");
        var after         = args.TakeValue("--after");
        var at            = args.TakeValue("--at");
        var positionCount = CountSpecified(before, after, at);
        if (positionCount != 1) throw ArgumentList.Usage("Specify exactly one of --before, --after, or --at.");

        var items = Expand(args.TakePositionals());
        if (items.Count < 2) throw ArgumentList.Usage("insert requires a target PDF and at least one inserted file.");

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var target   = PdfSource.Open(items[0], password, saveMemory: false);
        var sources  = new List<PdfSource> { target };

        try
        {
            sources.AddRange(items.Skip(1).Select(e => PdfSource.Open(e, password)));
            var index = GetInsertIndex(before, after, at, target.Pages.Count);
            var insertPages = sources.Skip(1)
                .SelectMany(e => SelectInsertPages(e, pagesSelector))
                .ToList();

            var pages = target.Pages.Take(index)
                .Concat(insertPages)
                .Concat(target.Pages.Skip(index))
                .ToList();

            SavePdf("insert", target.Path, pages, sources, target.Metadata, target.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Remove(ArgumentList args, GlobalOptions options)
    {
        var selector       = args.TakeValue("--pages");
        var blankThreshold = ParseDouble(args.TakeValue("--blank-threshold"), 99.5);
        var input          = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            var remove = selector != null && selector.Equals("blank", StringComparison.OrdinalIgnoreCase) ?
                         DetectBlankPages(source.Path, password, blankThreshold) :
                         PageSelector.Select(selector, source.Pages.Count);

            var set   = new HashSet<int>(remove);
            var pages = source.Pages.Where((_, i) => !set.Contains(i + 1)).ToList();
            SavePdf("remove", source.Path, pages, sources, source.Metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Extract(ArgumentList args, GlobalOptions options)
    {
        var selector  = args.TakeValue("--pages");
        var format    = (args.TakeValue("--format") ?? "pdf").ToLowerInvariant();
        var split     = args.TakeFlag("--split");
        var outputDir = args.TakeValue("--output-dir");
        var name      = args.TakeValue("--name");
        var dpi       = ParseInt(args.TakeValue("--dpi"), 96);
        var input     = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        if (format == "png") return ExtractPng(input, selector, outputDir, name, dpi, password, options);
        if (format != "pdf") throw ArgumentList.Usage($"Unsupported extract format: {format}");

        var source  = PdfSource.Open(input, password, saveMemory: false);
        var sources = new List<PdfSource> { source };
        try
        {
            var pages = PageSelector.Select(selector, source.Pages.Count).Select(e => source.Pages[e - 1]).ToList();
            if (split) SaveSplitPdf("extract", source, pages, outputDir, name, password, options);
            else SavePdf("extract", source.Path, pages, sources, source.Metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Split(ArgumentList args, GlobalOptions options)
    {
        var every     = args.TakeValue("--every");
        var ranges    = args.TakeValue("--ranges");
        var outputDir = args.TakeValue("--output-dir");
        var name      = args.TakeValue("--name");
        var input     = args.Pop("input PDF");
        args.EnsureNoArguments();

        if (CountSpecified(every, ranges) != 1) throw ArgumentList.Usage("Specify exactly one of --every or --ranges.");
        if (string.IsNullOrEmpty(outputDir)) throw ArgumentList.Usage("split requires --output-dir.");

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            var groups = new List<IReadOnlyList<Page>>();
            if (every != null)
            {
                var n = ParseInt(every, 0);
                if (n <= 0) throw ArgumentList.Usage("--every must be greater than zero.");
                for (var i = 0; i < source.Pages.Count; i += n) groups.Add(source.Pages.Skip(i).Take(n).ToList());
            }
            else
            {
                foreach (var range in ranges.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0))
                {
                    groups.Add(PageSelector.Select(range, source.Pages.Count).Select(e => source.Pages[e - 1]).ToList());
                }
            }

            SaveGroups("split", source, groups, outputDir, name, password, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Move(ArgumentList args, GlobalOptions options)
    {
        var selector      = args.TakeValue("--pages");
        var before        = args.TakeValue("--before");
        var after         = args.TakeValue("--after");
        var to            = args.TakeValue("--to");
        var positionCount = CountSpecified(before, after, to);
        if (positionCount != 1) throw ArgumentList.Usage("Specify exactly one of --before, --after, or --to.");

        var input = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            var selected = PageSelector.Select(selector, source.Pages.Count).ToList();
            var set      = new HashSet<int>(selected);
            var moving   = source.Pages.Where((_, i) => set.Contains(i + 1)).ToList();
            var rest     = source.Pages.Where((_, i) => !set.Contains(i + 1)).ToList();
            var index    = GetMoveIndex(before, after, to, source.Pages.Count, set);

            rest.InsertRange(index, moving);
            SavePdf("move", source.Path, rest, sources, source.Metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Reorder(ArgumentList args, GlobalOptions options)
    {
        var order = args.TakeValue("--order");
        var input = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            var pages = PageSelector.Select(order, source.Pages.Count, distinct: false)
                .Select(e => source.Pages[e - 1])
                .ToList();

            SavePdf("reorder", source.Path, pages, sources, source.Metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Rotate(ArgumentList args, GlobalOptions options)
    {
        var selector = args.TakeValue("--pages");
        var angle    = ParseAngle(args.TakeValue("--angle"));
        var input    = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            foreach (var page in PageSelector.Select(selector, source.Pages.Count))
            {
                source.Pages[page - 1].Delta += angle;
            }

            SavePdf("rotate", source.Path, source.Pages, sources, source.Metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    public int Metadata(ArgumentList args, GlobalOptions options)
    {
        var action = args.Pop("metadata action").ToLowerInvariant();
        return action switch
        {
            "get"   => MetadataGet(args, options),
            "set"   => MetadataSet(args, options),
            "clear" => MetadataClear(args, options),
            _       => throw ArgumentList.Usage($"Unknown metadata action: {action}"),
        };
    }

    /* --------------------------------------------------------------------- */
    public int Security(ArgumentList args, GlobalOptions options)
    {
        var action = args.Pop("security action").ToLowerInvariant();
        return action switch
        {
            "info"  => SecurityInfo(args, options),
            "set"   => SecuritySet(args, options),
            "clear" => SecurityClear(args, options),
            _       => throw ArgumentList.Usage($"Unknown security action: {action}"),
        };
    }

    /* --------------------------------------------------------------------- */
    public int Info(ArgumentList args, GlobalOptions options)
    {
        var input = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        using var source = PdfSource.Open(input, password);

        var data = new Dictionary<string, object>
        {
            ["file"]        = source.Path,
            ["pages"]       = source.Pages.Count,
            ["encrypted"]   = source.Encryption.Enabled,
            ["attachments"] = source.Attachments.Count,
            ["metadata"]    = MetadataData(source.Metadata),
            ["security"]    = SecurityData(source.Encryption),
        };

        if (options.Json) _output.WriteLine(Json.Serialize(data));
        else
        {
            _output.WriteLine($"File: {source.Path}");
            _output.WriteLine($"Pages: {source.Pages.Count}");
            _output.WriteLine($"Encrypted: {source.Encryption.Enabled}");
            _output.WriteLine($"Attachments: {source.Attachments.Count}");
            PrintMetadata(source.Metadata);
            PrintSecurity(source.Encryption);
        }
        return (int)ExitCode.Success;
    }

    /* --------------------------------------------------------------------- */
    public int Collate(ArgumentList args, GlobalOptions options)
    {
        var oddPath   = args.TakeValue("--odd");
        var evenPath  = args.TakeValue("--even");
        var oddOrder  = args.TakeValue("--odd-order")  ?? "normal";
        var evenOrder = args.TakeValue("--even-order") ?? "normal";
        var start     = args.TakeValue("--start")      ?? "odd";
        args.EnsureNoArguments();

        if (string.IsNullOrEmpty(oddPath) || string.IsNullOrEmpty(evenPath))
        {
            throw ArgumentList.Usage("collate requires --odd and --even.");
        }

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var odd      = PdfSource.Open(oddPath, password, saveMemory: false);
        var even     = PdfSource.Open(evenPath, password, saveMemory: false);
        var sources  = new List<PdfSource> { odd, even };

        try
        {
            var oddPages  = Ordered(odd.Pages, oddOrder).ToList();
            var evenPages = Ordered(even.Pages, evenOrder).ToList();
            var firstOdd  = start.Equals("odd", StringComparison.OrdinalIgnoreCase);
            if (!firstOdd && !start.Equals("even", StringComparison.OrdinalIgnoreCase))
            {
                throw ArgumentList.Usage("--start must be odd or even.");
            }

            var pages = new List<Page>();
            var max = Math.Max(oddPages.Count, evenPages.Count);
            for (var i = 0; i < max; ++i)
            {
                if (firstOdd)
                {
                    if (i < oddPages.Count) pages.Add(oddPages[i]);
                    if (i < evenPages.Count) pages.Add(evenPages[i]);
                }
                else
                {
                    if (i < evenPages.Count) pages.Add(evenPages[i]);
                    if (i < oddPages.Count) pages.Add(oddPages[i]);
                }
            }

            SavePdf("collate", odd.Path, pages, sources, odd.Metadata, odd.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    #endregion

    #region Metadata

    /* --------------------------------------------------------------------- */
    private int MetadataGet(ArgumentList args, GlobalOptions options)
    {
        var input = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        using var source = PdfSource.Open(input, password);
        if (options.Json) _output.WriteLine(Json.Serialize(MetadataData(source.Metadata)));
        else PrintMetadata(source.Metadata);
        return (int)ExitCode.Success;
    }

    /* --------------------------------------------------------------------- */
    private int MetadataSet(ArgumentList args, GlobalOptions options)
    {
        var title    = args.TakeValue("--title");
        var author   = args.TakeValue("--author");
        var subject  = args.TakeValue("--subject");
        var keywords = args.TakeValue("--keywords");
        var creator  = args.TakeValue("--creator");
        var layout   = args.TakeValue("--layout");
        var input    = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            var metadata = Copy(source.Metadata);
            if (title    != null) metadata.Title    = title;
            if (author   != null) metadata.Author   = author;
            if (subject  != null) metadata.Subject  = subject;
            if (keywords != null) metadata.Keywords = keywords;
            if (creator  != null) metadata.Creator  = creator;
            if (layout   != null) metadata.Options  = ParseViewerOption(layout);

            SavePdf("metadata set", source.Path, source.Pages, sources, metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    private int MetadataClear(ArgumentList args, GlobalOptions options)
    {
        var input = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source   = PdfSource.Open(input, password, saveMemory: false);
        var sources  = new List<PdfSource> { source };

        try
        {
            var metadata = new Metadata { Version = source.Metadata.Version, Options = ViewerOption.None };
            SavePdf("metadata clear", source.Path, source.Pages, sources, metadata, source.Encryption, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    #endregion

    #region Security

    /* --------------------------------------------------------------------- */
    private int SecurityInfo(ArgumentList args, GlobalOptions options)
    {
        var input = args.Pop("input PDF");
        args.EnsureNoArguments();

        var password = PasswordResolver.Resolve(options.InputPassword, "Input password");
        using var source = PdfSource.Open(input, password);
        if (options.Json) _output.WriteLine(Json.Serialize(SecurityData(source.Encryption)));
        else PrintSecurity(source.Encryption);
        return (int)ExitCode.Success;
    }

    /* --------------------------------------------------------------------- */
    private int SecuritySet(ArgumentList args, GlobalOptions options)
    {
        var ownerSpec = args.TakeValue("--owner-password");
        var userSpec  = args.TakeValue("--user-password");
        var open      = args.TakeFlag("--require-open-password");
        var share     = args.TakeFlag("--share-owner-password");
        var method    = args.TakeValue("--encrypt") ?? "aes-256";
        var allow     = args.TakeValue("--allow");
        var deny      = args.TakeValue("--deny");
        var input     = args.Pop("input PDF");
        args.EnsureNoArguments();

        if (ownerSpec == null) throw ArgumentList.Usage("security set requires --owner-password.");
        if (allow != null && deny != null) throw ArgumentList.Usage("--allow and --deny cannot be used together.");

        var inputPassword = PasswordResolver.Resolve(options.InputPassword, "Input password");
        var source        = PdfSource.Open(input, inputPassword, fullAccess: false, saveMemory: false);
        var sources       = new List<PdfSource> { source };

        try
        {
            var owner = PasswordResolver.Resolve(ownerSpec, "Owner password");
            var user  = share ? owner : PasswordResolver.Resolve(userSpec, "User password");
            var enc   = new Encryption
            {
                Enabled          = true,
                OwnerPassword    = owner,
                UserPassword     = user,
                OpenWithPassword = open || !string.IsNullOrEmpty(user),
                Method           = ParseEncryptionMethod(method),
                Permission       = BuildPermission(allow, deny),
            };

            SavePdf("security set", source.Path, source.Pages, sources, source.Metadata, enc, options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    /* --------------------------------------------------------------------- */
    private int SecurityClear(ArgumentList args, GlobalOptions options)
    {
        var ownerSpec = args.TakeValue("--owner-password");
        var input     = args.Pop("input PDF");
        args.EnsureNoArguments();

        var inputPassword = !string.IsNullOrEmpty(options.InputPassword) ?
                            PasswordResolver.Resolve(options.InputPassword, "Input password") :
                            PasswordResolver.Resolve(ownerSpec, "Owner password");

        var source  = PdfSource.Open(input, inputPassword, fullAccess: false, saveMemory: false);
        var sources = new List<PdfSource> { source };

        try
        {
            SavePdf("security clear", source.Path, source.Pages, sources, source.Metadata, new Encryption(), options);
            return (int)ExitCode.Success;
        }
        finally { Dispose(sources); }
    }

    #endregion

    #region Save

    /* --------------------------------------------------------------------- */
    private void SavePdf(string operation, string primaryInput, IEnumerable<Page> pages,
        IReadOnlyList<PdfSource> sources, Metadata metadata, Encryption encryption, GlobalOptions options)
    {
        var pageList = pages.ToList();
        var target   = OutputTarget.Create(options, primaryInput);

        if (options.DryRun)
        {
            WriteResult(operation, target.Destination, pageList.Count, options, dryRun: true);
            return;
        }

        target.EnsureDirectory();
        using (var writer = new DocumentWriter(new SaveOption()))
        {
            writer.Set(metadata ?? new Metadata());
            writer.Set(encryption ?? new Encryption());
            writer.Add(pageList);
            writer.Add(sources.SelectMany(e => e.Attachments));
            foreach (var source in sources) source.TransferTo(writer);
            writer.Save(target.Working);
        }
        target.Commit();
        WriteResult(operation, target.Destination, pageList.Count, options, dryRun: false);
    }

    /* --------------------------------------------------------------------- */
    private void SaveSplitPdf(string operation, PdfSource source, IReadOnlyList<Page> pages,
        string outputDir, string name, string password, GlobalOptions options)
    {
        if (string.IsNullOrEmpty(outputDir)) throw ArgumentList.Usage("--split requires --output-dir.");
        SaveGroups(operation, source, pages.Select(e => (IReadOnlyList<Page>)new[] { e }).ToList(), outputDir, name, password, options);
    }

    /* --------------------------------------------------------------------- */
    private void SaveGroups(string operation, PdfSource source, IReadOnlyList<IReadOnlyList<Page>> groups,
        string outputDir, string name, string password, GlobalOptions options)
    {
        if (string.IsNullOrEmpty(outputDir)) throw ArgumentList.Usage($"{operation} requires --output-dir.");
        var dir     = Path.GetFullPath(outputDir);
        var results = new List<string>();
        var numbers = groups.Select(e => e.Select(p => p.Number).ToList()).ToList();

        if (!options.DryRun) Directory.CreateDirectory(dir);

        for (var i = 0; i < groups.Count; ++i)
        {
            var group = groups[i];
            var page  = group.FirstOrDefault()?.Number ?? (i + 1);
            var file  = Template(name, source.Path, page, i + 1, ".pdf");
            var dest  = Path.Combine(dir, file);

            if (File.Exists(dest) && !options.Overwrite)
            {
                throw new CliException(ExitCode.OutputExists, $"Output file already exists: {dest}");
            }

            results.Add(dest);
            if (options.DryRun) continue;

            using var fresh = PdfSource.Open(source.Path, password, saveMemory: false);
            using var writer = new DocumentWriter(new SaveOption());
            var pages = numbers[i].Select(e => fresh.Pages[e - 1]).ToList();
            writer.Set(source.Metadata);
            writer.Set(source.Encryption);
            writer.Add(pages);
            writer.Add(source.Attachments);
            fresh.TransferTo(writer);
            writer.Save(dest);
        }

        WriteResult(operation, results, options, groups.Sum(e => e.Count), options.DryRun);
    }

    /* --------------------------------------------------------------------- */
    private int ExtractPng(string input, string selector, string outputDir, string name,
        int dpi, string password, GlobalOptions options)
    {
        var full = Path.GetFullPath(input);
        PdfFileType.EnsureInput(full);

        using var renderer = new PdfiumRenderer(full, password);
        var selected = PageSelector.Select(selector, renderer.Pages.Count()).ToList();
        var scale    = dpi / 72.0;
        var results  = new List<string>();

        if (string.IsNullOrEmpty(outputDir))
        {
            if (selected.Count != 1 || string.IsNullOrEmpty(options.Output))
            {
                throw ArgumentList.Usage("PNG extraction needs -o for one page or --output-dir for multiple pages.");
            }
            results.Add(Path.GetFullPath(options.Output));
        }
        else
        {
            var dir = Path.GetFullPath(outputDir);
            if (!options.DryRun) Directory.CreateDirectory(dir);
            foreach (var page in selected)
            {
                results.Add(Path.Combine(dir, Template(name, full, page, results.Count + 1, ".png")));
            }
        }

        foreach (var result in results)
        {
            if (File.Exists(result) && !options.Overwrite)
            {
                throw new CliException(ExitCode.OutputExists, $"Output file already exists: {result}");
            }
        }

        if (!options.DryRun)
        {
            for (var i = 0; i < selected.Count; ++i)
            {
                var page = renderer.GetPage(selected[i]);
                using var image = renderer.Render(page, scale);
                if (image is System.Drawing.Bitmap bitmap) bitmap.SetResolution(dpi, dpi);
                image.Save(results[i], ImageFormat.Png);
            }
        }

        WriteResult("extract", results, options, selected.Count, options.DryRun);
        return (int)ExitCode.Success;
    }

    /* --------------------------------------------------------------------- */
    private void WriteResult(string operation, string output, int pages, GlobalOptions options, bool dryRun) =>
        WriteResult(operation, new[] { output }, options, pages, dryRun);

    /* --------------------------------------------------------------------- */
    private void WriteResult(string operation, IReadOnlyList<string> outputs, GlobalOptions options, int pages, bool dryRun)
    {
        if (options.Json)
        {
            _output.WriteLine(Json.Serialize(new Dictionary<string, object>
            {
                ["operation"] = operation,
                ["dryRun"]    = dryRun,
                ["pages"]     = pages,
                ["outputs"]   = outputs,
            }));
        }
        else if (!options.Quiet)
        {
            var verb = dryRun ? "Would write" : "Wrote";
            foreach (var output in outputs) _output.WriteLine($"{verb}: {output}");
        }
    }

    #endregion

    #region Helpers

    /* --------------------------------------------------------------------- */
    private IReadOnlyList<int> DetectBlankPages(string input, string password, double threshold)
    {
        using var renderer = new PdfiumRenderer(input, password);
        var dest = new List<int>();
        foreach (var page in renderer.Pages)
        {
            using var image = renderer.Render(page, 0.1);
            using var bmp = new System.Drawing.Bitmap(image);
            var total = bmp.Width * bmp.Height;
            var white = 0;
            for (var y = 0; y < bmp.Height; ++y)
            {
                for (var x = 0; x < bmp.Width; ++x)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.R >= 245 && c.G >= 245 && c.B >= 245) ++white;
                }
            }
            if ((white * 100.0 / Math.Max(total, 1)) >= threshold) dest.Add(page.Number);
        }
        return dest;
    }

    /* --------------------------------------------------------------------- */
    private static IReadOnlyList<Page> SelectInsertPages(PdfSource source, string selector)
    {
        if (string.IsNullOrEmpty(selector) || PdfFileType.IsImage(source.Path)) return source.Pages;
        return PageSelector.Select(selector, source.Pages.Count).Select(e => source.Pages[e - 1]).ToList();
    }

    /* --------------------------------------------------------------------- */
    private static int GetInsertIndex(string before, string after, string at, int count)
    {
        if (before != null) return PageSelector.ParsePage(before, count) - 1;
        if (after  != null) return PageSelector.ParsePage(after,  count);
        return at?.ToLowerInvariant() switch
        {
            "start" => 0,
            "end"   => count,
            _       => throw ArgumentList.Usage("--at must be start or end."),
        };
    }

    /* --------------------------------------------------------------------- */
    private static int GetMoveIndex(string before, string after, string to, int count, HashSet<int> selected)
    {
        if (to != null)
        {
            return to.ToLowerInvariant() switch
            {
                "start" => 0,
                "end"   => count - selected.Count,
                _       => throw ArgumentList.Usage("--to must be start or end."),
            };
        }

        var page = before != null ? PageSelector.ParsePage(before, count) : PageSelector.ParsePage(after, count);
        var baseIndex = before != null ? page - 1 : page;
        var removedBefore = selected.Count(e => e <= baseIndex);
        return Math.Max(0, Math.Min(baseIndex - removedBefore, count - selected.Count));
    }

    /* --------------------------------------------------------------------- */
    private static IReadOnlyList<string> Expand(IEnumerable<string> src)
    {
        var dest = new List<string>();
        foreach (var item in src)
        {
            if (item.IndexOfAny(new[] { '*', '?' }) < 0)
            {
                dest.Add(Path.GetFullPath(item));
                continue;
            }

            var dir = Path.GetDirectoryName(item);
            if (string.IsNullOrEmpty(dir)) dir = Directory.GetCurrentDirectory();
            var pattern = Path.GetFileName(item);
            var files = Directory.GetFiles(Path.GetFullPath(dir), pattern);
            if (files.Length == 0) throw new CliException(ExitCode.InputFileError, $"No files match: {item}");
            dest.AddRange(files);
        }
        return dest;
    }

    /* --------------------------------------------------------------------- */
    private static IReadOnlyList<string> Sort(IReadOnlyList<string> src, string sort)
    {
        return sort.ToLowerInvariant() switch
        {
            "none"     => src,
            "name"     => src.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToList(),
            "natural"  => src.OrderBy(e => e, new NaturalPathComparer()).ToList(),
            "created"  => src.OrderBy(File.GetCreationTimeUtc).ToList(),
            "modified" => src.OrderBy(File.GetLastWriteTimeUtc).ToList(),
            _          => throw ArgumentList.Usage($"Unknown sort mode: {sort}"),
        };
    }

    /* --------------------------------------------------------------------- */
    private static IEnumerable<Page> Ordered(IEnumerable<Page> src, string order)
    {
        return order.ToLowerInvariant() switch
        {
            "normal"  => src,
            "reverse" => src.Reverse(),
            _         => throw ArgumentList.Usage($"Unknown order: {order}"),
        };
    }

    /* --------------------------------------------------------------------- */
    private static Metadata FirstMetadata(IReadOnlyList<PdfSource> sources) =>
        sources.FirstOrDefault(e => PdfFileType.IsPdf(e.Path))?.Metadata ?? new Metadata();

    /* --------------------------------------------------------------------- */
    private static Metadata Copy(Metadata src) => new()
    {
        Version  = src.Version,
        Author   = src.Author,
        Title    = src.Title,
        Subject  = src.Subject,
        Keywords = src.Keywords,
        Creator  = src.Creator,
        Producer = src.Producer,
        Options  = src.Options,
    };

    /* --------------------------------------------------------------------- */
    private static ViewerOption ParseViewerOption(string src) => src.ToLowerInvariant() switch
    {
        "none"             => ViewerOption.None,
        "single-page"      => ViewerOption.SinglePage,
        "one-column"       => ViewerOption.OneColumn,
        "two-column-left"  => ViewerOption.TwoColumnLeft,
        "two-column-right" => ViewerOption.TwoColumnRight,
        "two-page-left"    => ViewerOption.TwoPageLeft,
        "two-page-right"   => ViewerOption.TwoPageRight,
        "outline"          => ViewerOption.Outline,
        "thumbnail"        => ViewerOption.Thumbnail,
        "full-screen"      => ViewerOption.FullScreen,
        "attachment"       => ViewerOption.Attachment,
        _                  => throw ArgumentList.Usage($"Unknown layout: {src}"),
    };

    /* --------------------------------------------------------------------- */
    private static Angle ParseAngle(string src)
    {
        if (src == null) throw ArgumentList.Usage("rotate requires --angle.");
        return src.ToLowerInvariant() switch
        {
            "left"  => new Angle(-90),
            "right" => new Angle(90),
            _       => int.TryParse(src, out var n) ? new Angle(n) : throw ArgumentList.Usage($"Invalid angle: {src}"),
        };
    }

    /* --------------------------------------------------------------------- */
    private static EncryptionMethod ParseEncryptionMethod(string src) => src.ToLowerInvariant() switch
    {
        "rc4-40"  => EncryptionMethod.Standard40,
        "rc4-128" => EncryptionMethod.Standard128,
        "aes-128" => EncryptionMethod.Aes128,
        "aes128"  => EncryptionMethod.Aes128,
        "aes-256" => EncryptionMethod.Aes256,
        "aes256"  => EncryptionMethod.Aes256,
        _         => throw ArgumentList.Usage($"Unknown encryption method: {src}"),
    };

    /* --------------------------------------------------------------------- */
    private static Permission BuildPermission(string allow, string deny)
    {
        var dest = allow != null ? new Permission(0) : new Permission();
        if (allow != null) ApplyPermission(dest, allow, PermissionValue.Allow);
        if (deny  != null) ApplyPermission(dest, deny,  PermissionValue.Deny);
        return dest;
    }

    /* --------------------------------------------------------------------- */
    private static void ApplyPermission(Permission dest, string src, PermissionValue value)
    {
        foreach (var token in src.Split(',').Select(e => e.Trim().ToLowerInvariant()).Where(e => e.Length > 0))
        {
            switch (token)
            {
                case "print":
                    dest.Print = value;
                    break;
                case "copy":
                    dest.CopyContents = value;
                    break;
                case "edit":
                case "modify":
                    dest.ModifyContents = value;
                    break;
                case "edit-pages":
                case "assemble":
                    dest.ModifyContents = value == PermissionValue.Allow ? PermissionValue.Restrict : PermissionValue.Deny;
                    break;
                case "accessibility":
                    dest.Accessibility = value;
                    break;
                case "form":
                    dest.InputForm = value;
                    break;
                case "annotate":
                    dest.ModifyAnnotations = value;
                    break;
                default:
                    throw ArgumentList.Usage($"Unknown permission: {token}");
            }
        }
    }

    /* --------------------------------------------------------------------- */
    private static int ParseInt(string src, int fallback) =>
        src == null ? fallback :
        int.TryParse(src, out var dest) ? dest :
        throw ArgumentList.Usage($"Invalid number: {src}");

    /* --------------------------------------------------------------------- */
    private static double ParseDouble(string src, double fallback) =>
        src == null ? fallback :
        double.TryParse(src, out var dest) ? dest :
        throw ArgumentList.Usage($"Invalid number: {src}");

    /* --------------------------------------------------------------------- */
    private static int CountSpecified(params string[] values) => values.Count(e => e != null);

    /* --------------------------------------------------------------------- */
    private static string Template(string template, string source, int page, int index, string extension)
    {
        var stem = Path.GetFileNameWithoutExtension(source);
        var src  = string.IsNullOrEmpty(template) ? "{stem}-{page:000}" + extension : template;
        if (Path.GetExtension(src).Length == 0) src += extension;

        return src
            .Replace("{stem}", stem)
            .Replace("{page}", page.ToString())
            .Replace("{page:00}", page.ToString("00"))
            .Replace("{page:000}", page.ToString("000"))
            .Replace("{page:0000}", page.ToString("0000"))
            .Replace("{index}", index.ToString())
            .Replace("{index:00}", index.ToString("00"))
            .Replace("{index:000}", index.ToString("000"))
            .Replace("{index:0000}", index.ToString("0000"));
    }

    /* --------------------------------------------------------------------- */
    private static IDictionary<string, object> MetadataData(Metadata src) => new Dictionary<string, object>
    {
        ["version"]  = src.Version.ToString(),
        ["title"]    = src.Title,
        ["author"]   = src.Author,
        ["subject"]  = src.Subject,
        ["keywords"] = src.Keywords,
        ["creator"]  = src.Creator,
        ["producer"] = src.Producer,
        ["layout"]   = src.Options.ToString(),
    };

    /* --------------------------------------------------------------------- */
    private static IDictionary<string, object> SecurityData(Encryption src) => new Dictionary<string, object>
    {
        ["enabled"]          = src.Enabled,
        ["openWithPassword"] = src.OpenWithPassword,
        ["method"]           = src.Method.ToString(),
        ["permissions"]      = new Dictionary<string, object>
        {
            ["print"]         = src.Permission.Print.ToString(),
            ["modify"]        = src.Permission.ModifyContents.ToString(),
            ["copy"]          = src.Permission.CopyContents.ToString(),
            ["accessibility"] = src.Permission.Accessibility.ToString(),
            ["annotate"]      = src.Permission.ModifyAnnotations.ToString(),
            ["form"]          = src.Permission.InputForm.ToString(),
        },
    };

    /* --------------------------------------------------------------------- */
    private void PrintMetadata(Metadata src)
    {
        _output.WriteLine("Metadata:");
        _output.WriteLine($"  Version: {src.Version}");
        _output.WriteLine($"  Title: {src.Title}");
        _output.WriteLine($"  Author: {src.Author}");
        _output.WriteLine($"  Subject: {src.Subject}");
        _output.WriteLine($"  Keywords: {src.Keywords}");
        _output.WriteLine($"  Creator: {src.Creator}");
        _output.WriteLine($"  Producer: {src.Producer}");
        _output.WriteLine($"  Layout: {src.Options}");
    }

    /* --------------------------------------------------------------------- */
    private void PrintSecurity(Encryption src)
    {
        _output.WriteLine("Security:");
        _output.WriteLine($"  Enabled: {src.Enabled}");
        _output.WriteLine($"  OpenWithPassword: {src.OpenWithPassword}");
        _output.WriteLine($"  Method: {src.Method}");
        _output.WriteLine($"  Print: {src.Permission.Print}");
        _output.WriteLine($"  Modify: {src.Permission.ModifyContents}");
        _output.WriteLine($"  Copy: {src.Permission.CopyContents}");
        _output.WriteLine($"  Accessibility: {src.Permission.Accessibility}");
        _output.WriteLine($"  Annotate: {src.Permission.ModifyAnnotations}");
        _output.WriteLine($"  Form: {src.Permission.InputForm}");
    }

    /* --------------------------------------------------------------------- */
    private static void Dispose(IEnumerable<PdfSource> sources)
    {
        foreach (var source in sources) source.Dispose();
    }

    #endregion

    #region Fields
    private readonly TextWriter _output;
    private readonly TextWriter _error;
    #endregion
}
