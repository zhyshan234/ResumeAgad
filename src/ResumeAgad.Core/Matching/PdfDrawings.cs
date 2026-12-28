using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics;

namespace ResumeAgad.Core.Matching;

/// <summary>The lines, filled areas and bullets that are drawn on a page of a PDF, not typed.</summary>
internal class PdfDrawings
{
    private const double ThickestLine = 3;
    private const double ShortestLine = 13;

    // Dotted lines can be drawn as many short ones.
    private const double DotGap = 3;

    // Rectangles have 5 steps and rounded ones 9 or 10. Pictures and icons have more.
    private const int MostAreaSteps = 10;

    private readonly List<Area> _areas = [];
    private readonly List<Box> _lines;
    private readonly List<Box> _dots = [];

    private PdfDrawings(UglyToad.PdfPig.Content.Page page)
    {
        List<(Box Box, string Color)> lines = [];
        foreach (var path in page.Paths.Where(path => path.IsFilled || path.IsStroked))
        {
            var boxes = path.Select(part => (Part: part, Box: Box.Around(part.GetBoundingRectangle(), page.Height)))
                .Where(part => part.Box is not null)
                .Select(part => (part.Part, Box: part.Box!))
                .ToList();
            _dots.AddRange(boxes.Select(part => part.Box)
                .Where(box => box.Width < ShortestLine && box.Height < ShortestLine));

            if (path.IsFilled)
            {
                var color = PdfLetter.HexOf(path.FillColor);
                lines.AddRange(boxes.Where(part => part.Box.Height <= ThickestLine).Select(part => (part.Box, color)));
                _areas.Add(new Area(
                    [
                        .. boxes.Where(part => part.Box.Height > ThickestLine && part.Part.Commands.Count <= MostAreaSteps)
                            .Select(part => part.Box),
                    ],
                    color));
            }

            if (path.IsStroked)
            {
                var color = PdfLetter.HexOf(path.StrokeColor);
                lines.AddRange(path.SelectMany(part => part.Commands).OfType<PdfSubpath.Line>()
                    .Where(line => Math.Abs(line.From.Y - line.To.Y) < 0.5)
                    .Select(line => (Box.Between(line.From, line.To, page.Height), color)));
            }
        }

        // A line in the color of the page or bar it is on cannot be seen.
        _lines = JoinDots(lines
            .Where(line => line.Color != ColorAt(line.Box.Left + line.Box.Width / 2, line.Box.Top))
            .Select(line => line.Box));
    }

    public static PdfDrawings On(UglyToad.PdfPig.Content.Page page) => new(page);

    public string ColorBehind(ExampleText text) =>
        ColorAt(text.X + Math.Min(text.Width, text.Size) / 2, text.Y - text.Size * 0.35);

    public bool HasLineUnder(ExampleText text) => _lines.Any(line =>
        line.Top > text.Y && line.Top <= text.Y + text.Size * 1.1
        && Math.Min(line.Right, text.Right) - Math.Max(line.Left, text.X) >= text.Width / 2);

    /// <summary>Whether a line starts right after the text and fills much of the space to its right.</summary>
    public bool HasLineBeside(ExampleText text, double pageWidth) => _lines.Any(line =>
        line.Top > text.Y - text.Size * 0.75 && line.Top <= text.Y
        && line.Left >= text.Right - 1 && line.Left < text.Right + text.Size * 2
        && line.Width > pageWidth * 0.2);

    /// <param name="textBeforeEnds">Where the text before this one in the row ends. Its bullet, if any, is further left.</param>
    public bool HasBulletBefore(ExampleText text, double textBeforeEnds)
    {
        var near = _dots.Where(dot =>
            dot.Right <= text.X && dot.Left >= Math.Max(textBeforeEnds, text.X - text.Size * 2.3)
            && dot.Top >= text.Y - text.Size && dot.Bottom <= text.Y + text.Size * 0.1).ToList();
        if (near.Count == 0)
            return false;

        // Icons are larger than bullets, or made of parts that are larger together.
        var width = near.Max(dot => dot.Right) - near.Min(dot => dot.Left);
        var height = near.Max(dot => dot.Bottom) - near.Min(dot => dot.Top);
        return Math.Max(width, height) < text.Size * 0.6 && Math.Min(width, height) > text.Size * 0.08;
    }

    // Later areas cover earlier ones.
    private string ColorAt(double x, double y) =>
        _areas.LastOrDefault(area => area.Contains(x, y))?.Color ?? ExampleText.White;

    private static List<Box> JoinDots(IEnumerable<Box> lines)
    {
        List<Box> joined = [];
        foreach (var line in lines.OrderBy(line => Math.Round(line.Top)).ThenBy(line => line.Left))
        {
            if (joined.Count > 0 && joined[^1] is var last
                && Math.Abs(last.Top - line.Top) < 1 && line.Left - last.Right <= DotGap)
                joined[^1] = last with { Right = Math.Max(last.Right, line.Right) };
            else
                joined.Add(line);
        }

        return [.. joined.Where(line => line.Width >= ShortestLine)];
    }

    /// <summary>A part of the page, measured from its top left corner.</summary>
    private record Box(double Left, double Top, double Right, double Bottom)
    {
        public double Width => Right - Left;

        public double Height => Bottom - Top;

        public static Box? Around(PdfRectangle? area, double pageHeight) =>
            area is { } box ? Between(box.BottomLeft, box.TopRight, pageHeight) : null;

        // A PDF measures up from the bottom of the page, and can give the corners in any order.
        public static Box Between(PdfPoint one, PdfPoint other, double pageHeight) => new(
            Math.Min(one.X, other.X),
            pageHeight - Math.Max(one.Y, other.Y),
            Math.Max(one.X, other.X),
            pageHeight - Math.Min(one.Y, other.Y));

        public bool Contains(double x, double y) => x >= Left && x <= Right && y >= Top && y <= Bottom;
    }

    private record Area(ImmutableList<Box> Boxes, string Color)
    {
        // A frame is a box with another inside it, and the space inside both is not filled.
        public bool Contains(double x, double y) => Boxes.Count(box => box.Contains(x, y)) % 2 == 1;
    }
}
