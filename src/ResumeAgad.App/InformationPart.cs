using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>One choice in the list of parts, such as Personal or Experience, and what is saved in it.</summary>
public record InformationPart(string Title, int? Count, IReadOnlyList<InformationItem> Items)
{
    public static IReadOnlyList<InformationPart> AllIn(SavedData data) =>
        [new("Personal", null, ItemsIn(data.Profile)), .. data.Sections.Select(From)];

    private static InformationPart From(Section section) => section.Kind == SectionKind.Text
        ? new(section.Title, null, OnlyFilled([new("Text", section.Text)]))
        : new(section.Title, section.Entries.Count, [.. section.Entries.Select(From)]);

    private static InformationItem From(Entry entry)
    {
        string[] details = [entry.Organization, entry.Tools, entry.Dates, entry.Location, entry.Link, entry.Text];
        string[] lines = [string.Join(", ", details.Where(detail => detail != "")), .. entry.Points.Select(point => "• " + point.Text)];
        return new(entry.Title, string.Join("\n", lines.Where(line => line != "")));
    }

    private static IReadOnlyList<InformationItem> ItemsIn(Profile profile) => OnlyFilled(
    [
        new("Full name", profile.Name),
        new("Usual headline", profile.Headline),
        new("Email", profile.Email),
        new("Phone", profile.Phone),
        new("City and country", profile.Location),
        .. profile.Links.Select(link => new InformationItem(link.Label, link.Url)),
    ]);

    private static IReadOnlyList<InformationItem> OnlyFilled(IEnumerable<InformationItem> items) =>
        [.. items.Where(item => item.Text != "")];
}

public record InformationItem(string Label, string Text);
