using SkiaSharp;

namespace ResumeAgad.Core.Layout;

/// <summary>Turns a laid-out resume into a PDF that looks the same as the preview.</summary>
public static class ResumePdf
{
    /// <param name="title">The title PDF readers show, often in place of the file name.</param>
    public static byte[] Create(PageLayout layout, string title)
    {
        using var stream = new MemoryStream();
        var details = SKDocumentPdfMetadata.Default;
        details.Title = title;
        details.Creation = DateTime.Now;

        using (var document = SKDocument.CreatePdf(stream, details))
        {
            foreach (var page in layout.Pages)
            {
                var canvas = document.BeginPage((float)PageLayout.PageWidth, (float)PageLayout.PageHeight);
                PageDrawer.Draw(page, canvas);
                AddLinks(page, canvas);
                document.EndPage();
            }

            document.Close();
        }

        return stream.ToArray();
    }

    /// <summary>A file name made from the person's name and the resume's name, without an extension.</summary>
    public static string SuggestFileName(string personName, string resumeName)
    {
        var parts = new[] { personName, resumeName }.Select(WithoutForbiddenCharacters).Where(part => part != "");
        var name = string.Join(" - ", parts);
        return name == "" ? "Resume" : name;
    }

    // Makes the area around each link's text clickable.
    private static void AddLinks(Page page, SKCanvas canvas)
    {
        foreach (var text in page.Texts.Where(text => text.Style.Link is not null))
        {
            var area = SKRect.Create(
                (float)text.X, (float)(text.Y - text.Style.Size * 0.9), (float)text.Width, (float)(text.Style.Size * 1.12));
            using var address = canvas.DrawUrlAnnotation(area, text.Style.Link!);
        }
    }

    // Windows does not allow these characters in file names, or a period at the end.
    private static string WithoutForbiddenCharacters(string text)
    {
        var allowed = text.Select(character =>
            char.IsControl(character) || "\\/:*?\"<>|".Contains(character) ? ' ' : character);
        var words = string.Concat(allowed).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words).TrimEnd('.', ' ');
    }
}
