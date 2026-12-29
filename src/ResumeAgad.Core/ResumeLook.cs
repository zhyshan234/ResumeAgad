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
    public PaperSize PaperSize { get; init; } = PaperSize.A4;

    /// <summary>Where the name goes, with the headline and contact details under it.</summary>
    public TextPosition NamePosition { get; init; } = TextPosition.Centered;

    /// <summary>Whether the name is in capitals, or as the user typed it.</summary>
    public bool NameInCapitals { get; init; } = true;

    public TextPosition TitlePosition { get; init; } = TextPosition.Left;

    /// <summary>Whether section titles are in capitals, or as the user typed them.</summary>
    public bool TitlesInCapitals { get; init; } = true;

    /// <summary>Whether each section title has a line under it.</summary>
    public bool TitlesHaveLines { get; init; } = true;

    public bool NameInBold { get; init; } = true;

    /// <summary>Whether the name is much larger than the section titles.</summary>
    public bool NameIsLarge { get; init; }

    /// <summary>Whether the name is in white on a colored bar.</summary>
    public bool NameHasBanner { get; init; }

    /// <summary>Whether the contact details are beside the name, one below the other, and not in lines under it.</summary>
    public bool ContactBesideName { get; init; }

    public SectionDesign SectionDesign { get; init; } = SectionDesign.Open;

    /// <summary>Where the narrow second column is, if there is one. Each resume chooses which sections go in it.</summary>
    public SideColumn SideColumn { get; init; } = SideColumn.None;

    /// <summary>Whether dates are in a column of their own to the left of each entry, and not at the right margin.</summary>
    public bool DatesOnLeft { get; init; }

    /// <summary>Whether the employer or school comes above the job title or degree.</summary>
    public bool OrganizationFirst { get; init; }
}

public enum ResumeFont { Serif, Sans }

public enum LineSpacing { Tight, Normal, Roomy }

public enum Margins { Narrow, Normal, Wide }

public enum PaperSize { A4, Letter }

public enum TextPosition { Left, Centered }

public enum SideColumn { None, Left, Right }

public enum SectionDesign
{
    /// <summary>Titles and text on the white page.</summary>
    Open,

    /// <summary>Titles on light bands, in one frame around the page.</summary>
    Bands,

    /// <summary>A box around each section, with a thick line on top.</summary>
    Boxes,
}

/// <summary>The color of section titles and the lines under them. Links share it, except that they are blue with black titles.</summary>
public enum HeadingColor { Black, Navy, Maroon, Teal }
