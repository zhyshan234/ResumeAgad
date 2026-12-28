using SkiaSharp;

namespace ResumeAgad.Core.Layout;

/// <summary>Turns a laid-out resume into a PDF that looks the same as the preview.</summary>
public static class ResumePdf
{
    // Windows allows 255 characters in a file name, but the folder's path often has to fit in 260 with it.
    private const int LongestFileName = 120;

    // Windows keeps these names for devices, even with an extension after them.
    private static readonly HashSet<string> DeviceNames = new(
        [
            "CON", "PRN", "AUX", "NUL",
            .. "0123456789¹²³".SelectMany(number => new[] { $"COM{number}", $"LPT{number}" }),
        ],
        StringComparer.OrdinalIgnoreCase);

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
        var name = Shorten(string.Join(" - ", parts));
        if (name == "")
            return "Resume";

        // Only the part before the first period counts, so "CON.v2" is not allowed either.
        return DeviceNames.Contains(name.Split('.')[0].Trim()) ? $"Resume - {name}" : name;
    }

    private static string Shorten(string name)
    {
        if (name.Length <= LongestFileName)
            return name;

        // Some characters, such as emoji, take two places and must not be cut in half.
        var length = char.IsHighSurrogate(name[LongestFileName - 1]) ? LongestFileName - 1 : LongestFileName;
        return name[..length].TrimEnd('.', ' ', '-');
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
