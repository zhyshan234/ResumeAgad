namespace ResumeAgad.Core.Layout;

/// <summary>A strip of the page, or of a column. Its texts and rules are positioned from the strip's own top.</summary>
internal record Row(double Height)
{
    /// <summary>Space above the row, left out at the top of a page.</summary>
    public double SpaceBefore { get; init; }

    /// <summary>Keeps this row on the same page as the next one.</summary>
    public bool KeepWithNext { get; init; }

    public ImmutableList<PlacedText> Texts { get; init; } = [];
    public ImmutableList<PlacedRule> Rules { get; init; } = [];

    /// <summary>What is drawn around this row, together with the rows next to it that have the same frame.</summary>
    public Frame? Frame { get; init; }

    /// <summary>The space between the row and the top or bottom of its frame.</summary>
    public double FramePadding { get; init; }
}

/// <summary>Lines around rows. A frame that goes on to another page is closed on each one.</summary>
/// <param name="color">The color of the sides and the bottom.</param>
/// <param name="isAlwaysThickOnTop">If this is false, only a frame at the top of a page has a thick line there.</param>
internal class Frame(double left, double width, string color, string topColor, bool isAlwaysThickOnTop)
{
    private const double Thin = 0.75;
    private const double Thick = 2.5;

    public IEnumerable<PlacedRule> LinesAround(double top, double bottom, bool isAtPageTop) =>
    [
        new(left, top, Thin, bottom - top, color),
        new(left + width - Thin, top, Thin, bottom - top, color),
        new(left, bottom - Thin, width, Thin, color),
        new(left, top, width, isAlwaysThickOnTop || isAtPageTop ? Thick : Thin, topColor),
    ];
}

/// <summary>Where a frame is on a page.</summary>
internal record PlacedFrame(Frame Frame, double Top, double Bottom);

/// <summary>What a column has on one page.</summary>
internal record ColumnPart(ImmutableList<PlacedText> Texts, ImmutableList<PlacedRule> Rules, ImmutableList<PlacedFrame> Frames, double Bottom);

/// <summary>Stacks rows down the page and starts a new page when one is full.</summary>
internal static class PageBreaker
{
    /// <param name="start">Where the rows start on the first page. On the others, they start at the margin.</param>
    /// <returns>One part for each page.</returns>
    public static ImmutableList<ColumnPart> Break(IReadOnlyList<Row> rows, double pageHeight, double margin, double start)
    {
        var bottom = pageHeight - margin;
        List<ColumnPart> parts = [new([], [], [], start)];
        var isEmpty = true;

        void StartPage()
        {
            parts.Add(new([], [], [], margin));
            isEmpty = true;
        }

        // A page that has nothing yet has no more room than the next one, unless the column starts lower on it.
        bool CanMove() => !isEmpty || parts[^1].Bottom > margin;

        double TopOf(Row row) => parts[^1].Bottom + (!isEmpty ? row.SpaceBefore : row.Frame is null ? 0 : row.FramePadding);

        void Place(Row row)
        {
            // Only a group taller than a whole page is split here.
            if (CanMove() && TopOf(row) + row.Height + row.FramePadding > bottom)
                StartPage();

            var (part, top) = (parts[^1], TopOf(row));
            parts[^1] = new(
                part.Texts.AddRange(row.Texts.Select(text => text with { Y = text.Y + top })),
                part.Rules.AddRange(row.Rules.Select(rule => rule with { Y = rule.Y + top })),
                AddFrame(part.Frames, row, top),
                top + row.Height);
            isEmpty = false;
        }

        for (var next = 0; next < rows.Count;)
        {
            var group = GroupAt(rows, next);
            var height = group.Sum(row => row.Height) + group.Skip(1).Sum(row => row.SpaceBefore) + group[^1].FramePadding;
            if (CanMove() && TopOf(group[0]) + height > bottom)
                StartPage();

            group.ForEach(Place);
            next += group.Count;
        }

        return [.. parts];
    }

    /// <summary>Puts columns on the same pages, in reading order.</summary>
    /// <param name="endTogether">Whether the last frames on each page end at the same height.</param>
    public static PageLayout Join(
        IReadOnlyList<ImmutableList<ColumnPart>> columns, double pageWidth, double pageHeight, double margin, bool endTogether) =>
        new([.. Enumerable.Range(0, columns.Max(column => column.Count)).Select(number =>
        {
            var parts = columns.Where(column => column.Count > number).Select(column => column[number]).ToList();
            var lowest = parts.SelectMany(part => part.Frames).Select(frame => frame.Bottom).DefaultIfEmpty().Max();
            var frames = parts.Skip(endTogether ? 1 : parts.Count).Where(part => !part.Frames.IsEmpty)
                .Select(part => part.Frames[^1]).ToHashSet();
            return new Page(
                pageWidth,
                pageHeight,
                [.. parts.SelectMany(part => part.Texts)],
                [
                    .. parts.SelectMany(part => part.Rules),
                    .. parts.SelectMany(part => part.Frames).SelectMany(frame => frame.Frame.LinesAround(
                        frame.Top, frames.Contains(frame) ? lowest : frame.Bottom, isAtPageTop: frame.Top <= margin)),
                ]);
        })]);

    private static ImmutableList<PlacedFrame> AddFrame(ImmutableList<PlacedFrame> frames, Row row, double top)
    {
        if (row.Frame is null)
            return frames;

        var bottom = top + row.Height + row.FramePadding;
        return !frames.IsEmpty && frames[^1].Frame == row.Frame
            ? frames.SetItem(frames.Count - 1, frames[^1] with { Bottom = bottom })
            : frames.Add(new PlacedFrame(row.Frame, top - row.FramePadding, bottom));
    }

    private static List<Row> GroupAt(IReadOnlyList<Row> rows, int start)
    {
        var end = start;
        while (rows[end].KeepWithNext && end < rows.Count - 1)
            end++;

        return [.. rows.Skip(start).Take(end - start + 1)];
    }
}
