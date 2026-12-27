using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Layout;

/// <summary>Lays out a resume on A4 pages, following the built-in template.</summary>
public static partial class ResumeLayout
{
    public const double Margin = 42;

    private const double ContentWidth = PageLayout.PageWidth - 2 * Margin;
    private const double TextSize = 10.5;
    private const double LineSpacing = 1.3;
    private const double PointIndent = 14;
    private const double BulletIndent = 4;
    private const double SideGap = 14;
    private const double RuleThickness = 0.8;

    private const string Ink = "#111827";
    private const string LinkColor = "#1d4ed8";
    private const string Bullet = "•";

    private static readonly TextStyle Plain = new(FontFace.Regular, TextSize, Ink);
    private static readonly TextStyle Bold = Plain with { Face = FontFace.Bold };
    private static readonly TextStyle Italic = Plain with { Face = FontFace.Italic };
    private static readonly TextStyle NameStyle = Bold with { Size = TextSize * 1.62 };
    private static readonly TextStyle HeadlineStyle = Bold with { Size = TextSize * 1.1 };
    private static readonly TextStyle SectionTitleStyle = Bold with { Size = TextSize * 1.08 };

    public static PageLayout Create(ResumeContent content) =>
        PageBreaker.Break([.. HeaderRows(content.Profile), .. content.Sections.SelectMany(SectionRows)], Margin);

    private static IEnumerable<Row> HeaderRows(Profile profile) =>
    [
        .. Centered([new TextRun(profile.Name.ToUpperInvariant(), NameStyle)]),
        .. Centered([new TextRun(profile.Headline, HeadlineStyle)]),
        .. ContactRows(profile),
    ];

    private static IEnumerable<Row> ContactRows(Profile profile)
    {
        TextRun[] contacts =
        [
            new(profile.Location, Plain),
            new(profile.Phone, Plain),
            new(profile.Email, LinkTo("mailto:" + ResumeFonts.RemoveInvisible(profile.Email).Trim())),
            .. profile.Links.Select(link => WebLink(link.Url)),
        ];

        var separator = new TextRun(Bullet, Plain);
        var runs = contacts
            .Where(contact => !string.IsNullOrWhiteSpace(contact.Text))
            .SelectMany(contact => new[] { separator, contact })
            .Skip(1);

        return SpaceAbove(1, Centered(runs));
    }

    private static IEnumerable<Row> SectionRows(Section section)
    {
        List<Row> rows =
        [
            .. section.Kind switch
            {
                SectionKind.Text => Paragraph([new TextRun(section.Text, Plain)]),
                SectionKind.Skills => section.Entries.SelectMany(SkillRows),
                _ => section.Entries.SelectMany((entry, index) =>
                    SpaceAbove(index == 0 ? 0 : TextSize * 0.45, EntryRows(entry))),
            },
        ];

        // Entries that are still blank should not leave a title with nothing under it.
        return rows.Count == 0 ? [] : [.. SectionTitleRows(section.Title), .. rows];
    }

    private static IEnumerable<Row> SectionTitleRows(string title)
    {
        const double spaceAbove = TextSize * 0.8;
        var rows = Paragraph([new TextRun(title.ToUpperInvariant(), SectionTitleStyle)], lineSpacing: 1.35);

        // A section without a title still gets the space that separates it from the one above.
        if (rows.Count == 0)
            return [new Row(0) { SpaceBefore = spaceAbove, KeepWithNext = true }];

        var last = rows[^1];
        rows[^1] = last with
        {
            Height = last.Height + 4,
            Rules = [new PlacedRule(Margin, last.Height, ContentWidth, RuleThickness, Ink)],
        };
        return SpaceAbove(spaceAbove, KeepTogether(rows, withNext: true));
    }

    private static IEnumerable<Row> SkillRows(Entry group)
    {
        var name = string.IsNullOrWhiteSpace(group.Title) ? "" : group.Title.Trim() + ":";
        return SpaceAbove(1, Paragraph([new TextRun(name, Bold), new TextRun(group.Text, Plain)]));
    }

    private static List<Row> EntryRows(Entry entry)
    {
        var points = entry.Points.Where(point => !string.IsNullOrWhiteSpace(point.Text)).ToList();
        var dates = new TextRun(entry.Dates, Plain);
        var place = new TextRun(entry.Location, Plain);
        var link = WebLink(entry.Link);

        // The link takes whichever place on the right is free. When both are taken, it gets its own line.
        var hasDates = !string.IsNullOrWhiteSpace(entry.Dates);
        var hasPlace = !string.IsNullOrWhiteSpace(entry.Location);
        var firstRight = hasDates ? dates : link;
        var secondRight = hasPlace || !hasDates ? place : link;

        TextRun[] title = string.IsNullOrWhiteSpace(entry.Tools)
            ? [new TextRun(entry.Title, Bold)]
            : [new TextRun(entry.Title, Bold), new TextRun("|", Plain), new TextRun(entry.Tools, Italic)];

        List<Row> heading =
        [
            .. TwoSided(title, firstRight),
            .. TwoSided([new TextRun(entry.Organization, Italic)], secondRight),
            .. hasDates && hasPlace ? Paragraph([link]) : [],
        ];

        return
        [
            .. KeepTogether(heading, withNext: points.Count > 0),
            .. points.SelectMany((point, index) => SpaceAbove(index == 0 ? 2.5 : 1.2, PointRows(point))),
        ];
    }

    private static List<Row> PointRows(Point point)
    {
        var rows = Paragraph([new TextRun(point.Text, Plain)], PointIndent);
        var bullet = Place([new Word(Bullet, Plain)], Margin + BulletIndent, rows[0].Height);
        rows[0] = rows[0] with { Texts = rows[0].Texts.InsertRange(0, bullet) };
        return KeepTogether(rows, withNext: false);
    }

    /// <summary>Text on the left, with a short text such as a date at the right margin.</summary>
    private static List<Row> TwoSided(IEnumerable<TextRun> left, TextRun right)
    {
        var rightLines = LineBreaker.Break([right], ContentWidth);
        if (rightLines.Count == 0)
            return Paragraph(left);

        // Text too long to sit beside the left side goes below it instead.
        var rightWidth = LineBreaker.WidthOf(rightLines[0]);
        if (rightLines.Count > 1 || rightWidth > ContentWidth / 2)
            return [.. Paragraph(left), .. Paragraph([right])];

        var rows = Paragraph(left, width: ContentWidth - rightWidth - SideGap);
        if (rows.Count == 0)
            rows.Add(new Row(TextSize * LineSpacing));

        var placed = Place(rightLines[0], Margin + ContentWidth - rightWidth, rows[0].Height);
        rows[0] = rows[0] with { Texts = rows[0].Texts.AddRange(placed) };
        return rows;
    }

    private static List<Row> Paragraph(
        IEnumerable<TextRun> runs, double indent = 0, double? width = null, double lineSpacing = LineSpacing) =>
        [.. LineBreaker.Break(runs, width ?? ContentWidth - indent)
            .Select(line => TextRow(line, Margin + indent, lineSpacing))];

    private static List<Row> Centered(IEnumerable<TextRun> runs) =>
        [.. LineBreaker.Break(runs, ContentWidth)
            .Select(WithoutLooseSeparators)
            .Where(line => line.Count > 0)
            .Select(line => TextRow(line, (PageLayout.PageWidth - LineBreaker.WidthOf(line)) / 2, LineSpacing))];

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

    private static TextRun WebLink(string address)
    {
        var shown = ResumeFonts.RemoveInvisible(address).Trim();
        if (!WebAddress().IsMatch(shown))
            return new TextRun(shown, Plain);

        var hasProtocol = shown.StartsWith("http", StringComparison.OrdinalIgnoreCase) && shown.Contains("://");
        return hasProtocol
            ? new TextRun(shown[(shown.IndexOf("://", StringComparison.Ordinal) + 3)..], LinkTo(shown))
            : new TextRun(shown, LinkTo("https://" + shown));
    }

    private static TextStyle LinkTo(string address) => Plain with { Color = LinkColor, Link = address };

    // An address such as example.com/page, with or without http:// or https:// in front.
    [GeneratedRegex(@"^(https?://)?[\w-]+(\.[\w-]+)+", RegexOptions.IgnoreCase)]
    private static partial Regex WebAddress();
}
