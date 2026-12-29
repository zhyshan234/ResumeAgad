namespace ResumeAgad.Core.Layout;

/// <summary>
/// A resume as positioned text, ready to draw. All positions are in points (1/72 inch) from the page's top left corner.
/// </summary>
public record PageLayout(ImmutableList<Page> Pages)
{
    /// <summary>Whether there is nothing on the pages, because nothing has been entered yet.</summary>
    public bool IsBlank => Pages.All(page => page.Texts.IsEmpty);
}

/// <summary>One page. The texts are in reading order.</summary>
public record Page(double Width, double Height, ImmutableList<PlacedText> Texts, ImmutableList<PlacedRule> Rules);

/// <summary>Text on one line, in one style. Y is the baseline, the line the letters sit on.</summary>
public record PlacedText(string Text, double X, double Y, double Width, TextStyle Style);

/// <summary>
/// A filled rectangle: a line, such as the one under a section title, or a thicker bar behind text. Later ones cover earlier ones.
/// </summary>
/// <param name="Y">The top.</param>
/// <param name="Thickness">The height.</param>
public record PlacedRule(double X, double Y, double Width, double Thickness, string Color);

/// <param name="Color">A hex color, such as #111827.</param>
/// <param name="Link">The address to open when the text is clicked, or null.</param>
public record TextStyle(ResumeFont Font, FontFace Face, double Size, string Color, string? Link = null);

public enum FontFace { Regular, Bold, Italic }
