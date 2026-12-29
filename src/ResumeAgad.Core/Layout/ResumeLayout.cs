using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Layout;

/// <summary>Lays out a resume on pages, following the built-in template and the look chosen for it.</summary>
public partial class ResumeLayout
{
    private const double PointIndent = 14;
    private const double BulletIndent = 4;
    private const double SideGap = 14;
    private const double RuleThickness = 0.8;

    /// <summary>The size of the name, times the text size.</summary>
    public const double UsualName = 1.62;

    /// <inheritdoc cref="UsualName"/>
    public const double LargeName = 2.7;

    // Dates in a column of their own go on two lines when they would take up more of the width than this.
    private const double WidestDates = 0.27;

    private const string BoxLine = "#cfd3da";
    private const string Bullet = "•";

    private readonly ResumeLook _look;
    private readonly double _pageWidth;
    private readonly double _pageHeight;
    private readonly double _margin;
    private readonly double _textSize;
    private readonly double _lineSpacing;
    private readonly string _headingColor;
    private readonly string _linkColor;
    private readonly string _bandColor;

    // The color behind this part when it is not the white page.
    private readonly string? _behind;

    private readonly TextStyle _plain;
    private readonly TextStyle _bold;
    private readonly TextStyle _italic;
    private readonly TextStyle _nameStyle;
    private readonly TextStyle _headlineStyle;
    private readonly TextStyle _sectionTitleStyle;

    // Where the text goes: everything between the margins, or a part of it, such as a column.
    private double _left;
    private double _contentWidth;

    // How far entries start to the right of their dates. It is 0 when dates are at the right side.
    private double _datesWidth;

    // Whether the dates were already placed to the left of this part.
    private bool _isBesideDates;

    // Whether this is the side column, which has no room for dates beside a title.
    private bool _isNarrow;

    private ResumeLayout(ResumeLook look, string? behind = null)
    {
        _look = look;
        _behind = behind;
        var page = behind ?? HexColor.White;
        var ink = HexColor.TextOn(page);
        (_pageWidth, _pageHeight) = PageSizeOf(look);
        _margin = MarginOf(look);
        _left = _margin;
        _contentWidth = _pageWidth - 2 * _margin;
        _textSize = look.TextSize;
        _lineSpacing = LineSpacingOf(look);
        _headingColor = HexColor.ReadableOn(page, HeadingColorOf(look));
        _bandColor = BandColorOf(look);
        _linkColor = HexColor.ReadableOn(page, HasColor(look) ? _headingColor : "#1d4ed8");

        _plain = new(look.Font, FontFace.Regular, _textSize, ink);
        _bold = _plain with { Face = FontFace.Bold };
        _italic = _plain with { Face = FontFace.Italic };
        _nameStyle = (look.NameInBold ? _bold : _plain) with
        {
            Size = _textSize * (look.NameIsLarge ? LargeName : UsualName),
            Color = look.NameHasBanner ? HexColor.TextOn(BannerColorOf(look)) : ink,
        };
        _headlineStyle = _bold with { Size = _textSize * 1.1, Color = _nameStyle.Color };
        _sectionTitleStyle = _bold with { Size = _textSize * 1.08, Color = TitleColor() };

        string TitleColor() => Design switch
        {
            SectionDesign.Bands => HexColor.ReadableOn(_bandColor, _headingColor),
            SectionDesign.Bars => HexColor.TextOn(BarColorOf(look)),
            _ => _headingColor,
        };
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

    /// <summary>The space between the text and each side of the page. In a frame, the text starts further in.</summary>
    public static double TextMarginOf(ResumeLook look) =>
        MarginOf(look) + (look.SectionDesign is SectionDesign.Open or SectionDesign.Bars ? 0 : InsetOf(look));

    // The space between text and the sides of the bar or frame that it is in.
    private static double InsetOf(ResumeLook look) => look.TextSize * 1.4;

    /// <summary>The distance between lines, times the text size.</summary>
    public static double LineSpacingOf(ResumeLook look) => look.LineSpacing switch
    {
        LineSpacing.Tight => 1.15,
        LineSpacing.Roomy => 1.45,
        _ => 1.3,
    };

    // Text needs a contrast of at least 4.5:1 with the white page.
    public static string HeadingColorOf(ResumeLook look) => ExampleColorsOf(look)?.Heading ?? look.HeadingColor switch
    {
        HeadingColor.Navy => "#1f3f75",
        HeadingColor.Maroon => "#7a1f35",
        HeadingColor.Teal => "#0f5c63",
        _ => HexColor.Ink,
    };

    /// <summary>The light color behind section titles and contact details.</summary>
    public static string BandColorOf(ResumeLook look) => ExampleColorsOf(look) is { } colors
        ? (look.SectionDesign == SectionDesign.Bands ? colors.Band : null) ?? HexColor.Mix(colors.Heading, HexColor.White, 0.09)
        : look.HeadingColor switch
        {
            HeadingColor.Navy => "#ebf0f9",
            HeadingColor.Maroon => "#f8ecef",
            HeadingColor.Teal => "#e7f2f3",
            _ => "#eff0f2",
        };

    /// <summary>Whether a look has these colors already, without those of an example.</summary>
    public static bool HasColors(ResumeLook look, ExampleColors colors)
    {
        var own = look with { UsesExampleColors = false };
        return IsSame(colors.Heading, HeadingColorOf(own))
            && IsSame(colors.Banner, BannerColorOf(own))
            && IsSame(colors.Band, own.SectionDesign == SectionDesign.Bars ? BarColorOf(own) : BandColorOf(own))
            && IsSame(colors.Side, SideColorOf(own));

        static bool IsSame(string? color, string ownColor) => color is null || color.Equals(ownColor, StringComparison.OrdinalIgnoreCase);
    }

    private static ExampleColors? ExampleColorsOf(ResumeLook look) => look.UsesExampleColors ? look.ExampleColors : null;

    private static string BannerColorOf(ResumeLook look) => ExampleColorsOf(look)?.Banner ?? HeadingColorOf(look);

    private static string BarColorOf(ResumeLook look) => ExampleColorsOf(look)?.Band ?? HeadingColorOf(look);

    private static string SideColorOf(ResumeLook look) => ExampleColorsOf(look)?.Side ?? BandColorOf(look);

    // Links in the color of black or gray titles would not look like links.
    private static bool HasColor(ResumeLook look)
    {
        var (red, green, blue) = HexColor.PartsOf(HeadingColorOf(look));
        return Math.Max(red, Math.Max(green, blue)) - Math.Min(red, Math.Min(green, blue)) > 35;
    }

    // On a colored side column, bands and boxes would be one color on another.
    private SectionDesign Design => _behind is not null && _look.SectionDesign != SectionDesign.Bars ? SectionDesign.Open : _look.SectionDesign;

    private bool HasBands => Design == SectionDesign.Bands;

    private double Inset => InsetOf(_look);

    private double Right => _left + _contentWidth;

    private double SpaceAboveTitles => _textSize * 0.8;

    private double SpaceBetweenEntries => _textSize * 0.45;

    private PageLayout LayOut(ResumeContent content)
    {
        var frame = HasBands ? FrameAround() : null;
        List<Row> header = [.. HeaderRows(content.Profile).Select(row => row with { Frame = frame })];
        if (_look.SideColumn != SideColumn.None && LayOutColumns(content, header) is { } columns)
            return columns;

        List<Row> rows = [.. header, .. SectionRows(content.Sections, frame, datesOnLeft: _look.DatesOnLeft)];
        return Join([Break(rows, _margin)]);
    }

    /// <summary>Both columns, or null when one of them would be empty. A single column can use the whole width.</summary>
    private PageLayout? LayOutColumns(ResumeContent content, List<Row> header)
    {
        var isColored = _look.SideIsColored;
        var (main, side) = Columns(isColored);
        var mainFrame = HasBands ? main.FrameAround() : null;
        var mainRows = main.SectionRows(content.Sections.RemoveAll(IsInSide), mainFrame, datesOnLeft: _look.DatesOnLeft);
        var sideRows = side.SectionRows(
            content.Sections.FindAll(IsInSide), side.HasBands ? side.FrameAround() : null, datesOnLeft: false);
        if (mainRows.Count == 0 || sideRows.Count == 0)
            return null;

        // On a colored column, the contact details start at the top and do not wait for the name to end.
        if (isColored && HasContactBesideName(content.Profile))
        {
            header = [];
            mainRows = [.. main.NameBlock(content.Profile).Select(row => row with { Frame = mainFrame }), .. mainRows];
            sideRows = [.. side.ContactLines(content.Profile), .. sideRows];
        }

        // Contact details can be so long that the header needs more than one page.
        var top = Break(header, _margin);
        if (top.Count > 1)
            return null;

        var headerEnd = header.Count == 0 ? 0 : top[0].Bottom + (HasBands ? 0 : SpaceAboveTitles);
        var start = header.Count == 0 ? _margin : headerEnd + (isColored ? SpaceAboveTitles : 0);
        var pages = Join([top, Break(mainRows, start), Break(sideRows, start)]);
        return isColored ? pages with { Pages = [.. pages.Pages.Select(AddColor)] } : pages;

        bool IsInSide(Section section) => content.SideIds.Contains(section.Id);

        // The color goes from the header, or the top of the page, to the bottom and the side of the page.
        Page AddColor(Page page, int number)
        {
            var top = number == 0 ? headerEnd : 0;
            var (left, right) = side._left < main._left
                ? (0, (side.Right + main._left) / 2)
                : ((main.Right + side._left) / 2, _pageWidth);
            var color = new PlacedRule(left, top, right - left, _pageHeight - top, SideColorOf(_look));
            return page with { Rules = page.Rules.Insert(0, color) };
        }
    }

    private ImmutableList<ColumnPart> Break(IReadOnlyList<Row> rows, double start) => PageBreaker.Break(rows, _pageHeight, _margin, start);

    private PageLayout Join(IReadOnlyList<ImmutableList<ColumnPart>> columns) =>
        PageBreaker.Join(columns, _pageWidth, _pageHeight, _margin, endTogether: HasBands);

    /// <summary>The same look in a part of the page.</summary>
    private ResumeLayout Within(double left, double width) => new(_look, _behind) { _left = left, _contentWidth = width, _isNarrow = _isNarrow };

    private ResumeLayout WithInset(double inset) => Within(_left + inset, _contentWidth - 2 * inset);

    private (ResumeLayout Main, ResumeLayout Side) Columns(bool isColored = false)
    {
        var gap = isColored ? _textSize * 3 : Design switch
        {
            SectionDesign.Bands => 0,
            SectionDesign.Boxes => _textSize,
            _ => _textSize * 2.2,
        };
        var side = (_contentWidth - gap) * _look.SideWidth;
        var main = _contentWidth - gap - side;
        var isLeft = _look.SideColumn == SideColumn.Left;
        var outside = isColored ? Math.Max(0, _margin - _textSize * 2) : 0;
        var narrow = new ResumeLayout(_look, isColored ? SideColorOf(_look) : null)
        {
            // The color reaches the edge of the page, so the text can start closer to it.
            _left = isLeft ? _left - outside : _left + main + gap,
            _contentWidth = side + outside,
            _isNarrow = true,
        };
        return (Within(isLeft ? _left + side + gap : _left, main), narrow);
    }

    private Frame FrameAround() => HasBands
        ? new Frame(_left, _contentWidth, _headingColor, _headingColor, isAlwaysThickOnTop: false)
        : new Frame(_left, _contentWidth, BoxLine, _headingColor, isAlwaysThickOnTop: true);

    private List<Row> HeaderRows(Profile profile)
    {
        var name = NameRows(profile);
        var hasContacts = ContactsOf(profile).Count > 0;
        var nameColor = _look.NameHasBanner ? BannerColorOf(_look) : null;

        // Without a banner or a frame there is nothing to keep a distance from.
        var isPlain = !_look.NameHasBanner && !HasBands;
        var contactColor = isPlain ? null : _bandColor;

        if (HasContactBesideName(profile))
        {
            var (main, side) = Columns();
            var space = isPlain ? 0 : Inset;
            var height = Math.Max(NameBar(0).Height, ContactBar(0).Height);
            var (nameBar, contactBar) = (NameBar(height), ContactBar(height));
            return
            [
                nameBar with
                {
                    Texts = nameBar.Texts.AddRange(contactBar.Texts),
                    Rules = nameBar.Rules.AddRange(contactBar.Rules),
                },
            ];

            Row NameBar(double height) => main.Bar(part => part.NameRows(profile), space, nameColor, height);
            Row ContactBar(double height) => side.Bar(part => part.ContactLines(profile), space, contactColor, height);
        }

        if (isPlain)
            return [.. name, .. ContactRows(profile)];

        List<Row> rows = [];
        if (name.Count > 0)
            rows.Add(Bar(part => part.NameRows(profile), Inset, nameColor));
        if (hasContacts)
        {
            var bar = Bar(part => part.ContactRows(profile), _textSize * 0.5, contactColor);
            rows.Add(HasBands ? bar with { Rules = bar.Rules.Add(FullRule(0)) } : bar);
        }

        return rows;
    }

    private bool HasContactBesideName(Profile profile) =>
        _look.ContactBesideName && ContactsOf(profile).Count > 0 && NameRows(profile).Count > 0;

    // The name with its banner, or with space around it in a frame.
    private List<Row> NameBlock(Profile profile) => _look.NameHasBanner || HasBands
        ? [Bar(part => part.NameRows(profile), Inset, _look.NameHasBanner ? BannerColorOf(_look) : null)]
        : NameRows(profile);

    /// <summary>Joins rows into one, with space around them and a color behind them.</summary>
    /// <param name="space">The space above and below. If it is not 0, there is space at the sides too.</param>
    /// <param name="inset">The space at the sides, if it is not the usual one.</param>
    /// <param name="leastHeight">The rows are in the middle when they need less than this.</param>
    private Row Bar(Func<ResumeLayout, List<Row>> rowsIn, double space, string? color, double leastHeight = 0, double? inset = null)
    {
        var rows = rowsIn(space > 0 ? WithInset(inset ?? Inset) : this);
        var needed = rows.Sum(row => row.Height) + rows.Skip(1).Sum(row => row.SpaceBefore);
        var height = Math.Max(needed + 2 * space, leastHeight);
        var y = (height - needed) / 2;
        List<PlacedText> texts = [];
        foreach (var (index, row) in rows.Index())
        {
            y += index == 0 ? 0 : row.SpaceBefore;
            texts.AddRange(row.Texts.Select(text => text with { Y = text.Y + y }));
            y += row.Height;
        }

        return new Row(height)
        {
            Texts = [.. texts],
            Rules = color is null ? [] : [new PlacedRule(_left, 0, _contentWidth, height, color)],
        };
    }

    private PlacedRule FullRule(double y) => new(_left, y, _contentWidth, RuleThickness, _headingColor);

    private List<Row> NameRows(Profile profile) =>
    [
        .. Paragraph(
            [new TextRun(Capitals(profile.Name, _look.NameInCapitals), _nameStyle)],
            lineSpacing: _look.NameIsLarge ? 1.15 : null, position: _look.NamePosition),
        .. Paragraph([new TextRun(profile.Headline, _headlineStyle)], position: _look.NamePosition),
    ];

    private List<TextRun> ContactsOf(Profile profile)
    {
        TextRun[] contacts =
        [
            new(profile.Location, _plain),
            new(profile.Phone, _plain),
            new(profile.Email, LinkTo("mailto:" + ResumeFonts.RemoveInvisible(profile.Email).Trim())),
            .. profile.Links.Select(link => WebLink(link.Url)),
        ];
        return [.. contacts.Where(contact => !string.IsNullOrWhiteSpace(contact.Text))];
    }

    private List<Row> ContactRows(Profile profile)
    {
        var separator = new TextRun(Bullet, _plain);
        var runs = ContactsOf(profile).SelectMany(contact => new[] { separator, contact }).Skip(1);

        var lines = LineBreaker.Break(runs, _contentWidth).Select(WithoutLooseSeparators).Where(line => line.Count > 0);
        return SpaceAbove(1, [.. lines.Select(line => TextRow(line, StartOf(line, _look.NamePosition), _lineSpacing))]);
    }

    private List<Row> ContactLines(Profile profile) => [.. ContactsOf(profile).SelectMany(contact => Paragraph([contact]))];

    private List<Row> SectionRows(ImmutableList<Section> sections, Frame? frame, bool datesOnLeft)
    {
        var part = Design is SectionDesign.Open or SectionDesign.Bars ? this : WithInset(Inset);
        if (datesOnLeft)
            part._datesWidth = part.WidthForDates(sections);

        List<Row> rows = [];
        foreach (var section in sections)
        {
            // Entries that are still blank should not leave a title with nothing under it.
            var under = part.RowsUnderTitle(section);
            if (under.Count > 0)
                AddSection(section.Title, under);
        }

        return rows;

        void AddSection(string title, List<Row> under)
        {
            var titleRows = part.TitleRows(title);
            var space = SpaceAboveTitles;
            switch (Design)
            {
                case SectionDesign.Bands when titleRows.Count > 0:
                    var band = Bar(inside => inside.TitleRows(title), _textSize * 0.3, _bandColor);
                    band = band with
                    {
                        Rules = band.Rules.Add(FullRule(0)).Add(FullRule(band.Height - RuleThickness)),
                        KeepWithNext = true,
                        Frame = frame,
                        SpaceBefore = rows.Count == 0 ? 0 : space,
                    };
                    rows.AddRange([band, .. InFrame(SpaceAbove(space, under))]);
                    break;

                case SectionDesign.Boxes when titleRows.Count > 0 || rows.Count == 0:
                    frame = FrameAround();
                    List<Row> box = [.. titleRows, .. _look.TitlesHaveLines ? under : SpaceAbove(_textSize * 0.25, under)];
                    rows.AddRange(InFrame(SpaceAbove(rows.Count == 0 ? 2 * space : 3 * space, box)));
                    break;

                case SectionDesign.Bars when titleRows.Count > 0:
                    var bar = Bar(inside => inside.TitleRows(title), _textSize * 0.15, BarColorOf(_look), inset: _textSize * 0.6);
                    rows.AddRange([bar with { SpaceBefore = space, KeepWithNext = true }, .. SpaceAbove(_textSize * 0.4, under)]);
                    break;

                case SectionDesign.Open when titleRows.Count > 0:
                    rows.AddRange([.. SpaceAbove(space, titleRows), .. under]);
                    break;

                // A section without a title goes on with the one above. It still gets the space that separates them.
                case SectionDesign.Open or SectionDesign.Bars:
                    rows.AddRange([new Row(0) { SpaceBefore = space, KeepWithNext = true }, .. under]);
                    break;

                default:
                    rows.AddRange(InFrame(SpaceAbove(rows.Count == 0 ? space : SpaceBetweenEntries, under)));
                    break;
            }
        }

        IEnumerable<Row> InFrame(List<Row> framed) => framed.Select(row => row with { Frame = frame, FramePadding = SpaceAboveTitles });
    }

    private List<Row> RowsUnderTitle(Section section)
    {
        var hasDates = _datesWidth > 0 && section.Entries.Exists(entry => !string.IsNullOrWhiteSpace(entry.Dates));
        return
        [
            .. section.Kind switch
            {
                SectionKind.Text => Paragraph([new TextRun(section.Text, _plain)]),
                SectionKind.Skills => section.Entries.SelectMany(SkillRows),
                _ => section.Entries.SelectMany((entry, index) => SpaceAbove(
                    index == 0 ? 0 : SpaceBetweenEntries,
                    hasDates ? RowsBesideDates(entry, section.Kind) : EntryRows(entry, section.Kind))),
            },
        ];
    }

    /// <summary>The title, or nothing if it is blank.</summary>
    private List<Row> TitleRows(string title)
    {
        var rows = Paragraph(
            [new TextRun(Capitals(title, _look.TitlesInCapitals), _sectionTitleStyle)], lineSpacing: 1.35, position: _look.TitlePosition);

        // Bands have their own lines, and bars need none.
        if (rows.Count > 0 && _look.TitlesHaveLines && Design is not (SectionDesign.Bands or SectionDesign.Bars))
        {
            var last = rows[^1];
            rows[^1] = last with
            {
                Height = last.Height + 4,
                Rules = [FullRule(last.Height)],
            };
        }

        return KeepTogether(rows, withNext: true);
    }

    private IEnumerable<Row> SkillRows(Entry group)
    {
        var name = string.IsNullOrWhiteSpace(group.Title) ? "" : group.Title.Trim() + ":";
        return SpaceAbove(1, Paragraph([new TextRun(name, _bold), new TextRun(group.Text, _plain)]));
    }

    private double WidthForDates(ImmutableList<Section> sections)
    {
        var widest = sections.SelectMany(section => section.Entries)
            .SelectMany(entry => LineBreaker.Break([new TextRun(entry.Dates, _plain)], _contentWidth))
            .Select(LineBreaker.WidthOf).DefaultIfEmpty().Max();
        return widest == 0 ? 0 : Math.Min(widest, _contentWidth * WidestDates) + SideGap;
    }

    private List<Row> RowsBesideDates(Entry entry, SectionKind kind)
    {
        var part = Within(_left + _datesWidth, _contentWidth - _datesWidth);
        part._isBesideDates = true;
        var rows = part.EntryRows(entry with { Dates = "" }, kind);
        var dates = LineBreaker.Break([new TextRun(entry.Dates, _plain with { Color = _headingColor })], _datesWidth - SideGap);
        if (dates.Count == 0)
            return rows;

        if (rows.Count == 0)
            rows.Add(new Row(0));

        // All of the dates go with the first row, so they are read together and before the job.
        var lineHeight = _textSize * _lineSpacing;
        rows[0] = rows[0] with
        {
            Texts = [
                .. dates.SelectMany((line, index) => Place(line, _left, lineHeight)
                    .Select(text => text with { Y = text.Y + index * lineHeight })),
                .. rows[0].Texts,
            ],
        };

        var missing = dates.Count * lineHeight - rows.Sum(row => row.Height);
        if (missing > 0)
            rows[^1] = rows[^1] with { Height = rows[^1].Height + missing };
        return rows;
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

        List<TextRun> top = string.IsNullOrWhiteSpace(entry.Tools)
            ? [new TextRun(first, _bold)]
            : [new TextRun(first, _bold), new TextRun("|", _plain), new TextRun(entry.Tools, _italic)];
        List<TextRun> below = [new TextRun(second, _italic)];

        // With the dates on the left, the location goes right after the employer.
        if (_isBesideDates && hasPlace)
        {
            var line = organizationFirst ? top : below;
            line.AddRange(string.IsNullOrWhiteSpace(entry.Organization) ? [place] : [new TextRun("|", _plain), place]);
            (firstRight, secondRight) = (link, new TextRun("", _plain));
        }

        if (_isNarrow)
        {
            var separator = new TextRun(hasDates && hasPlace ? "|" : "", _plain);
            return WithPoints([.. Paragraph(top), .. Paragraph(below), .. Paragraph([place, separator, dates]), .. Paragraph([link])]);
        }

        List<Row> heading =
        [
            .. TwoSided(top, firstRight),
            .. TwoSided(below, secondRight),
            .. hasDates && hasPlace ? Paragraph([link]) : [],
        ];

        return WithPoints(heading);

        List<Row> WithPoints(List<Row> above) =>
        [
            .. KeepTogether(above, withNext: points.Count > 0),
            .. points.SelectMany((point, index) => SpaceAbove(index == 0 ? 2.5 : 1.2, PointRows(point))),
        ];
    }

    private List<Row> PointRows(Point point)
    {
        var rows = Paragraph([new TextRun(point.Text, _plain)], PointIndent);
        var bullet = Place([new Word(Bullet, _plain)], _left + BulletIndent, rows[0].Height);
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

        var placed = Place(rightLines[0], _left + _contentWidth - rightWidth, rows[0].Height);
        rows[0] = rows[0] with { Texts = rows[0].Texts.AddRange(placed) };
        return rows;
    }

    private List<Row> Paragraph(
        IEnumerable<TextRun> runs, double indent = 0, double? width = null, double? lineSpacing = null,
        TextPosition position = TextPosition.Left) =>
        [.. LineBreaker.Break(runs, width ?? _contentWidth - indent)
            .Select(line => TextRow(line, StartOf(line, position) + indent, lineSpacing ?? _lineSpacing))];

    private double StartOf(List<Word> line, TextPosition position) =>
        position == TextPosition.Centered ? _left + (_contentWidth - LineBreaker.WidthOf(line)) / 2 : _left;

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
