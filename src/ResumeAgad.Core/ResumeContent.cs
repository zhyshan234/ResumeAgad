namespace ResumeAgad.Core;

/// <summary>What one resume shows, after its choices are applied to the saved information.</summary>
public record ResumeContent(Profile Profile, ImmutableList<Section> Sections)
{
    public static ResumeContent From(SavedData data, Resume resume)
    {
        var content = Arrange(data, resume);
        return content with { Sections = content.Sections.RemoveAll(section => section.Text == "" && section.Entries.IsEmpty) };
    }

    /// <summary>
    /// Everything the resume could show, in its own order and wording. This includes what it hides and sections with nothing in them.
    /// </summary>
    public static ResumeContent WithHidden(SavedData data, Resume resume) => Arrange(data, resume with { HiddenIds = [] });

    private static ResumeContent Arrange(SavedData data, Resume resume)
    {
        string Shown(string id, string text) => resume.HiddenIds.Contains(id) ? "" : text;

        var profile = data.Profile with
        {
            Headline = Shown(ProfileDetail.Headline, resume.Headline ?? data.Profile.Headline),
            Location = Shown(ProfileDetail.Location, data.Profile.Location),
            Phone = Shown(ProfileDetail.Phone, data.Profile.Phone),
            Email = Shown(ProfileDetail.Email, data.Profile.Email),
            Links = data.Profile.Links.RemoveAll(link => resume.HiddenIds.Contains(link.Id)),
        };

        var available = data.Sections.RemoveAll(section => !section.IsOn);
        var sections = Arrange(available, section => section.Id, resume.SectionOrder, resume.HiddenIds)
            .Select(section => Apply(section, resume));

        return new ResumeContent(profile, [.. sections]);
    }

    private static Section Apply(Section section, Resume resume) => section with
    {
        Title = resume.SectionTitles.GetValueOrDefault(section.Id, section.Title),
        Text = resume.Wording.GetValueOrDefault(section.Id, section.Text),
        Entries = [.. Arrange(section.Entries, entry => entry.Id, OrderIn(resume, section.Id), resume.HiddenIds)
            .Select(entry => Apply(entry, resume))],
    };

    private static Entry Apply(Entry entry, Resume resume) => entry with
    {
        Text = resume.Wording.GetValueOrDefault(entry.Id, entry.Text),
        Points = [.. Arrange(entry.Points, point => point.Id, OrderIn(resume, entry.Id), resume.HiddenIds)
            .Select(point => point with { Text = resume.Wording.GetValueOrDefault(point.Id, point.Text) })],
    };

    private static ImmutableList<string> OrderIn(Resume resume, string parentId) =>
        resume.ItemOrder.GetValueOrDefault(parentId, []);

    // Items missing from the order, such as ones added later, come last in their saved order.
    private static IEnumerable<T> Arrange<T>(
        ImmutableList<T> items, Func<T, string> idOf, ImmutableList<string> order, ImmutableHashSet<string> hiddenIds) =>
        items
            .Where(item => !hiddenIds.Contains(idOf(item)))
            .OrderBy(item => order.IndexOf(idOf(item)) is var index and >= 0 ? index : int.MaxValue);
}
