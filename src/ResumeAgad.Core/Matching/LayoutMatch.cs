using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Matching;

/// <summary>
/// How a resume would follow an example: which saved section fills each of its headings, and the look. The app suggests one,
/// and the user can correct it. It is only kept in memory.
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

        return new LayoutMatch([.. layout.Sections.Select((section, index) => new MatchedSection(ToTitleCase(section.Title), ids[index]))], layout.Look);
    }

    /// <summary>Whether another heading above this one already uses the same saved section. A resume can show a section only once.</summary>
    public bool IsRepeated(int index) =>
        Sections[index] is { IsUsed: true, SectionId: { } id }
        && Sections.Take(index).Any(section => section.IsUsed && section.SectionId == id);

    /// <summary>
    /// What a resume that follows the example would show. The saved information stays the same. Headings that have nothing saved
    /// for them are left out, and so are saved sections that no heading uses.
    /// </summary>
    public ResumeContent ContentFrom(SavedData data)
    {
        var used = Sections.Where(section => section.IsUsed && section.SectionId is not null)
            .DistinctBy(section => section.SectionId)
            .ToImmutableDictionary(section => section.SectionId!, section => section.Title);
        var order = Sections.Where(section => section.IsUsed).Select(section => section.SectionId).OfType<string>().Distinct();

        var resume = new Resume { Id = "", SectionOrder = [.. order], SectionTitles = used, Look = Look };

        // A heading can use a section that is off in My information.
        var sections = data.Sections.FindAll(section => used.ContainsKey(section.Id)).ConvertAll(section => section with { IsOn = true });
        return ResumeContent.From(data with { Sections = sections }, resume);
    }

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
}
