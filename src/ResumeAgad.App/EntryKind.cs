using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>What the form for one kind of entry asks for, and what its buttons say.</summary>
/// <param name="Name">What one entry is called, such as "job".</param>
/// <param name="PointsTitle">The title above the points, or null if this kind has none.</param>
public record EntryKind(string Name, string AddText, IReadOnlyList<EntryText> Texts, string? PointsTitle = null)
{
    private static readonly EntryText Dates = new("Dates", entry => entry.Dates, (entry, text) => entry with { Dates = text });
    private static readonly EntryText Location = new("Location", entry => entry.Location, (entry, text) => entry with { Location = text });
    private static readonly EntryText Tools = new("Tools used", entry => entry.Tools, (entry, text) => entry with { Tools = text });
    private static readonly EntryText Link = new("Link", entry => entry.Link, (entry, text) => entry with { Link = text });
    private static readonly EntryText Skills =
        new("Skills, separated by commas", entry => entry.Text, (entry, text) => entry with { Text = text }) { IsLong = true };

    public static EntryKind For(SectionKind kind) => kind switch
    {
        SectionKind.Experience => new(
            "job", "Add a job", [Title("Job title"), Organization("Employer"), Dates, Location], "What you did"),
        SectionKind.Education => new(
            "course or degree", "Add a course or degree", [Title("Degree or course"), Organization("School"), Dates, Location], "Details"),
        SectionKind.Projects => new(
            "project", "Add a project", [Title("Project name"), Tools, Link, Dates], "What you did"),
        SectionKind.Skills => new(
            "skill group", "Add a skill group", [Title("Group name"), Skills]),
        SectionKind.Certificates => new(
            "certificate or award", "Add a certificate or award", [Title("Name"), Organization("Given by"), Dates with { Label = "Date" }]),
        _ => new(
            "entry", "Add an entry", [Title("Title"), Organization("Organization"), Dates, Location], "Details"),
    };

    private static EntryText Title(string label) => new(label, entry => entry.Title, (entry, text) => entry with { Title = text });

    private static EntryText Organization(string label) =>
        new(label, entry => entry.Organization, (entry, text) => entry with { Organization = text });
}

/// <summary>One text in an entry: its label, and how to read and change it.</summary>
public record EntryText(string Label, Func<Entry, string> Read, Func<Entry, string, Entry> Change)
{
    public bool IsLong { get; init; }
}
