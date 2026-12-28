namespace ResumeAgad.Core.Layout;

/// <summary>A full-width strip of the page. Its texts and rules are positioned from the strip's own top.</summary>
internal record Row(double Height)
{
    /// <summary>Space above the row, left out at the top of a page.</summary>
    public double SpaceBefore { get; init; }

    /// <summary>Keeps this row on the same page as the next one.</summary>
    public bool KeepWithNext { get; init; }

    public ImmutableList<PlacedText> Texts { get; init; } = [];
    public ImmutableList<PlacedRule> Rules { get; init; } = [];
}

/// <summary>Stacks rows down the page and starts a new page when one is full.</summary>
internal static class PageBreaker
{
    public static PageLayout Break(IReadOnlyList<Row> rows, double pageWidth, double pageHeight, double margin)
    {
        var blank = new Page(pageWidth, pageHeight, [], []);
        var bottom = pageHeight - margin;
        var pages = new List<Page> { blank };
        var y = margin;

        void StartPage()
        {
            pages.Add(blank);
            y = margin;
        }

        bool PageIsEmpty() => y == margin;

        void Place(Row row)
        {
            // Only a group taller than a whole page is split here.
            if (!PageIsEmpty() && y + row.SpaceBefore + row.Height > bottom)
                StartPage();

            var top = PageIsEmpty() ? y : y + row.SpaceBefore;
            pages[^1] = pages[^1] with
            {
                Texts = pages[^1].Texts.AddRange(row.Texts.Select(text => text with { Y = text.Y + top })),
                Rules = pages[^1].Rules.AddRange(row.Rules.Select(rule => rule with { Y = rule.Y + top })),
            };
            y = top + row.Height;
        }

        for (var next = 0; next < rows.Count;)
        {
            var group = GroupAt(rows, next);
            if (!PageIsEmpty() && y + group.Sum(row => row.SpaceBefore + row.Height) > bottom)
                StartPage();

            group.ForEach(Place);
            next += group.Count;
        }

        return new PageLayout([.. pages]);
    }

    private static List<Row> GroupAt(IReadOnlyList<Row> rows, int start)
    {
        var end = start;
        while (rows[end].KeepWithNext && end < rows.Count - 1)
            end++;

        return [.. rows.Skip(start).Take(end - start + 1)];
    }
}
