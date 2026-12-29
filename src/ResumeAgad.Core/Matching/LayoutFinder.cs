namespace ResumeAgad.Core.Matching;

/// <summary>Works out which sections an example has, their order and how it looks.</summary>
public static class LayoutFinder
{
    // Fewer than this could be ordinary bold words in a letter or an article.
    private const int FewestTopics = 2;

    private const int ParagraphLine = 60;

    public static LayoutResult Find(Example example)
    {
        var texts = PageText.AllIn(example);
        if (texts.IsEmpty)
            return NoHeadings();

        var textSize = PageText.MostCommon(texts, text => Math.Round(text.Size * 4) / 4);
        var finder = new HeadingFinder(texts, textSize);
        var known = finder.FindKnown();
        var columns = ExampleColumns.Find(texts, known);
        var headings = columns.Order(finder.AddUnusual(known, columns));
        var hasTwoColumns = columns.FillMuchOfPage(headings);

        var sections = headings
            .Select(heading => new ExampleSection(heading.Title, TopicOf(heading, columns.TextsUnder(heading, headings)))
            {
                OtherTopics = HeadingWords.OtherTopicsOf(heading.Title),
                IsInSide = hasTwoColumns && columns.IsSide(heading.First),
            })
            .Where(section => section.Topic != ExampleTopic.Contact)

            // The same heading again goes on with the section on the next page.
            .DistinctBy(section => section.Title.ToUpperInvariant())
            .ToImmutableList();
        if (sections.Select(section => section.Topic).Where(topic => topic != ExampleTopic.Other).Distinct().Count() < FewestTopics)
            return NoHeadings();

        if (sections.TrueForAll(section => section.Topic != ExampleTopic.Summary) && StartsWithSummary(texts, known[0], textSize))
            sections = sections.Insert(0, new ExampleSection("", ExampleTopic.Summary));

        var inMainColumn = headings.RemoveAll(heading => columns.IsSide(heading.First));
        return new LayoutResult.Found(new ExampleLayout(
            sections,
            LookFinder.Find(texts, headings, inMainColumn, columns, hasTwoColumns, textSize) with
            {
                OrganizationFirst = HasOrganizationFirst(),
                SideColumn = !hasTwoColumns ? SideColumn.None : columns.IsRightMain ? SideColumn.Left : SideColumn.Right,
            },
            textSize,
            hasTwoColumns || HasSideWithoutHeadings(texts, known)));

        // A school can come first even where the job title does, so it only counts when there are no jobs.
        bool HasOrganizationFirst()
        {
            var jobs = headings.FindAll(heading => heading.Topic == ExampleTopic.Experience);
            var entries = jobs.IsEmpty ? headings.FindAll(heading => heading.Topic == ExampleTopic.Education) : jobs;
            return entries
                .Select(heading => EntryOrder.IsOrganizationFirst(columns.TextsUnder(heading, headings)))
                .FirstOrDefault(isFirst => isFirst is not null) ?? false;
        }
    }

    private static LayoutResult.NotFound NoHeadings() => new(
        "The app could not find clear section headings, such as Experience or Education, in this file. Try another example.");

    // Some examples have their contact details under a heading such as Profile.
    private static ExampleTopic TopicOf(Heading heading, IEnumerable<PageText> under)
    {
        if (heading.Topic == ExampleTopic.Summary && under.ToList() is var texts
            && texts.Exists(text => text.HasContactDetail) && !texts.Exists(text => text.Text.Text.Length > ParagraphLine))
            return ExampleTopic.Contact;

        return heading.Topic ?? ExampleTopic.Other;
    }

    // Two long lines above the first heading are a paragraph. Contact details can take one long line.
    private static bool StartsWithSummary(ImmutableList<PageText> texts, Heading first, double textSize) =>
        texts.Count(text => text.Place.CompareTo(first.First.Place) < 0 && text.Text.Text.Length > ParagraphLine
            && text.Text.Size < textSize * 1.3 && !text.HasContactDetail) > 1;

    // Contact details beside the sections can have no heading of their own.
    private static bool HasSideWithoutHeadings(ImmutableList<PageText> texts, ImmutableList<Heading> headings) =>
        headings.TrueForAll(heading => heading.First.Text.X > heading.First.PageWidth * 0.3)
        && headings.Max(heading => heading.First.Text.X) - headings.Min(heading => heading.First.Text.X) < 12
        && texts.Exists(text => text.Text.X < text.PageWidth / 4 && text.HasContactDetail
            && text.Place.CompareTo(headings[0].First.Place) > 0);
}
