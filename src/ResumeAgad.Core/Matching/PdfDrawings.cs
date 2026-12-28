using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics;

namespace ResumeAgad.Core.Matching;

/// <summary>Finds the lines, filled areas and bullets that are drawn on a page of a PDF.</summary>
internal static class PdfDrawings
{
    // Rectangles have 5 steps and rounded ones 9 or 10. Pictures and icons have more.
    private const int MostAreaSteps = 10;

    public static PageDrawings On(UglyToad.PdfPig.Content.Page page)
    {
        List<(PageBox Box, string Color)> lines = [];
        List<PageArea> areas = [];
        List<PageBox> dots = [];
        foreach (var path in page.Paths.Where(path => path.IsFilled || path.IsStroked))
        {
            var boxes = path.Select(part => (Part: part, Box: Around(part.GetBoundingRectangle(), page.Height)))
                .Where(part => part.Box is not null)
                .Select(part => (part.Part, Box: part.Box!))
                .ToList();
            dots.AddRange(boxes.Select(part => part.Box)
                .Where(box => box.Width < PageDrawings.ShortestLine && box.Height < PageDrawings.ShortestLine));

            if (path.IsFilled)
            {
                var color = PdfLetter.HexOf(path.FillColor);
                lines.AddRange(boxes.Where(part => part.Box.Height <= PageDrawings.ThickestLine)
                    .Select(part => (part.Box, color)));
                areas.Add(new PageArea(
                    [
                        .. boxes.Where(part => part.Box.Height > PageDrawings.ThickestLine
                                && part.Part.Commands.Count <= MostAreaSteps)
                            .Select(part => part.Box),
                    ],
                    color));
            }

            if (path.IsStroked)
            {
                var color = PdfLetter.HexOf(path.StrokeColor);
                lines.AddRange(path.SelectMany(part => part.Commands).OfType<PdfSubpath.Line>()
                    .Where(line => Math.Abs(line.From.Y - line.To.Y) < 0.5)
                    .Select(line => (Between(line.From, line.To, page.Height), color)));
            }
        }

        return new PageDrawings(areas, lines, dots);
    }

    private static PageBox? Around(PdfRectangle? area, double pageHeight) =>
        area is { } box ? Between(box.BottomLeft, box.TopRight, pageHeight) : null;

    // A PDF measures up from the bottom of the page, and can give the corners in any order.
    private static PageBox Between(PdfPoint one, PdfPoint other, double pageHeight) => new(
        Math.Min(one.X, other.X),
        pageHeight - Math.Max(one.Y, other.Y),
        Math.Max(one.X, other.X),
        pageHeight - Math.Min(one.Y, other.Y));
}
