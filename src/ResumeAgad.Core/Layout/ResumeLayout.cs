using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Layout;

/// <summary>Lays out a resume on pages, following the built-in template and the look chosen for it.</summary>
public partial class ResumeLayout
{
    private const double PointIndent = 14;
    private const double BulletIndent = 4;
    private const double SideGap = 14;
    private const double RuleThickness = 0.8;

    private const string Ink = "#111827";
    private const string Bullet = "•";

    private readonly ResumeLook _look;
    private readonly double _pageWidth;
    private readonly double _pageHeight;
    private readonly double _margin;
    private readonly double _contentWidth;
    private readonly double _textSize;
    private readonly double _lineSpacing;
    private readonly string _headingColor;
    private readonly string _linkColor;

    private readonly TextStyle _plain;
    private readonly TextStyle _bold;
    private readonly TextStyle _italic;
    private readonly TextStyle _nameStyle;
    private readonly TextStyle _headlineStyle;
    private readonly TextStyle _sectionTitleStyle;

    private ResumeLayout(ResumeLook look)
    {
        _look = look;
        (_pageWidth, _pageHeight) = PageSizeOf(look);
        _margin = MarginOf(look);
        _contentWidth = _pageWidth - 2 * _margin;
        _textSize = look.TextSize;
        _lineSpacing = LineSpacingOf(look);
        _headingColor = HeadingColorOf(look);
        _linkColor = look.HeadingColor == HeadingColor.Black ? "#1d4ed8" : _headingColor;

        _plain = new(look.Font, FontFace.Regular, _textSize, Ink);
        _bold = _plain with { Face = FontFace.Bold };
        _italic = _plain with { Face = FontFace.Italic };
        _nameStyle = _bold with { Size = _textSize * 1.62 };
        _headlineStyle = _bold with { Size = _textSize * 1.1 };
        _sectionTitleStyle = _bold with { Size = _textSize * 1.08, Color = _headingColor };
    }

    public static PageLayout Create(ResumeContent content) => new ResumeLayout(content.Look).LayOut(content);

    /// <summary>The width and height of the page, in points.</summary>
    public static (double Width, double Height) PageSizeOf(ResumeLook look) => look.PaperSize switch
    {
        PaperSize.Letter => (612, 792),
        _ => (595.28, 841.89),
    };

    /// <summary>The space on each side of the page, in points.</summary>
    public static double MarginOf(ResumeLook look) => look.Margins switch
    {
        Margins.Narrow => 32,
        Margins.Wide => 56,
        _ => 42,
    };

    /// <summary>The distance between lines, times the text size.</summary>
    public static double LineSpacingOf(ResumeLook look) => look.LineSpacing switch
    {
        LineSpacing.Tight => 1.15,
        LineSpacing.Roomy => 1.45,
        _ => 1.3,
    };

    // Text needs a contrast of at least 4.5:1 with the white page.
    public static string HeadingColorOf(ResumeLook look) => look.HeadingColor switch
    {
        HeadingColor.Navy => "#1f3f75",
        HeadingColor.Maroon => "#7a1f35",
        HeadingColor.Teal => "#0f5c63",
        _ => Ink,
    };

    private PageLayout LayOut(ResumeContent content) =>
        PageBreaker.Break([.. HeaderRows(content.Profile), .. content.Sections.SelectMany(SectionRows)], _pageWidth, _pageHeight, _margin);

    private IEnumerable<Row> HeaderRows(Profile profile) =>
    [
        .. Paragraph([new TextRun(Capitals(profile.Name, _look.NameInCapitals), _nameStyle)], position: _look.NamePosition),
        .. Paragraph([new TextRun(profile.Headline, _headlineStyle)], position: _look.NamePosition),
        .. ContactRows(profile),
    ];

    private IEnumerable<Row> ContactRows(Profile profile)
    {
        TextRun[] contacts =
        [
            new(profile.Location, _plain),
            new(profile.Phone, _plain),
            new(profile.Email, LinkTo("mailto:" + ResumeFonts.RemoveInvisible(profile.Email).Trim())),
            .. profile.Links.Select(link => WebLink(link.Url)),
        ];

        var separator = new TextRun(Bullet, _plain);
        var runs = contacts
            .Where(contact => !string.IsNullOrWhiteSpace(contact.Text))
            .SelectMany(contact => new[] { separator, contact })
            .Skip(1);

        var lines = LineBreaker.Break(runs, _contentWidth).Select(WithoutLooseSeparators).Where(line => line.Count > 0);
        return SpaceAbove(1, [.. lines.Select(line => TextRow(line, StartOf(line, _look.NamePosition), _lineSpacing))]);
    }

    private IEnumerable<Row> SectionRows(Section section)
    {
        List<Row> rows =
        [
            .. section.Kind switch
            {
                SectionKind.Text => Paragraph([new TextRun(section.Text, _plain)]),
                SectionKind.Skills => section.Entries.SelectMany(SkillRows),
                _ => section.Entries.SelectMany((entry, index) =>
                    SpaceAbove(index == 0 ? 0 : _textSize * 0.45, EntryRows(entry, section.Kind))),
            },
        ];

        // Entries that are still blank should not leave a title with nothing under it.
        return rows.Count == 0 ? [] : [.. SectionTitleRows(section.Title), .. rows];
    }

    private IEnumerable<Row> SectionTitleRows(string title)
    {
        var spaceAbove = _textSize * 0.8;
        var rows = Paragraph(
            [new TextRun(Capitals(title, _look.TitlesInCapitals), _sectionTitleStyle)], lineSpacing: 1.35, position: _look.TitlePosition);

        // A section without a title still gets the space that separates it from the one above.
        if (rows.Count == 0)
            return [new Row(0) { SpaceBefore = spaceAbove, KeepWithNext = true }];

        if (_look.TitlesHaveLines)
        {
            var last = rows[^1];
            rows[^1] = last with
            {
                Height = last.Height + 4,
                Rules = [new PlacedRule(_margin, last.Height, _contentWidth, RuleThickness, _headingColor)],
            };
        }

        return SpaceAbove(spaceAbove, KeepTogether(rows, withNext: true));
    }

    private IEnumerable<Row> SkillRows(Entry group)
    {
        var name = string.IsNullOrWhiteSpace(group.Title) ? "" : group.Title.Trim() + ":";
        return SpaceAbove(1, Paragraph([new TextRun(name, _bold), new TextRun(group.Text, _plain)]));
    }

    private List<Row> EntryRows(Entry entry, SectionKind kind)
    {
        var points = entry.Points.Where(point => !string.IsNullOrWhiteSpace(point.Text)).ToList();
        var dates = new TextRun(entry.Dates, _plain);
        var place = new TextRun(entry.Location, _plain);
        var link = WebLink(entry.Link);

        // The link takes whichever place on the right is free. When both are taken, it gets its own line.
        var hasDates = !string.IsNullOrWhiteSpace(entry.Dates);
        var hasPlace = !string.IsNullOrWhiteSpace(entry.Location);
        var firstRight = hasDates ? dates : link;
        var secondRight = hasPlace || !hasDates ? place : link;

        // A certificate or award is known by its own name, so who gave it never comes first.
        var organizationFirst = _look.OrganizationFirst && kind != SectionKind.Certificates
            && !string.IsNullOrWhiteSpace(entry.Organization);
        var (first, second) = organizationFirst ? (entry.Organization, entry.Title) : (entry.Title, entry.Organization);

        // The location is the employer's, so it moves up with it and the dates go beside the job title.
        if (organizationFirst && hasPlace)
            (firstRight, secondRight) = (secondRight, firstRight);

        TextRun[] top = string.IsNullOrWhiteSpace(entry.Tools)
            ? [new TextRun(first, _bold)]
            : [new TextRun(first, _bold), new TextRun("|", _plain), new TextRun(entry.Tools, _italic)];

        List<Row> heading =
        [
            .. TwoSided(top, firstRight),
            .. TwoSided([new TextRun(second, _italic)], secondRight),
            .. hasDates && hasPlace ? Paragraph([link]) : [],
        ];

        return
        [
            .. KeepTogether(heading, withNext: points.Count > 0),
            .. points.SelectMany((point, index) => SpaceAbove(index == 0 ? 2.5 : 1.2, PointRows(point))),
        ];
    }

    private List<Row> PointRows(Point point)
    {
        var rows = Paragraph([new TextRun(point.Text, _plain)], PointIndent);
        var bullet = Place([new Word(Bullet, _plain)], _margin + BulletIndent, rows[0].Height);
        rows[0] = rows[0] with { Texts = rows[0].Texts.InsertRange(0, bullet) };
        return KeepTogether(rows, withNext: false);
    }

    /// <summary>Text on the left, with a short text such as a date at the right margin.</summary>
    private List<Row> TwoSided(IEnumerable<TextRun> left, TextRun right)
    {
        var rightLines = LineBreaker.Break([right], _contentWidth);
        if (rightLines.Count == 0)
            return Paragraph(left);

        // Text too long to sit beside the left side goes below it instead.
        var rightWidth = LineBreaker.WidthOf(rightLines[0]);
        if (rightLines.Count > 1 || rightWidth > _contentWidth / 2)
            return [.. Paragraph(left), .. Paragraph([right])];

        var rows = Paragraph(left, width: _contentWidth - rightWidth - SideGap);
        if (rows.Count == 0)
            rows.Add(new Row(_textSize * _lineSpacing));

        var placed = Place(rightLines[0], _margin + _contentWidth - rightWidth, rows[0].Height);
        rows[0] = rows[0] with { Texts = rows[0].Texts.AddRange(placed) };
        return rows;
    }

    private List<Row> Paragraph(
        IEnumerable<TextRun> runs, double indent = 0, double? width = null, double? lineSpacing = null,
        TextPosition position = TextPosition.Left) =>
        [.. LineBreaker.Break(runs, width ?? _contentWidth - indent)
            .Select(line => TextRow(line, StartOf(line, position) + indent, lineSpacing ?? _lineSpacing))];

    private double StartOf(List<Word> line, TextPosition position) =>
        position == TextPosition.Centered ? (_pageWidth - LineBreaker.WidthOf(line)) / 2 : _margin;

    private static string Capitals(string text, bool inCapitals) => inCapitals ? text.ToUpperInvariant() : text;

    // A separator is only useful between two items, not where a line starts or ends.
    private static List<Word> WithoutLooseSeparators(List<Word> line) =>
        [.. line.SkipWhile(word => word.Text == Bullet).Reverse().SkipWhile(word => word.Text == Bullet).Reverse()];

    private static Row TextRow(List<Word> line, double x, double lineSpacing)
    {
        var height = line[0].Style.Size * lineSpacing;
        return new Row(height) { Texts = Place(line, x, height) };
    }

    /// <summary>Positions a line of words, joining neighbors that share a style.</summary>
    private static ImmutableList<PlacedText> Place(List<Word> line, double x, double rowHeight)
    {
        var texts = ImmutableList.CreateBuilder<PlacedText>();
        foreach (var word in line)
        {
            if (texts.Count > 0 && texts[^1].Style == word.Style)
            {
                var last = texts[^1];
                texts[^1] = last with
                {
                    Text = last.Text + " " + word.Text,
                    Width = last.Width + word.SpaceWidth + word.Width,
                };
            }
            else
            {
                texts.Add(new PlacedText(word.Text, x, Baseline(rowHeight, word.Style.Size), word.Width, word.Style));
            }

            x += word.Width + word.SpaceWidth;
        }

        return texts.ToImmutable();
    }

    // Centers the letters in the row. They take up about 1.12 times the text size, with 0.9 of it above the baseline.
    private static double Baseline(double rowHeight, double size) => (rowHeight - size * 1.12) / 2 + size * 0.9;

    private static List<Row> SpaceAbove(double space, List<Row> rows)
    {
        if (rows.Count > 0)
            rows[0] = rows[0] with { SpaceBefore = space };
        return rows;
    }

    private static List<Row> KeepTogether(List<Row> rows, bool withNext) =>
        [.. rows.Select((row, index) => row with { KeepWithNext = index < rows.Count - 1 || withNext })];

    private TextRun WebLink(string address)
    {
        var shown = ResumeFonts.RemoveInvisible(address).Trim();
        if (!WebAddress().IsMatch(shown))
            return new TextRun(shown, _plain);

        var hasProtocol = shown.StartsWith("http", StringComparison.OrdinalIgnoreCase) && shown.Contains("://");
        return hasProtocol
            ? new TextRun(shown[(shown.IndexOf("://", StringComparison.Ordinal) + 3)..], LinkTo(shown))
            : new TextRun(shown, LinkTo("https://" + shown));
    }

    private TextStyle LinkTo(string address) => _plain with { Color = _linkColor, Link = address };

    // An address such as example.com/page, with or without http:// or https:// in front.
    [GeneratedRegex(@"^(https?://)?[\w-]+(\.[\w-]+)+", RegexOptions.IgnoreCase)]
    private static partial Regex WebAddress();
}
