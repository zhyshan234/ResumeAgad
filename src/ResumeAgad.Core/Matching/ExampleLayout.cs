namespace ResumeAgad.Core.Matching;

/// <summary>What a resume can follow from an example: its sections and its look. None of its other text is here.</summary>
/// <param name="Sections">The sections in reading order. With two columns, the main one comes first.</param>
/// <param name="Look">The app's own choices that come closest to the example.</param>
/// <param name="TextSize">The size of the example's ordinary text, in points. The look can only have sizes that are easy to read.</param>
/// <param name="HasTwoColumns">Whether a good part of the page has two columns, and not only two short sections side by side.</param>
public record ExampleLayout(
    ImmutableList<ExampleSection> Sections, ResumeLook Look, double TextSize, bool HasTwoColumns);

/// <param name="Title">The heading as the example has it, or blank for a summary without a heading.</param>
public record ExampleSection(string Title, ExampleTopic Topic)
{
    /// <summary>What else the section is about, when its heading joins topics, as in Education and Certifications.</summary>
    public ImmutableList<ExampleTopic> OtherTopics { get; init; } = [];

    /// <summary>Whether it is in the side column. This is always false when the look has no side column.</summary>
    public bool IsInSide { get; init; }
}

/// <summary>What a section of an example is about.</summary>
public enum ExampleTopic
{
    /// <summary>A heading with words that the app does not know.</summary>
    Other,
    Summary,
    Experience,
    Education,
    Projects,
    Skills,
    Certificates,
    Volunteering,
    Organizations,
    References,
    Languages,
    Interests,
    Courses,
    Publications,

    /// <summary>Contact details. They go at the top of a resume, so they are never one of the sections.</summary>
    Contact,
}
