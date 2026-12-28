using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics.Colors;

namespace ResumeAgad.Core.Matching;

/// <summary>One letter in a PDF. Y is the baseline, measured down from the top of the page.</summary>
internal partial record PdfLetter(
    string Text, double X, double Right, double Y, double Size, string Font, bool IsBold, string Color)
{
    public bool IsSpace => string.IsNullOrWhiteSpace(Text);

    public static PdfLetter From(Letter letter, double pageHeight)
    {
        var font = FontTag().Replace(letter.FontName ?? "", "");
        return new PdfLetter(
            Readable(letter.Value ?? ""),
            letter.StartBaseLine.X,
            letter.EndBaseLine.X,
            pageHeight - letter.StartBaseLine.Y,
            letter.PointSize,
            font,
            // Programs outline the letters to make them bold when a font has no bold version.
            letter.FontDetails.IsBold || BoldName().IsMatch(font) || letter.RenderingMode == TextRenderingMode.FillThenStroke,
            HexOf(letter.Color));
    }

    public static string HexOf(IColor? color)
    {
        // Patterns, such as gradients, have no single color.
        if (color is null or PatternColor)
            return "#000000";

        var (red, green, blue) = color.ToRGBValues();
        return $"#{ToByte(red):X2}{ToByte(green):X2}{ToByte(blue):X2}";
    }

    private static int ToByte(double part) => (int)Math.Round(Math.Clamp(part, 0, 1) * 255);

    // Splits joined letters such as "ﬁ", so that words can be recognized, and drops codes that stand for no character.
    private static string Readable(string text) => string.Concat(text.Select(character => character switch
    {
        >= '\uFB00' and <= '\uFB06' => character.ToString().Normalize(NormalizationForm.FormKC),
        '\uFFFD' => "",
        _ when char.IsControl(character) => "",
        _ => character.ToString(),
    }));

    // A font that is only partly included in the file has a tag before its name, as in ABCDEF+Calibri.
    [GeneratedRegex("^[A-Z]{6}\\+")]
    private static partial Regex FontTag();

    [GeneratedRegex("bold|black|heavy|semib|demi", RegexOptions.IgnoreCase)]
    private static partial Regex BoldName();
}
