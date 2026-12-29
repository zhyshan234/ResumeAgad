using System.Text.RegularExpressions;

namespace ResumeAgad.Core;

/// <summary>Works with colors such as #1F3864.</summary>
public static partial class HexColor
{
    /// <summary>The least contrast that ordinary text needs to be easy to read.</summary>
    public const double ReadableContrast = 4.5;

    public const string White = "#ffffff";
    public const string Ink = "#111827";

    public static bool IsValid(string? color) => color is not null && SixDigits().IsMatch(color);

    public static (int Red, int Green, int Blue) PartsOf(string color) =>
        (Convert.ToInt32(color[1..3], 16), Convert.ToInt32(color[3..5], 16), Convert.ToInt32(color[5..7], 16));

    /// <summary>From 1 for the same color to 21 for black and white.</summary>
    public static double ContrastOf(string one, string other)
    {
        var (first, second) = (BrightnessOf(one), BrightnessOf(other));
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    /// <summary>White or near black, whichever is easier to read on the color. A few grays in the middle need full black.</summary>
    public static string TextOn(string background)
    {
        var text = ContrastOf(White, background) >= ContrastOf(Ink, background) ? White : Ink;
        return ContrastOf(text, background) >= ReadableContrast ? text : "#000000";
    }

    /// <summary>The color itself if text in it is easy to read on the background, or else white or near black.</summary>
    public static string ReadableOn(string background, string color) =>
        ContrastOf(color, background) >= ReadableContrast ? color : TextOn(background);

    /// <summary>The same hue, only as much darker as it needs to be to go together with white.</summary>
    public static string DarkenForWhite(string color)
    {
        for (var part = 1.0; part > 0; part -= 0.02)
        {
            var darker = Mix(color, "#000000", part);
            if (ContrastOf(darker, White) >= ReadableContrast)
                return darker;
        }

        return Ink;
    }

    /// <param name="part">How much of the first color there is, from 0 to 1.</param>
    public static string Mix(string color, string other, double part)
    {
        var (first, second) = (PartsOf(color), PartsOf(other));
        return $"#{Join(first.Red, second.Red):x2}{Join(first.Green, second.Green):x2}{Join(first.Blue, second.Blue):x2}";

        int Join(int one, int two) => (int)Math.Round(one * part + two * (1 - part));
    }

    // The relative luminance that the web's accessibility guidelines use for contrast.
    private static double BrightnessOf(string color)
    {
        var (red, green, blue) = PartsOf(color);
        return 0.2126 * Linear(red) + 0.7152 * Linear(green) + 0.0722 * Linear(blue);

        static double Linear(int value) =>
            value / 255.0 is var part && part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex SixDigits();
}
