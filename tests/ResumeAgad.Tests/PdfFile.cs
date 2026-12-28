using System.Text;

namespace ResumeAgad.Tests;

/// <summary>Writes small PDFs by hand, for things the app's own PDFs never have.</summary>
public static class PdfFile
{
    /// <summary>Enough text to not look like a scan.</summary>
    public const string Paragraph =
        "Kept records for a small shop and answered questions from customers each day of the week";

    /// <param name="content">Drawing steps, with F1 as a regular font and F2 as a bold one. Y goes up from the bottom.</param>
    /// <param name="page">More settings for each page.</param>
    /// <param name="trailer">More settings for the file.</param>
    public static byte[] Create(string content, string page = "", string trailer = "", int pages = 1)
    {
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Count {pages} /Kids [{string.Join(' ', Enumerable.Range(6, pages).Select(id => $"{id} 0 R"))}] >>",
            $"<< /Length {content.Length} >>\nstream\n{content}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Times-Bold /Encoding /WinAnsiEncoding >>",
            .. Enumerable.Repeat(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /Contents 3 0 R "
                    + $"/Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> {page} >>",
                pages),
        ];

        var file = new StringBuilder("%PDF-1.4\n");
        var positions = new List<int>();
        foreach (var (index, text) in objects.Index())
        {
            positions.Add(file.Length);
            file.Append($"{index + 1} 0 obj\n{text}\nendobj\n");
        }

        var tableStart = file.Length;
        file.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var position in positions)
            file.Append($"{position:D10} 00000 n \n");
        file.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R {trailer} >>\nstartxref\n{tableStart}\n%%EOF");

        return Encoding.Latin1.GetBytes(file.ToString());
    }

    /// <summary>Steps that write a text. More steps, such as a color, can come before it.</summary>
    public static string Write(string text, double x, double y, double size = 11, string font = "F1", string steps = "") =>
        FormattableString.Invariant($"BT {steps} /{font} {size} Tf {x} {y} Td ({text}) Tj ET\n");
}
