namespace ResumeAgad.Core;

public enum SectionKind { Text, Experience, Education, Projects, Skills, Certificates, Custom }

public record Section
{
    public required string Id { get; init; }
    public required SectionKind Kind { get; init; }
    public string Title { get; init; } = "";

    /// <summary>The paragraph in a text section, such as a summary.</summary>
    public string Text { get; init; } = "";

    public ImmutableList<Entry> Entries { get; init; } = [];
}

/// <summary>A job, degree, project, certificate or skill group.</summary>
public record Entry
{
    public required string Id { get; init; }
    public string Title { get; init; } = "";
    public string Organization { get; init; } = "";
    public string Dates { get; init; } = "";
    public string Location { get; init; } = "";
    public string Tools { get; init; } = "";
    public string Link { get; init; } = "";

    /// <summary>The list of skills in a skill group.</summary>
    public string Text { get; init; } = "";

    public ImmutableList<Point> Points { get; init; } = [];
}

public record Point
{
    public required string Id { get; init; }
    public string Text { get; init; } = "";
}
