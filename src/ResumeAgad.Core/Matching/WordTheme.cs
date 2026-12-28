using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using D = DocumentFormat.OpenXml.Drawing;

namespace ResumeAgad.Core.Matching;

/// <summary>The fonts and colors that a Word file's styles and shapes take from its theme.</summary>
internal class WordTheme(ThemePart? part)
{
    private readonly D.ThemeElements? _theme = part?.Theme?.ThemeElements;

    /// <param name="name">Such as majorHAnsi for headings, or minorHAnsi for other text.</param>
    public string? FontOf(string? name)
    {
        var fonts = _theme?.FontScheme;
        var font = name switch
        {
            null => null,
            _ when name.StartsWith("major", StringComparison.Ordinal) => fonts?.MajorFont?.LatinFont?.Typeface?.Value,
            _ => fonts?.MinorFont?.LatinFont?.Typeface?.Value,
        };
        return string.IsNullOrEmpty(font) ? null : font;
    }

    /// <param name="fill">An element that holds a color, such as a solid fill.</param>
    public string? ColorIn(OpenXmlElement? fill)
    {
        if (fill?.GetFirstChild<D.RgbColorModelHex>() is { } own)
            return own.Val.ToHex();
        if (fill?.GetFirstChild<D.SchemeColor>() is not { } named)
            return null;

        var name = named.Val?.InnerText switch
        {
            "tx1" => "dk1",
            "tx2" => "dk2",
            "bg1" => "lt1",
            "bg2" => "lt2",
            var other => other,
        };
        var color = _theme?.ColorScheme?.ChildElements.FirstOrDefault(part => part.LocalName == name);
        var hex = color?.GetFirstChild<D.RgbColorModelHex>()?.Val.ToHex()
            ?? color?.GetFirstChild<D.SystemColor>()?.LastColor.ToHex();
        return hex is null ? null : Mix(hex, PartOf<D.LuminanceModulation>(named) ?? 1, PartOf<D.LuminanceOffset>(named) ?? 0);
    }

    // The theme's lighter and darker versions of a color.
    private static string Mix(string color, double kept, double added)
    {
        var (red, green, blue) = WordValues.PartsOf(color);
        return $"#{Change(red):X2}{Change(green):X2}{Change(blue):X2}";

        int Change(int part) => (int)Math.Round(Math.Clamp(part * kept + 255 * added, 0, 255));
    }

    private static double? PartOf<T>(OpenXmlElement color) where T : D.PercentageType =>
        color.GetFirstChild<T>()?.Val.ToPoints(100_000);
}
