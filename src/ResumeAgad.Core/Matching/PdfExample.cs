using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Exceptions;

namespace ResumeAgad.Core.Matching;

/// <summary>Reads the text of a PDF with its position and style.</summary>
internal static class PdfExample
{
    public static ExampleResult Read(byte[] bytes)
    {
        Example example;
        try
        {
            using var pdf = PdfDocument.Open(bytes, new ParsingOptions { SkipMissingFonts = true });
            var pages = Enumerable.Range(1, Math.Min(pdf.NumberOfPages, ExampleFile.MostPages)).Select(pdf.GetPage).Select(ReadPage);
            example = new Example([.. pages], pdf.NumberOfPages > ExampleFile.MostPages);
        }
        catch (PdfDocumentEncryptedException)
        {
            return new ExampleResult.NotRead("This PDF has a password. Save a copy without one and try again.");
        }
        catch (Exception)
        {
            // PdfPig throws many kinds of exceptions for damaged files, and does not list them.
            return new ExampleResult.NotRead("This PDF could not be opened. It may be damaged.");
        }

        return ExampleFile.HasTooLittleText(example)
            ? new ExampleResult.NotRead(
                "This PDF has almost no text to read. It may be a scan or a picture. Try the Word file, or a PDF saved from Word or Google Docs.")
            : new ExampleResult.Read(example);
    }

    private static ExamplePage ReadPage(UglyToad.PdfPig.Content.Page page)
    {
        var letters = page.Letters.Where(letter => IsVisible(letter, page))
            .Select(letter => PdfLetter.From(letter, page.Height));
        return PdfDrawings.On(page).ReadPage(page.Width, page.Height, letters);
    }

    // Scans made searchable have invisible text over the picture, which says nothing about how the page looks.
    private static bool IsVisible(Letter letter, UglyToad.PdfPig.Content.Page page) =>
        letter.RenderingMode is not (TextRenderingMode.Neither or TextRenderingMode.NeitherClip)
        && letter.TextOrientation == TextOrientation.Horizontal
        && letter.StartBaseLine.X >= 0 && letter.StartBaseLine.X <= page.Width
        && letter.StartBaseLine.Y >= 0 && letter.StartBaseLine.Y <= page.Height;
}
