namespace ResumeAgad.Core.Matching;

/// <summary>A text that is, or could be, the heading of a section.</summary>
/// <param name="Topic">Null when the words are not known.</param>
/// <param name="First">Where the heading starts.</param>
/// <param name="Last">The last line of the heading. It is the same as the first one, unless the heading has two lines.</param>
internal record Heading(string Title, ExampleTopic? Topic, HeadingStyle Style, PageText First, PageText Last)
{
    // The lines of one heading are closer than a heading and the text of its section.
    private const double LongestLineStep = 1.5;

    public static Heading From(PageText text)
    {
        var title = HeadingWords.Clean(text.Text.Text);
        return new Heading(title, HeadingWords.TopicOf(title), HeadingStyle.Of(text.Text), text, text);
    }

    /// <summary>One heading from this line and the next, or null when they are not one heading.</summary>
    public Heading? JoinWith(Heading next)
    {
        var (above, below) = (Last.Text, next.First.Text);
        var isBelow = Last.Page == next.First.Page && below.Y > above.Y && below.Y - above.Y <= above.Size * LongestLineStep;
        var isAligned = Math.Abs(above.X - below.X) < 1 || Math.Abs(above.X + above.Right - below.X - below.Right) < 2;

        // A drawn line comes after the last line of a heading.
        if (!isBelow || !isAligned || Style.HasLine || Style != next.Style with { HasLine = false })
            return null;

        // Two known headings are two sections, unless they name the same one, as in "Work" above "Experience".
        var title = Last.Text.Text.TrimEnd().EndsWith('&') ? $"{Title} & {next.Title}" : $"{Title} {next.Title}";
        var topic = HeadingWords.TopicOf(title);
        var isOne = Topic is null || (topic is not null && (next.Topic is null || next.Topic == Topic));
        return isOne ? new Heading(title, topic, next.Style, First, next.Last) : null;
    }
}

/// <summary>What the headings of an example have in common.</summary>
/// <param name="Color">The color that stands out: the one of the text, or of the bar behind it when the text is white.</param>
internal record HeadingStyle(double Size, string Font, bool IsBold, bool IsCapitals, string Color, bool HasLine)
{
    public static HeadingStyle Of(ExampleText text) => new(
        // Files can have sizes that are slightly off, such as 11.96.
        Math.Round(text.Size * 2) / 2,
        text.Font,
        text.IsBold,
        text.Text.Any(char.IsUpper) && !text.Text.Any(char.IsLower),
        ColorOf(text),
        text.HasLine);

    /// <summary>Whether the style has more than bold letters to tell it apart from ordinary text.</summary>
    public bool IsClear(double textSize) => IsLarger(textSize) || IsCapitals || HasLine;

    public bool IsLarger(double textSize) => Size > textSize * 1.08;

    private static string ColorOf(ExampleText text)
    {
        var (red, green, blue) = WordValues.PartsOf(text.Color);
        return Math.Min(red, Math.Min(green, blue)) > 200 ? text.Background : text.Color;
    }
}
