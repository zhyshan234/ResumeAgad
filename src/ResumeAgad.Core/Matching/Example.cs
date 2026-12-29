namespace ResumeAgad.Core.Matching;

/// <summary>
/// The text of a resume that the user chose as an example, with its position and style. It is only kept in memory.
/// All positions are in points (1/72 inch) from the page's top left corner.
/// </summary>
/// <param name="HasMorePages">Whether the file has more pages than were read.</param>
public record Example(ImmutableList<ExamplePage> Pages, bool HasMorePages);

/// <summary>One page, with its rows from top to bottom.</summary>
public record ExamplePage(double Width, double Height, ImmutableList<ExampleRow> Rows);

/// <summary>
/// Texts that sit on the same line, from left to right. A wide gap separates them, as between a job title and its dates.
/// </summary>
public record ExampleRow(ImmutableList<ExampleText> Texts);

/// <param name="Y">The baseline, the line the letters sit on.</param>
/// <param name="Font">The font's name as the file gives it, such as Calibri-Bold. It can be empty.</param>
/// <param name="IsBold">Whether all of the text is bold.</param>
/// <param name="Color">A hex color, such as #111827.</param>
public record ExampleText(
    string Text, double X, double Y, double Width, double Size, string Font, bool IsBold, string Color)
{
    public const string White = "#FFFFFF";

    /// <summary>The color behind the text. It is white unless the file fills an area there.</summary>
    public string Background { get; init; } = White;

    /// <summary>Whether a horizontal line runs under the text or continues to the right of it.</summary>
    public bool HasLine { get; init; }

    /// <summary>Where a line that runs close above the text starts, or null if there is none. The top of a box is such a line.</summary>
    public double? LineAboveStart { get; init; }

    /// <summary>Whether a bullet comes before the text. The bullet is not part of the text.</summary>
    public bool HasBullet { get; init; }

    public double Right => X + Width;
}
