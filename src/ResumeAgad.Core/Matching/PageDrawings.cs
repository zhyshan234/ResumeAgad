namespace ResumeAgad.Core.Matching;

/// <summary>The lines, filled areas and bullets that are drawn on a page, not typed.</summary>
internal class PageDrawings
{
    public const double ThickestLine = 3;
    public const double ShortestLine = 13;

    // Dotted lines can be drawn as many short ones.
    private const double DotGap = 3;

    private readonly ImmutableList<PageArea> _areas;
    private readonly List<PageBox> _lines;
    private readonly ImmutableList<PageBox> _dots;

    /// <param name="areas">The filled areas in the order they are drawn.</param>
    /// <param name="dots">Small shapes that can be bullets.</param>
    public PageDrawings(
        IEnumerable<PageArea> areas, IEnumerable<(PageBox Box, string Color)> lines, IEnumerable<PageBox> dots)
    {
        _areas = [.. areas];
        _dots = [.. dots];

        // A line in the color of the page or bar it is on cannot be seen.
        _lines = JoinDots(lines
            .Where(line => line.Color != ColorAt(line.Box.Left + line.Box.Width / 2, line.Box.Top))
            .Select(line => line.Box));
    }

    /// <summary>Joins the letters of the page into rows, and adds what is drawn around them.</summary>
    public ExamplePage ReadPage(double width, double height, IEnumerable<PageLetter> letters)
    {
        var rows = TextRows.From(letters).Select(texts => new ExampleRow(
            [.. texts.Select((text, index) => AddDrawings(text, index == 0 ? 0 : texts[index - 1].Right, width))]));

        return new ExamplePage(width, height, [.. rows]);
    }

    // Later areas cover earlier ones.
    public string ColorAt(double x, double y) =>
        _areas.LastOrDefault(area => area.Contains(x, y))?.Color ?? ExampleText.White;

    private ExampleText AddDrawings(ExampleText text, double textBeforeEnds, double pageWidth) => text with
    {
        Background = ColorBehind(text),
        HasLine = HasLineUnder(text) || HasLineBeside(text, pageWidth),
        LineAboveStart = StartOfLineAbove(text),
        HasBullet = text.HasBullet || HasBulletBefore(text, textBeforeEnds),
    };

    private string ColorBehind(ExampleText text) =>
        ColorAt(text.X + Math.Min(text.Width, text.Size) / 2, text.Y - text.Size * 0.35);

    private bool HasLineUnder(ExampleText text) => _lines.Any(line =>
        line.Top > text.Y && line.Top <= text.Y + text.Size * 1.1
        && Math.Min(line.Right, text.Right) - Math.Max(line.Left, text.X) >= text.Width / 2);

    private double? StartOfLineAbove(ExampleText text) => _lines
        .Where(line => line.Top < text.Y - text.Size * 0.9 && line.Top > text.Y - text.Size * 3.5
            && line.Left <= text.X && line.Right >= text.Right)
        .MaxBy(line => line.Top)?.Left;

    /// <summary>Whether a line starts right after the text and fills much of the space to its right.</summary>
    private bool HasLineBeside(ExampleText text, double pageWidth) => _lines.Any(line =>
        line.Top > text.Y - text.Size * 0.75 && line.Top <= text.Y
        && line.Left >= text.Right - 1 && line.Left < text.Right + text.Size * 2
        && line.Width > pageWidth * 0.2);

    /// <param name="textBeforeEnds">Where the text before this one in the row ends. Its bullet, if any, is further left.</param>
    private bool HasBulletBefore(ExampleText text, double textBeforeEnds)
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

    private static List<PageBox> JoinDots(IEnumerable<PageBox> lines)
    {
        List<PageBox> joined = [];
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
}
