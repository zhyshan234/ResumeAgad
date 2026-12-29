using System.Text.Json.Serialization;

namespace ResumeAgad.Core;

/// <summary>
/// One resume's choices. It refers to the saved information by ID and never copies or changes it.
/// </summary>
public record Resume
{
    public required string Id { get; init; }

    /// <summary>What the user calls this resume. It can be blank, so screens show <see cref="Label"/> instead.</summary>
    public string Name { get; init; } = "";

    /// <summary>The name to show on screens, even when the user left it blank.</summary>
    [JsonIgnore] public string Label => string.IsNullOrWhiteSpace(Name) ? "Unnamed resume" : Name.Trim();

    /// <summary>The job posting this resume is for, kept for the user to read. It is never part of the resume's content.</summary>
    public string JobPosting { get; init; } = "";

    /// <summary>When the resume was made or its choices last changed, or null if that was before the app kept track.</summary>
    public DateTimeOffset? ChangedAt { get; init; }

    /// <summary>IDs of the profile details, links, sections, entries and points this resume leaves out.</summary>
    public ImmutableHashSet<string> HiddenIds { get; init; } = [];

    public ImmutableList<string> SectionOrder { get; init; } = [];

    /// <summary>The order of entries in a section, or points in an entry, by the ID of that section or entry.</summary>
    public ImmutableDictionary<string, ImmutableList<string>> ItemOrder { get; init; } =
        ImmutableDictionary<string, ImmutableList<string>>.Empty;

    /// <summary>This resume's headline, or null to use the saved one.</summary>
    public string? Headline { get; init; }

    /// <summary>This resume's section titles, by section ID.</summary>
    public ImmutableDictionary<string, string> SectionTitles { get; init; } =
        ImmutableDictionary<string, string>.Empty;

    /// <summary>This resume's wording of points, text sections and skill groups, by ID.</summary>
    public ImmutableDictionary<string, string> Wording { get; init; } =
        ImmutableDictionary<string, string>.Empty;

    public ResumeLook Look { get; init; } = new();

    /// <summary>
    /// Whether each section goes in the side column, by section ID. This only matters when the look has one. A section that is not
    /// here goes where its kind usually does.
    /// </summary>
    public ImmutableDictionary<string, bool> InSideColumn { get; init; } =
        ImmutableDictionary<string, bool>.Empty;

    public bool HasInSideColumn(Section section) =>
        InSideColumn.TryGetValue(section.Id, out var isInSide) ? isInSide : IsUsuallyInSideColumn(section.Kind);

    /// <summary>Whether a kind of section is short enough for the side column until the user decides.</summary>
    public static bool IsUsuallyInSideColumn(SectionKind kind) => kind is SectionKind.Skills or SectionKind.Certificates;

    public Resume PutInSideColumn(string sectionId, bool isInSide) => this with { InSideColumn = InSideColumn.SetItem(sectionId, isInSide) };

    public Resume Hide(string id) => this with { HiddenIds = HiddenIds.Add(id) };

    public Resume Show(string id) => this with { HiddenIds = HiddenIds.Remove(id) };

    public Resume Reword(string id, string text) => this with { Wording = Wording.SetItem(id, text) };

    public Resume UseSavedWording(string id) => this with { Wording = Wording.Remove(id) };

    /// <summary>The same choices, but with none of this resume's own wording.</summary>
    public Resume WithSavedWording() =>
        this with { Headline = null, SectionTitles = SectionTitles.Clear(), Wording = Wording.Clear() };

    public Resume ReorderSections(params string[] ids) => this with { SectionOrder = [.. ids] };

    public Resume ReorderItems(string parentId, params string[] ids) =>
        this with { ItemOrder = ItemOrder.SetItem(parentId, [.. ids]) };

    /// <summary>
    /// Moves a section, entry or point to the place of another one in the same list. The ones between them make room.
    /// Hidden ones keep their places too, so they come back where they were.
    /// </summary>
    public Resume MoveTo(string id, string otherId, SavedData data)
    {
        if (Moved(data.Sections.Select(section => section.Id), SectionOrder) is { } sections)
            return ReorderSections(sections);

        foreach (var section in data.Sections)
        {
            if (Moved(section.Entries.Select(entry => entry.Id), OrderIn(section.Id)) is { } entries)
                return ReorderItems(section.Id, entries);

            foreach (var entry in section.Entries)
            {
                if (Moved(entry.Points.Select(point => point.Id), OrderIn(entry.Id)) is { } points)
                    return ReorderItems(entry.Id, points);
            }
        }

        return this;

        // The new order of a list, or null if the two are not in it.
        string[]? Moved(IEnumerable<string> ids, ImmutableList<string> order)
        {
            var list = ids.InOrder(listed => listed, order).ToImmutableList();
            var (from, to) = (list.IndexOf(id), list.IndexOf(otherId));
            return from < 0 || to < 0 ? null : [.. list.Move(from, to - from)];
        }
    }

    internal ImmutableList<string> OrderIn(string parentId) => ItemOrder.GetValueOrDefault(parentId, []);
}
