using System.Text.RegularExpressions;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.Core.Matching;

/// <summary>Finds the look that comes closest to an example, from the choices that the app has.</summary>
internal static partial class LookFinder
{
    // Grays and near blacks have parts that are closer than this.
    private const int LeastColor = 35;

    /// <param name="headings">The headings of the main column. The ones beside it can have another color.</param>
    public static ResumeLook Find(ImmutableList<PageText> texts, ImmutableList<Heading> headings, double textSize)
    {
        var look = new ResumeLook();
        var margin = MarginOf(texts);
        return look with
        {
            Font = PageText.MostCommon(texts, text => FontOf(text.Font)),
            TextSize = ResumeLook.TextSizes.MinBy(size => Math.Abs(size - textSize)),
            LineSpacing = LineSpacingOf(texts, textSize) is { } spacing
                ? Closest<LineSpacing>(option => ResumeLayout.LineSpacingOf(look with { LineSpacing = option }) - spacing)
                : look.LineSpacing,
            Margins = Closest<Margins>(option => ResumeLayout.MarginOf(look with { Margins = option }) - margin),
            HeadingColor = headings.CountBy(heading => HeadingColorOf(heading.Style.Color)).MaxBy(count => count.Value).Key,
        };
    }

    private static T Closest<T>(Func<T, double> distanceOf) where T : struct, Enum =>
        Enum.GetValues<T>().MinBy(option => Math.Abs(distanceOf(option)));

    private static ResumeFont FontOf(string name) =>
        SerifName().IsMatch(name) && !SansName().IsMatch(name) ? ResumeFont.Serif : ResumeFont.Sans;

    // A few texts can be further left, such as an icon or a page number.
    private static double MarginOf(ImmutableList<PageText> texts)
    {
        var starts = texts.Select(text => text.Text.X).Order().ToList();
        return starts[starts.Count * 3 / 100];
    }

    /// <summary>The distance between lines, times the text size, or null when no two lines are close.</summary>
    private static double? LineSpacingOf(ImmutableList<PageText> texts, double textSize)
    {
        var ordinary = texts.RemoveAll(text => Math.Abs(text.Text.Size - textSize) > 0.3);
        var steps = ordinary
            .Select(line => (Line: line, Next: ordinary.Find(text => text.Place.CompareTo(line.Place) > 0
                && text.Page == line.Page && text.Text.Y > line.Text.Y && Math.Abs(text.Text.X - line.Text.X) < 2)))
            .Where(pair => pair.Next is not null)
            .Select(pair => (Step: (pair.Next!.Text.Y - pair.Line.Text.Y) / textSize, GoesOn: char.IsLower(pair.Next.Text.Text[0])))
            .Where(pair => pair.Step is > 0.9 and < 2.2)
            .ToList();

        // A line that starts with a small letter goes on with the one above it. Other lines can have more space between them.
        var paragraphs = steps.FindAll(pair => pair.GoesOn);
        var used = (paragraphs.Count > 0 ? paragraphs : steps).Select(pair => pair.Step).Order().ToList();
        return used.Count == 0 ? null : used[used.Count / 10];
    }

    // Compares hues, because the app's colors are darker than those in most examples.
    private static HeadingColor HeadingColorOf(string color)
    {
        return HueOf(color) is { } hue
            ? Enum.GetValues<HeadingColor>().Where(option => option != HeadingColor.Black).MinBy(DistanceFrom)
            : HeadingColor.Black;

        double DistanceFrom(HeadingColor option)
        {
            var distance = Math.Abs(hue - HueOf(ResumeLayout.HeadingColorOf(new ResumeLook { HeadingColor = option }))!.Value);
            return Math.Min(distance, 360 - distance);
        }
    }

    /// <returns>From 0 to 360, where 0 is red, 120 is green and 240 is blue. It is null for black, gray and white.</returns>
    private static double? HueOf(string color)
    {
        var (red, green, blue) = WordValues.PartsOf(color);
        var most = Math.Max(red, Math.Max(green, blue));
        double range = most - Math.Min(red, Math.Min(green, blue));
        if (range <= LeastColor)
            return null;

        return most == red ? ((green - blue) / range * 60 + 360) % 360
            : most == green ? (blue - red) / range * 60 + 120
            : (red - green) / range * 60 + 240;
    }

    [GeneratedRegex(
        "times|serif|roman|georgia|garamond|cambria|palatino|baskerville|bookman|book ?antiqua|century|didot|bodoni|caslon|minion|merriweather|playfair|constantia|charter|spectral|crimson|slab|^(pt|noto) ?serif|^lora|^tinos|^cm(r|bx|ti|csc)|^(lm|sf)(roman|rm)",
        RegexOptions.IgnoreCase)]
    private static partial Regex SerifName();

    [GeneratedRegex("sans|gothic", RegexOptions.IgnoreCase)]
    private static partial Regex SansName();
}
