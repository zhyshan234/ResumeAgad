using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ResumeAgad.Core.Matching;

/// <summary>
/// Reads settings from a Word file. The library throws an exception for a number such as "240.0", which Google Docs writes, so
/// they are read as text.
/// </summary>
internal static partial class WordValues
{
    // Word measures most things in twentieths of a point, and drawings in English Metric Units.
    public const double Twentieths = 20;
    public const double HalfPoints = 2;
    public const double DrawingUnits = 12700;

    public static double? ToPoints(this OpenXmlSimpleType? value, double partsOfPoint = Twentieths) =>
        ToPoints(value?.InnerText, partsOfPoint);

    public static double? ToPoints(string? value, double partsOfPoint = Twentieths)
    {
        // Files saved as Strict Open XML have points, as in "12pt".
        var isPoints = value?.EndsWith("pt", StringComparison.Ordinal) == true;
        return double.TryParse(isPoints ? value![..^2] : value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            && double.IsFinite(number)
            ? number / (isPoints ? 1 : partsOfPoint)
            : null;
    }

    /// <returns>Null when the setting is not there, so that a style's own setting stays.</returns>
    public static bool? IsOn(this OnOffType? setting) =>
        setting is null ? null : setting.Val?.InnerText is not ("0" or "false" or "off");

    /// <returns>A color such as #1F3864, or null when Word picks the color or there is none.</returns>
    public static string? ToHex(this OpenXmlSimpleType? value) => ToHex(value?.InnerText);

    public static string? ToHex(string? value) =>
        value is not null && HexColor().IsMatch(value) ? $"#{value.TrimStart('#').ToUpperInvariant()}" : null;

    /// <summary>Whether text in black is hard to read on this color. Word then uses white.</summary>
    public static bool IsDark(string color)
    {
        var (red, green, blue) = PartsOf(color);
        return red * 0.299 + green * 0.587 + blue * 0.114 < 96;
    }

    public static (int Red, int Green, int Blue) PartsOf(string color) =>
        (Convert.ToInt32(color[1..3], 16), Convert.ToInt32(color[3..5], 16), Convert.ToInt32(color[5..7], 16));

    [GeneratedRegex("^#?[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColor();
}
