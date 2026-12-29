using System.Text.RegularExpressions;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.Core.Matching;

/// <summary>Finds the look that comes closest to an example, from the choices that the app has.</summary>
internal static partial class LookFinder
{
    // Grays and near blacks have parts that are closer than this.
    private const int LeastColor = 35;

    private const int LongestName = 45;

    private const int LongestDate = 32;

    // The space between the side of a box and the text in it.
    private const double LeastBoxSpace = 3;

    // The name and contact details take up the top of a page, up to this part of its width.
    private const double TopArea = 0.55;

    // How far from the middle of the page a centered text can be, as a part of the page's width.
    private const double CenterDrift = 0.03;

    /// <param name="headings">All headings, which are never the person's name.</param>
    /// <param name="mainHeadings">The headings of the main column. The ones beside it can have another style.</param>
    public static ResumeLook Find(
        ImmutableList<PageText> texts, ImmutableList<Heading> headings, ImmutableList<Heading> mainHeadings, ExampleColumns columns,
        bool hasTwoColumns, double textSize)
    {
        var look = new ResumeLook();
        var side = hasTwoColumns ? SideColorOf(texts, columns) : null;

        // Text on a colored column can start closer to the edge of the page than the rest, so the other side counts then.
        var margin = side is not null && columns.IsRightMain
            ? texts[0].PageWidth - texts.Max(text => text.Text.Right)
            : MarginOf(texts);
        var name = NameIn(texts, headings, textSize);
        var band = AreMost(HasBand) ? MostCommonOf(mainHeadings.FindAll(HasBand).Select(heading => heading.First), BackgroundOf) : null;
        var isNameInSide = side is not null && name is not null && columns.IsSide(name);
        var banner = name is not null && !isNameInSide && HasBanner(name.Text) ? BackgroundOf(name) : null;
        var heading = MostCommonOf(mainHeadings.Select(heading => heading.First), text => HeadingStyle.Of(text.Text).Color);
        look = look with
        {
            TextSize = ResumeLook.TextSizes.MinBy(size => Math.Abs(size - textSize)),
            SectionDesign = band is not null
                ? AreMost(HasBox) && !WordValues.IsDark(band) ? SectionDesign.Bands : SectionDesign.Bars
                : AreMost(HasBox) ? SectionDesign.Boxes : SectionDesign.Open,
            HeadingColor = mainHeadings.CountBy(heading => HeadingColorOf(heading.Style.Color)).MaxBy(count => count.Value).Key,
            SideIsColored = side is not null,
        };
        var colors = new ExampleColors { Heading = HexColor.DarkenForWhite(heading), Banner = banner, Band = band, Side = side };
        var hasColors = (band ?? side ?? banner) is not null || HueOf(heading) is not null;
        if (hasColors && !ResumeLayout.HasColors(look, colors))
            look = look with { ExampleColors = colors, UsesExampleColors = true };

        // In a box or frame, the text is narrower than the column.
        if (hasTwoColumns)
            look = look with { SideWidth = SideWidthOf(texts, columns, margin, 2 * (ResumeLayout.TextMarginOf(look) - ResumeLayout.MarginOf(look))) };

        return look with
        {
            Font = PageText.MostCommon(texts, text => FontOf(text.Font)),
            LineSpacing = LineSpacingOf(texts, textSize) is { } spacing
                ? Closest<LineSpacing>(option => ResumeLayout.LineSpacingOf(look with { LineSpacing = option }) - spacing)
                : look.LineSpacing,
            Margins = Closest<Margins>(option => ResumeLayout.TextMarginOf(look with { Margins = option }) - margin),
            PaperSize = Closest<PaperSize>(option =>
                ResumeLayout.PageSizeOf(look with { PaperSize = option }).Width - texts[0].PageWidth),
            NamePosition = name is null ? look.NamePosition : IsAtColumnStart(name) ? TextPosition.Left : PositionOf(name, margin),
            NameInCapitals = name is null ? look.NameInCapitals : HeadingStyle.Of(name.Text).IsCapitals,
            NameInBold = name is null || name.Text.IsBold || BoldName().IsMatch(name.Text.Font),
            NameIsLarge = name is not null && name.Text.Size / textSize > (ResumeLayout.UsualName + ResumeLayout.LargeName) / 2,
            NameHasBanner = banner is not null,
            ContactBesideName = name is not null && (isNameInSide || HasContactBeside(name)),
            DatesOnLeft = HasDatesOnLeft(),
            TitlePosition = AreMost(heading => PositionOf(heading.First, margin) == TextPosition.Centered)
                ? TextPosition.Centered
                : TextPosition.Left,
            TitlesInCapitals = AreMost(heading => heading.Style.IsCapitals),

            // Bars never have lines under them, so this keeps the usual choice.
            TitlesHaveLines = look.SectionDesign == SectionDesign.Bars || AreMost(heading => heading.Style.HasLine),
        };

        // The main column can start so far to the right that a name at its start is in the middle of the page.
        bool IsAtColumnStart(PageText name) => columns.AreTwo
            && headings.Count(heading => Math.Abs(heading.First.Text.X - name.Text.X) < 3) > 1;

        // A column can have a color of its own behind everything, so only a change of color is a band.
        bool HasBand(Heading heading) => columns.TextsUnder(heading, headings).FirstOrDefault() is { } under
            && heading.First.Text.Background != under.Text.Background;

        // The line on top of a box starts further left than the text inside it. A line between sections starts with the text.
        bool HasBox(Heading heading) => heading.First.Text.LineAboveStart is { } start
            && start < columns.TextsUnder(heading, headings).Append(heading.First).Min(text => text.Text.X) - LeastBoxSpace;

        bool HasContactBeside(PageText name)
        {
            var references = headings.Where(heading => heading.Topic == ExampleTopic.References)
                .SelectMany(heading => columns.TextsUnder(heading, headings)).ToHashSet();
            var contacts = texts.Where(text => text.Page == name.Page && text.HasContactDetail && !references.Contains(text)).ToList();
            return contacts.Count(text => text.Text.X > name.Text.Right || text.Text.Right < name.Text.X) * 2 > contacts.Count;
        }

        bool HasDatesOnLeft()
        {
            var entries = mainHeadings.FindAll(heading => heading.Topic is ExampleTopic.Experience or ExampleTopic.Education)
                .Select(heading => columns.TextsUnder(heading, headings).ToList())
                .Where(under => under.Exists(text => text.HasDate)).ToList();
            return entries.Count(under =>
            {
                var date = under.Find(text => text.HasDate)!;
                return date.Text.Text.Length <= LongestDate
                    && under.TrueForAll(text => text.HasDate || text.Page != date.Page || text.Text.X > date.Text.X - 3)
                    && under.Exists(text => text.Row == date.Row && text.Text.X > date.Text.Right);
            }) * 2 > entries.Count;
        }

        bool AreMost(Predicate<Heading> matches) => mainHeadings.FindAll(matches).Count * 2 > mainHeadings.Count;
    }

    /// <summary>The person's name, which is the largest text at the top that is not a heading, or null if there is none.</summary>
    private static PageText? NameIn(ImmutableList<PageText> texts, ImmutableList<Heading> headings, double textSize) =>
        texts
            .Where(text => text.Page == texts[0].Page && text.Text.Y < text.PageWidth * TopArea
                && text.Text.Text.Length < LongestName && text.Text.Text.Count(char.IsLetter) > 2
                && !text.HasContactDetail && !text.HasDate
                && !headings.Exists(heading => heading.First == text || heading.Last == text)
                && (HeadingStyle.Of(text.Text).IsLarger(textSize) || text.Place.CompareTo(headings.Min(heading => heading.First.Place)) < 0))
            .MaxBy(text => text.Text.Size);

    /// <summary>The color behind most of the side column, or null when it is the same as behind the main one.</summary>
    private static string? SideColorOf(ImmutableList<PageText> texts, ExampleColumns columns)
    {
        var inSide = texts.FindAll(columns.IsSide);
        var color = MostCommonOf(inSide, BackgroundOf);
        var isMost = LettersIn(inSide.FindAll(text => BackgroundOf(text) == color)) > LettersIn(inSide) * 0.6;
        return isMost && color != MostCommonOf(texts.RemoveAll(columns.IsSide), BackgroundOf) && HexColor.ContrastOf(color, HexColor.White) > 1.03
            ? color
            : null;

        static int LettersIn(ImmutableList<PageText> texts) => texts.Sum(text => text.Text.Text.Length);
    }

    /// <param name="insets">The space between the text and both sides of its box or frame. On the left, it is a part of what is measured.</param>
    private static double SideWidthOf(ImmutableList<PageText> texts, ExampleColumns columns, double margin, double insets)
    {
        var right = Math.Max(texts.Max(text => text.Text.Right), texts[0].PageWidth - margin);
        var side = columns.IsRightMain ? columns.RightStart - margin : right - columns.RightStart + insets;
        return ResumeLook.SideWidths.MinBy(width => Math.Abs(width - side / (right - margin + insets)));
    }

    // Under white text the color can be too light to read it, so it gets darker.
    private static string BackgroundOf(PageText text) =>
        IsLight(text.Text) && text.Text.Background != ExampleText.White ? HexColor.DarkenForWhite(text.Text.Background) : text.Text.Background;

    private static bool HasBanner(ExampleText name) =>
        name.Background != ExampleText.White && (IsLight(name) || WordValues.IsDark(name.Background));

    private static bool IsLight(ExampleText text) => HexColor.ContrastOf(text.Color, HexColor.White) < 1.6;

    private static string MostCommonOf(IEnumerable<PageText> texts, Func<PageText, string> colorOf) =>
        texts.GroupBy(colorOf).MaxBy(group => group.Sum(text => text.Text.Text.Length))!.Key;

    // A long text can start at the margin and still have its middle near the middle of the page.
    private static TextPosition PositionOf(PageText text, double margin) =>
        text.Text.X > margin + text.Text.Size
        && Math.Abs((text.Text.X + text.Text.Right) / 2 - text.PageWidth / 2) < text.PageWidth * CenterDrift
            ? TextPosition.Centered
            : TextPosition.Left;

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
        var (red, green, blue) = HexColor.PartsOf(color);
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

    // Files can name a bold font without saying that it is bold.
    [GeneratedRegex("bold|black|heavy", RegexOptions.IgnoreCase)]
    private static partial Regex BoldName();

    [GeneratedRegex("sans|gothic", RegexOptions.IgnoreCase)]
    private static partial Regex SansName();
}
