using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Matching;

/// <summary>
/// How a resume would follow an example: which saved section fills each of its headings, and the look. The app suggests one,
/// and the user can correct it. It is only kept in memory, until a resume is made from it.
/// </summary>
public partial record LayoutMatch(ImmutableList<MatchedSection> Sections, ResumeLook Look)
{
    private static readonly ImmutableHashSet<string> SmallWords = ["and", "or", "of", "the", "for", "in", "at", "to", "on", "my", "me"];

    /// <summary>Suggests which saved section fills each heading. Each saved section is used at most once.</summary>
    public static LayoutMatch From(ExampleLayout layout, SavedData data)
    {
        // Sections that are on come first, because the user already wants those on resumes.
        var free = data.Sections.OrderBy(section => !section.IsOn).ToList();
        var ids = new string?[layout.Sections.Count];

        // The surest matches go first, so a heading such as Technical Skills does not take the section that Skills should have.
        foreach (var matches in new Func<ExampleSection, Section, bool>[] { HaveSameTitle, HaveSameTopic, HasKindOfTopic })
        {
            foreach (var (index, example) in layout.Sections.Index())
            {
                if (ids[index] is null && free.Find(section => matches(example, section)) is { } found)
                {
                    ids[index] = found.Id;
                    free.Remove(found);
                }
            }
        }

        var sections = ImmutableList.CreateBuilder<MatchedSection>();
        foreach (var (index, example) in layout.Sections.Index())
        {
            sections.Add(new MatchedSection(ToTitleCase(example.Title), ids[index]) { IsInSide = example.IsInSide });

            // A heading such as Education & Certifications has room for two saved sections.
            foreach (var topic in example.OtherTopics.Select(topic => new ExampleSection("", topic)))
            {
                if ((free.Find(section => HaveSameTopic(topic, section)) ?? free.Find(section => HasKindOfTopic(topic, section))) is { } found)
                {
                    sections.Add(new MatchedSection("", found.Id) { SharesHeading = true, IsInSide = example.IsInSide });
                    free.Remove(found);
                }
            }
        }

        return new LayoutMatch(sections.ToImmutable(), layout.Look);
    }

    /// <summary>Whether another heading above this one already uses the same saved section. A resume can show a section only once.</summary>
    public bool IsRepeated(int index) =>
        Sections[index] is { IsUsed: true, SectionId: { } id }
        && Sections.Take(index).Any(section => section.IsUsed && section.SectionId == id);

    /// <summary>The saved sections with something in them that no heading uses, so the resume leaves them out.</summary>
    public ImmutableList<Section> LeftOut(SavedData data) => data.Sections.FindAll(section =>
        section.IsOn && HasContent(section) && !Sections.Exists(heading => heading.IsUsed && heading.SectionId == section.Id));

    /// <summary>
    /// Adds a resume that follows the example. It hides saved sections that no heading uses. Headings without a saved section
    /// add an empty one, and a section that is off is turned on. The other resumes hide both, so they stay as they are.
    /// </summary>
    /// <param name="name">What to call it. If this is blank, it gets a numbered name.</param>
    /// <param name="copyOf">The ID of the resume whose choices to start with, or null to start with everything.</param>
    public SavedData AddResume(SavedData data, string id, string name, DateTimeOffset now, string? copyOf = null)
    {
        var used = Sections
            .Where((heading, index) => heading.IsUsed && !IsRepeated(index))
            .Select((heading, index) => (
                Title: TitleOf(heading, data),
                heading.IsInSide,
                Section: data.Sections.Find(section => section.Id == heading.SectionId)
                    ?? new Section { Id = $"{id}-{index + 1}", Kind = SectionKind.Custom, Title = heading.Title }))
            .ToImmutableList();
        var usedIds = used.ConvertAll(heading => heading.Section.Id);
        var added = used.ConvertAll(heading => heading.Section).RemoveAll(data.Sections.Contains);
        var newToResumes = added.Concat(data.Sections.Where(section => !section.IsOn && usedIds.Contains(section.Id)))
            .Select(section => section.Id)
            .ToImmutableHashSet();

        var changed = data with
        {
            Sections = [.. data.Sections.Select(section => newToResumes.Contains(section.Id) ? section with { IsOn = true } : section), .. added],
            Resumes = data.Resumes.ConvertAll(resume => resume with { HiddenIds = resume.HiddenIds.Union(newToResumes) }),
        };
        return changed.AddResume(id, name, now, copyOf).ChangeResume(id, resume =>
        {
            var unusedIds = changed.Sections.Select(section => section.Id).Except(usedIds);
            resume = resume with
            {
                HiddenIds = resume.HiddenIds.Except(usedIds).Union(unusedIds),
                SectionOrder = [.. usedIds, .. resume.SectionOrder.Except(usedIds)],
                Look = Look,

                // Without a side column nothing was decided, so the sections go where they usually do if the user adds one.
                InSideColumn = Look.SideColumn == SideColumn.None
                    ? resume.InSideColumn
                    : used.ToImmutableDictionary(heading => heading.Section.Id, heading => heading.IsInSide),
            };
            return used.Aggregate(resume, (current, heading) => RewordableText.TitleOf(heading.Section).Reword(current, heading.Title));
        });
    }

    /// <summary>
    /// What a resume that follows the example would show. The saved information stays the same. Headings that have nothing saved
    /// for them are left out, and so are saved sections that no heading uses.
    /// </summary>
    /// <param name="copyOf">The ID of the resume whose choices to start with, or null to start with everything.</param>
    public ResumeContent ContentFrom(SavedData data, string? copyOf = null)
    {
        const string id = "preview";
        var made = AddResume(data, id, "", default, copyOf);
        return ResumeContent.From(made, made.FindResume(id)!);
    }

    // A section that shares a heading gets it when nothing else would show it.
    private string TitleOf(MatchedSection heading, SavedData data)
    {
        if (!heading.SharesHeading || heading.Title != "" || !HasContentIn(heading))
            return heading.Title;

        var index = Sections.IndexOf(heading);
        var first = Sections.FindLastIndex(index, above => !above.SharesHeading);
        return first < 0 || Sections.GetRange(first, index - first).Exists(above => above.IsUsed && HasContentIn(above))
            ? ""
            : Sections[first].Title;

        bool HasContentIn(MatchedSection match) => data.Sections.Find(section => section.Id == match.SectionId) is { } saved && HasContent(saved);
    }

    private static bool HasContent(Section section) => !string.IsNullOrWhiteSpace(section.Text) || !section.Entries.IsEmpty;

    private static bool HaveSameTitle(ExampleSection example, Section section) =>
        example.Title != "" && string.Equals(example.Title, section.Title.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool HaveSameTopic(ExampleSection example, Section section) =>
        example.Topic != ExampleTopic.Other && example.Topic == HeadingWords.TopicOf(section.Title);

    // For a section that the user gave a title with words the app does not know, such as My Journey for their jobs.
    private static bool HasKindOfTopic(ExampleSection example, Section section) =>
        HeadingWords.TopicOf(section.Title) is null && section.Kind == example.Topic switch
        {
            ExampleTopic.Summary => SectionKind.Text,
            ExampleTopic.Experience => SectionKind.Experience,
            ExampleTopic.Education => SectionKind.Education,
            ExampleTopic.Projects => SectionKind.Projects,
            ExampleTopic.Skills => SectionKind.Skills,
            ExampleTopic.Certificates => SectionKind.Certificates,
            _ => null as SectionKind?,
        };

    // The look decides whether titles show in capitals, so a title typed in them would not follow a change of the look.
    private static string ToTitleCase(string title) =>
        title.Any(char.IsLower)
            ? title
            : Word().Replace(title.ToLowerInvariant(), word => word switch
            {
                { Index: > 0 } when SmallWords.Contains(word.Value) => word.Value,
                { Length: < 3 } or { Value: "ojt" } when !SmallWords.Contains(word.Value) => word.Value.ToUpperInvariant(),
                _ => char.ToUpperInvariant(word.Value[0]) + word.Value[1..],
            });

    [GeneratedRegex(@"\p{L}[\p{L}'’]*")]
    private static partial Regex Word();
}

/// <summary>One heading of an example, and what a resume that follows it would do with it.</summary>
/// <param name="Title">The heading to show. It can be blank.</param>
/// <param name="SectionId">The saved section that fills it, or null for a new section.</param>
public record MatchedSection(string Title, string? SectionId)
{
    /// <summary>False when the user leaves the heading out.</summary>
    public bool IsUsed { get; init; } = true;

    /// <summary>Whether it goes in the side column, when the look has one.</summary>
    public bool IsInSide { get; init; }

    /// <summary>Whether it goes under the heading above, as certificates do in Education and Certifications.</summary>
    public bool SharesHeading { get; init; }
}
