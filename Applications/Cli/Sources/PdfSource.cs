/* ------------------------------------------------------------------------- */
namespace Cube.Pdf.Cli;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cube.Pdf.Itext;
using ItextOpenOption = Cube.Pdf.Itext.OpenOption;
using ItextReader = Cube.Pdf.Itext.DocumentReader;

/* ------------------------------------------------------------------------- */
///
/// PdfSource
///
/// <summary>
/// Represents an input PDF or image file.
/// </summary>
///
/* ------------------------------------------------------------------------- */
internal sealed class PdfSource : IDisposable
{
    #region Constructors

    /* --------------------------------------------------------------------- */
    private PdfSource(string path, IDocumentReader reader, IReadOnlyList<Page> pages,
        Metadata metadata, Encryption encryption, IReadOnlyList<Attachment> attachments)
    {
        Path        = path;
        Reader      = reader;
        Pages       = pages;
        Metadata    = metadata;
        Encryption  = encryption;
        Attachments = attachments;
    }

    #endregion

    #region Properties

    /* --------------------------------------------------------------------- */
    public string Path { get; }

    /* --------------------------------------------------------------------- */
    public IDocumentReader Reader { get; private set; }

    /* --------------------------------------------------------------------- */
    public IReadOnlyList<Page> Pages { get; }

    /* --------------------------------------------------------------------- */
    public Metadata Metadata { get; }

    /* --------------------------------------------------------------------- */
    public Encryption Encryption { get; }

    /* --------------------------------------------------------------------- */
    public IReadOnlyList<Attachment> Attachments { get; }

    #endregion

    #region Methods

    /* --------------------------------------------------------------------- */
    public static PdfSource Open(string path, string password, bool fullAccess = false, bool saveMemory = false)
    {
        var full = System.IO.Path.GetFullPath(path);
        PdfFileType.EnsureInput(full);

        if (PdfFileType.IsImage(full))
        {
            var pages = new ImagePageCollection(full).ToList();
            return new(full, null, pages, new Metadata(), new Encryption(), Array.Empty<Attachment>());
        }

        var option = new ItextOpenOption { FullAccess = fullAccess, SaveMemory = saveMemory };
        var reader = new ItextReader(full, password ?? string.Empty, option);
        return new(full, reader, reader.Pages.ToList(), reader.Metadata, reader.Encryption, reader.Attachments.ToList());
    }

    /* --------------------------------------------------------------------- */
    public void TransferTo(IDocumentWriter writer)
    {
        if (Reader == null) return;
        writer.Add(Enumerable.Empty<Page>(), Reader);
        Reader = null;
    }

    /* --------------------------------------------------------------------- */
    public void Dispose()
    {
        Reader?.Dispose();
        Reader = null;
    }

    #endregion
}
