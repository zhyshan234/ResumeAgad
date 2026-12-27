namespace ResumeAgad.Core;

/// <summary>How a resume looks. A new one has the original look.</summary>
public record ResumeLook
{
    /// <summary>The text sizes to choose from, in points, smallest first.</summary>
    public static ImmutableList<double> TextSizes { get; } = [9.5, 10, 10.5, 11, 11.5, 12];

    public ResumeFont Font { get; init; } = ResumeFont.Serif;

    /// <summary>The size of ordinary text, in points. The name and headings grow and shrink with it.</summary>
    // A file changed by hand could hold a size that nobody can read, or that never fits a page.
    public double TextSize { get; init => field = Math.Clamp(value, TextSizes[0], TextSizes[^1]); } = 10.5;

    public LineSpacing LineSpacing { get; init; } = LineSpacing.Normal;
    public Margins Margins { get; init; } = Margins.Normal;
    public HeadingColor HeadingColor { get; init; } = HeadingColor.Black;
}

public enum ResumeFont { Serif, Sans }

public enum LineSpacing { Tight, Normal, Roomy }

public enum Margins { Narrow, Normal, Wide }

/// <summary>The color of section titles and the lines under them. Links share it, except that they are blue with black titles.</summary>
public enum HeadingColor { Black, Navy, Maroon, Teal }
