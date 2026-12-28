using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Exceptions;

namespace ResumeAgad.Core.Matching;

/// <summary>Reads the text of a PDF with its position and style.</summary>
internal static class PdfExample
{
    // The first pages show the layout. Later ones only take time.
    private const int MostPages = 4;

    // A scan can still have a few letters, such as a page number or the name of the scanning app.
    private const int FewestLetters = 80;

    public static ExampleResult Read(byte[] bytes)
    {
        Example example;
        try
        {
            using var pdf = PdfDocument.Open(bytes, new ParsingOptions { SkipMissingFonts = true });
            var pages = Enumerable.Range(1, Math.Min(pdf.NumberOfPages, MostPages)).Select(pdf.GetPage).Select(ReadPage);
            example = new Example([.. pages], pdf.NumberOfPages > MostPages);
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

        var letters = example.Pages.SelectMany(page => page.Rows).SelectMany(row => row.Texts).Sum(text => text.Text.Length);
        return letters < FewestLetters
            ? new ExampleResult.NotRead(
                "This PDF has almost no text to read. It may be a scan or a picture. Try a PDF saved from Word or Google Docs.")
            : new ExampleResult.Read(example);
    }

    private static ExamplePage ReadPage(UglyToad.PdfPig.Content.Page page)
    {
        var drawings = PdfDrawings.On(page);
        var letters = page.Letters.Where(letter => IsVisible(letter, page))
            .Select(letter => PdfLetter.From(letter, page.Height));
        var rows = PdfTextRows.From(letters).Select(texts => new ExampleRow(
            [.. texts.Select((text, index) => AddDrawings(text, index == 0 ? 0 : texts[index - 1].Right, drawings, page.Width))]));

        return new ExamplePage(page.Width, page.Height, [.. rows]);
    }

    // Scans made searchable have invisible text over the picture, which says nothing about how the page looks.
    private static bool IsVisible(Letter letter, UglyToad.PdfPig.Content.Page page) =>
        letter.RenderingMode is not (TextRenderingMode.Neither or TextRenderingMode.NeitherClip)
        && letter.TextOrientation == TextOrientation.Horizontal
        && letter.StartBaseLine.X >= 0 && letter.StartBaseLine.X <= page.Width
        && letter.StartBaseLine.Y >= 0 && letter.StartBaseLine.Y <= page.Height;

    private static ExampleText AddDrawings(
        ExampleText text, double textBeforeEnds, PdfDrawings drawings, double pageWidth) => text with
    {
        Background = drawings.ColorBehind(text),
        HasLine = drawings.HasLineUnder(text) || drawings.HasLineBeside(text, pageWidth),
        HasBullet = text.HasBullet || drawings.HasBulletBefore(text, textBeforeEnds),
    };
}
