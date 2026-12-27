using SkiaSharp;

namespace ResumeAgad.Core.Layout;

/// <summary>
/// The fonts built into the app. Measuring and drawing must both use these, or the text will not fit its positions.
/// </summary>
public static class ResumeFonts
{
    // Widths grow evenly with size, so each font is measured once at this size and scaled.
    private const float MeasuringSize = 100;

    private static readonly ImmutableDictionary<FontFace, SKTypeface> Typefaces =
        Enum.GetValues<FontFace>().ToImmutableDictionary(face => face, Load);

    private static readonly ImmutableDictionary<FontFace, SKFont> MeasuringFonts =
        Typefaces.Keys.ToImmutableDictionary(face => face, face => Create(face, MeasuringSize));

    public static SKFont Create(FontFace face, double size) => new(Typefaces[face], (float)size)
    {
        // Keeps letter widths exact instead of rounding them to whole pixels.
        Subpixel = true,
        LinearMetrics = true,
        Hinting = SKFontHinting.None,
    };

    public static double Measure(string text, TextStyle style) =>
        MeasuringFonts[style.Face].MeasureText(text) * style.Size / MeasuringSize;

    private static SKTypeface Load(FontFace face)
    {
        var name = $"LiberationSerif-{face}.ttf";
        using var stream = typeof(ResumeFonts).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The font {name} is missing from the app.");
        return SKTypeface.FromStream(stream);
    }
}
