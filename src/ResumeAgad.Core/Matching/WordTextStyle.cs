using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>How letters look in a Word file.</summary>
/// <param name="Color">Null when Word picks black or white, whichever can be read.</param>
/// <param name="Spacing">Extra space after each letter.</param>
internal record WordTextStyle(
    double Size, string Font, bool IsBold = false, bool IsCapitals = false, bool IsHidden = false, bool IsUnderlined = false,
    string? Color = null, string? Background = null, double Spacing = 0)
{
    private const double UsualLineHeight = 1.15;

    // The part of the text size that a line has below the letters.
    private const double SpaceBelow = 0.22;

    public double LineHeight => Size * (Font == "Calibri" ? 1.22 : UsualLineHeight);

    public double Below => Size * SpaceBelow;

    /// <summary>The same style with the settings that these change.</summary>
    public WordTextStyle With(OpenXmlElement? settings, WordTheme theme)
    {
        if (settings is null)
            return this;

        var color = settings.GetFirstChild<Color>();
        var fonts = settings.GetFirstChild<RunFonts>();
        var underline = settings.GetFirstChild<Underline>()?.Val?.InnerText;
        var shading = settings.GetFirstChild<Shading>();
        return this with
        {
            Size = settings.GetFirstChild<FontSize>()?.Val.ToPoints(WordValues.HalfPoints) is > 0 and var size ? size : Size,
            Font = theme.FontOf(fonts?.AsciiTheme?.InnerText) ?? fonts?.Ascii?.Value ?? Font,
            IsBold = settings.GetFirstChild<Bold>().IsOn() ?? IsBold,
            IsCapitals = settings.GetFirstChild<Caps>().IsOn() ?? settings.GetFirstChild<SmallCaps>().IsOn() ?? IsCapitals,
            IsHidden = settings.GetFirstChild<Vanish>().IsOn() ?? IsHidden,
            IsUnderlined = underline is null ? IsUnderlined : underline != "none",
            Color = color is null ? Color : color.Val.ToHex(),
            Background = shading is null ? Background : shading.Fill.ToHex(),
            Spacing = settings.GetFirstChild<Spacing>()?.Val.ToPoints() ?? Spacing,
        };
    }

    /// <summary>
    /// About how wide a text is. The fonts in the file may not be on this PC, and the layout does not need exact widths.
    /// </summary>
    public double WidthOf(string text)
    {
        var part = text[0] switch
        {
            'i' or 'j' or 'l' or '.' or ',' or '\'' or '|' or ':' or ';' or '!' => 0.25,
            ' ' or '\u00A0' or 'f' or 't' or 'r' or 'I' or '(' or ')' or '-' or '/' or '•' => 0.3,
            'm' or 'w' or 'M' or 'W' or '@' or '%' or '—' => 0.86,
            >= 'A' and <= 'Z' => 0.69,
            _ => 0.54,
        };
        var narrow = Font is "Calibri" or "Times New Roman" or "Garamond" or "Cambria" ? 0.91 : 1;
        return part * narrow * (IsBold ? 1.05 : 1) * Size + Spacing;
    }
}
