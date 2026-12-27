using System.Globalization;
using System.Text;
using SkiaSharp;

namespace ResumeAgad.Core.Layout;

/// <summary>
/// The fonts built into the app. Measuring and drawing must both use these, or the text will not fit its positions.
/// </summary>
public static class ResumeFonts
{
    // Widths grow evenly with size, so each font is measured once at this size and scaled.
    private const float MeasuringSize = 100;

    private static readonly ImmutableDictionary<(ResumeFont, FontFace), SKTypeface> Typefaces =
        Enum.GetValues<ResumeFont>()
            .SelectMany(font => Enum.GetValues<FontFace>().Select(face => (font, face)))
            .ToImmutableDictionary(key => key, key => Load(key.font, key.face));

    private static readonly ImmutableDictionary<(ResumeFont, FontFace), SKFont> MeasuringFonts =
        Typefaces.ToImmutableDictionary(typeface => typeface.Key, typeface => Create(typeface.Value, MeasuringSize));

    public static SKFont Create(TextStyle style) => Create(Typefaces[(style.Font, style.Face)], style.Size);

    private static SKFont Create(SKTypeface typeface, double size) => new(typeface, (float)size)
    {
        // Keeps letter widths exact instead of rounding them to whole pixels.
        Subpixel = true,
        LinearMetrics = true,
        Hinting = SKFontHinting.None,
    };

    public static double Measure(string text, TextStyle style) =>
        MeasuringFonts[(style.Font, style.Face)].MeasureText(text) * style.Size / MeasuringSize;

    /// <summary>
    /// The characters in a text that a font cannot show, each listed once. All fonts are checked, so changing the font never loses any.
    /// </summary>
    public static ImmutableList<string> FindMissingCharacters(string text) =>
        [.. CharactersIn(RemoveInvisible(text)).Where(IsMissing).Distinct()];

    /// <summary>
    /// Takes out invisible characters, which text copied from other apps can bring along. The fonts would draw marks for them.
    /// </summary>
    public static string RemoveInvisible(string text) =>
        string.Concat(text.EnumerateRunes().Where(rune => Rune.IsWhiteSpace(rune)
            || Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Format or UnicodeCategory.Control)));

    // A character can be made of several codes, such as an emoji with a skin color.
    private static IEnumerable<string> CharactersIn(string text)
    {
        var characters = StringInfo.GetTextElementEnumerator(text);
        while (characters.MoveNext())
            yield return characters.GetTextElement();
    }

    // Spaces of every kind are left out, because the layout replaces them with an ordinary space.
    private static bool IsMissing(string character) => character.EnumerateRunes().Any(rune =>
        !Rune.IsWhiteSpace(rune) && MeasuringFonts.Values.Any(font => font.GetGlyph(rune.Value) == 0));

    private static SKTypeface Load(ResumeFont font, FontFace face)
    {
        var name = $"Liberation{font}-{face}.ttf";
        using var stream = typeof(ResumeFonts).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The font {name} is missing from the app.");
        return SKTypeface.FromStream(stream);
    }
}
