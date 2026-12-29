using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using ResumeAgad.Core.Matching;

namespace ResumeAgad.Tests;

/// <summary>Every resume here is made up.</summary>
public sealed class LayoutFinderTests : IDisposable
{
    private const string Paragraph = PdfFile.Paragraph;

    // Steps that make the next texts of a PDF have this color.
    private const string Blue = "0.18 0.45 0.71 rg";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");

    public LayoutFinderTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private LayoutResult Find(byte[] file)
    {
        var path = Path.Combine(_folder, "example");
        File.WriteAllBytes(path, file);
        return LayoutFinder.Find(Assert.IsType<ExampleResult.Read>(ExampleFile.Read(path)).Example);
    }

    private ExampleLayout FindLayout(byte[] file) => Assert.IsType<LayoutResult.Found>(Find(file)).Layout;

    private static IEnumerable<string> Titles(ExampleLayout layout) => layout.Sections.Select(section => section.Title);

    /// <summary>
    /// The same lines as a PDF and as a Word file. A line that starts with # is a heading, * is a bold line and - is a point.
    /// </summary>
    private static byte[] Create(bool isWord, params string[] lines)
    {
        if (isWord)
        {
            const string bullets =
                """
                <w:abstractNum w:abstractNumId="1"><w:lvl w:ilvl="0"><w:numFmt w:val="bullet"/><w:pPr><w:ind w:left="360" w:hanging="360"/></w:pPr></w:lvl></w:abstractNum>
                <w:num w:numId="1"><w:abstractNumId w:val="1"/></w:num>
                """;
            return WordFile.Create(string.Concat(lines.Select(line => line[0] switch
            {
                '#' => WordFile.Write(line[1..], """<w:spacing w:before="200"/>""", """<w:b/><w:sz w:val="28"/>"""),
                '*' => WordFile.Write(line[1..], textSettings: "<w:b/>"),
                '-' => WordFile.Write(line[1..], """<w:numPr><w:ilvl w:val="0"/><w:numId w:val="1"/></w:numPr>"""),
                _ => WordFile.Write(line),
            })), numbering: bullets);
        }

        var y = 760.0;
        return PdfFile.Create(string.Concat(lines.Select(line =>
        {
            y -= line[0] == '#' ? 28 : 13;
            return line[0] switch
            {
                '#' => PdfFile.Write(line[1..], 50, y, 14, "F2"),
                '*' => PdfFile.Write(line[1..], 50, y, 11, "F2"),
                '-' => PdfFile.Write("\\225", 50, y) + PdfFile.Write(line[1..], 65, y),
                _ => PdfFile.Write(line, 50, y),
            };
        })));
    }

    // Writes texts one below the other, and returns the steps for a PDF.
    private static string Column(double x, double y, params string[] lines) => string.Concat(lines.Select((line, index) =>
        line[0] == '#'
            ? PdfFile.Write(line[1..], x, y - index * 20, 14, "F2")
            : PdfFile.Write(line, x, y - index * 20)));

    [Theory]
    [InlineData("Work History", ExampleTopic.Experience)]
    [InlineData("Working Experience", ExampleTopic.Experience)]
    [InlineData("Language Knowledge", ExampleTopic.Languages)]
    [InlineData("Computer Knowledge", ExampleTopic.Skills)]
    [InlineData("PROFESSIONAL EXPERIENCE", ExampleTopic.Experience)]
    [InlineData("Professional Background", ExampleTopic.Experience)]
    [InlineData("On-the-Job Training", ExampleTopic.Experience)]
    [InlineData("Research Experience", ExampleTopic.Experience)]
    [InlineData("About Me", ExampleTopic.Summary)]
    [InlineData("Career Objective:", ExampleTopic.Summary)]
    [InlineData("Summary of Qualifications", ExampleTopic.Summary)]
    [InlineData("Educational Attainment", ExampleTopic.Education)]
    [InlineData("Academic Background", ExampleTopic.Education)]
    [InlineData("Education & Training", ExampleTopic.Education)]
    [InlineData("Selected Projects", ExampleTopic.Projects)]
    [InlineData("Core Competencies", ExampleTopic.Skills)]
    [InlineData("Leadership Skills", ExampleTopic.Skills)]
    [InlineData("Programming Languages", ExampleTopic.Skills)]
    [InlineData("Skills/Languages", ExampleTopic.Skills)]
    [InlineData("Language Skills", ExampleTopic.Languages)]
    [InlineData("IV. Seminars and Trainings Attended", ExampleTopic.Certificates)]
    [InlineData("Licenses, Awards and Honors", ExampleTopic.Certificates)]
    [InlineData("Volunteer Experience", ExampleTopic.Volunteering)]
    [InlineData("Extra-Curricular Activities", ExampleTopic.Organizations)]
    [InlineData("Character References", ExampleTopic.References)]
    [InlineData("Hobbies and Interests", ExampleTopic.Interests)]
    [InlineData("Relevant Coursework", ExampleTopic.Courses)]
    [InlineData("Selected Publications", ExampleTopic.Publications)]
    [InlineData("S K I L L S", ExampleTopic.Skills)]
    [InlineData("W O R K E X P E R I E N C E", ExampleTopic.Experience)]
    [InlineData("Additional Information", ExampleTopic.Other)]
    [InlineData("Professional", ExampleTopic.Other)]
    [InlineData("Skills I am proud of", ExampleTopic.Other)]
    [InlineData("Military Service", ExampleTopic.Other)]
    public void Headings_are_matched_to_a_topic(string heading, ExampleTopic expected) =>
        Assert.Equal(expected, FindSection(heading)?.Topic);

    [Theory]
    [InlineData("Education & Certifications", ExampleTopic.Certificates)]
    [InlineData("Skills, Languages and Interests", ExampleTopic.Languages, ExampleTopic.Interests)]
    [InlineData("Certifications and Awards")]
    [InlineData("Volunteer Experience")]
    [InlineData("Education")]
    public void Headings_can_join_topics(string heading, params ExampleTopic[] others) =>
        Assert.Equal(others, FindSection(heading)?.OtherTopics);

    [Theory]
    [InlineData("SKILLS:", "SKILLS")]
    [InlineData("II. Education", "Education")]
    [InlineData("Education - continued", "Education")]
    [InlineData("W O R K E X P E R I E N C E", "WORK EXPERIENCE")]
    [InlineData("T O O L B O X", "TOOLBOX")]
    public void Titles_leave_out_what_is_around_the_words(string heading, string expected) =>
        Assert.Equal(expected, FindSection(heading)?.Title);

    [Fact]
    public void Personal_information_is_not_a_section() => Assert.Null(FindSection("Personal Information"));

    // The section with this heading, between two others.
    private ExampleSection? FindSection(string heading)
    {
        string[] others = heading.Any(char.IsLower) ? ["#Papers", "#Hobbies"] : ["#PAPERS", "#HOBBIES"];
        var sections = FindLayout(Create(false, others[0], Paragraph, "#" + heading, Paragraph, others[1], Paragraph)).Sections;
        return sections.Count == 3 ? sections[1] : null;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sections_are_found_in_order(bool isWord)
    {
        var layout = FindLayout(Create(
            isWord,
            "#Ana Sample", "Quezon City, 0900 000 0000",
            "#Profile", Paragraph,
            "#Work History", "*Nurse", "Example Hospital, 2020 - 2024", "-" + Paragraph, "-Trained new nurses",
            "#Things I Built", "A calendar for the ward",
            "#Skills", "*Languages", "English, Filipino", "*Tools", "Excel",
            "#Education", "Example College, 2016 - 2020"));

        Assert.Equal(
            [
                new("Profile", ExampleTopic.Summary),
                new("Work History", ExampleTopic.Experience),
                new("Things I Built", ExampleTopic.Other),
                new("Skills", ExampleTopic.Skills),
                new("Education", ExampleTopic.Education),
            ],
            layout.Sections);
        Assert.False(layout.HasTwoColumns);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Names_of_jobs_in_the_style_of_the_headings_are_not_sections(bool isWord)
    {
        var layout = FindLayout(Create(
            isWord,
            "#Experience", "#Example Hospital", "Nurse", Paragraph, "#Example Clinic", "Aide", Paragraph,
            "#Education", "Example College", "#What Drives Me", Paragraph));

        Assert.Equal(["Experience", "Education", "What Drives Me"], Titles(layout));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_file_without_clear_headings_gets_a_message(bool isWord)
    {
        string[][] files =
        [
            // Ordinary text that only looks like headings to a person
            ["#Ana Sample", "Experience", "Nurse, 2020 - 2024", Paragraph, "Education", "Example College"],

            // A letter with one known word
            ["Dear manager", Paragraph, "*Experience", Paragraph, "Thank you"],

            // An article
            ["#How we bake bread", Paragraph, "#The dough", Paragraph, "#The oven", Paragraph],
        ];

        Assert.All(files, lines => Assert.Contains("headings", Assert.IsType<LayoutResult.NotFound>(Find(Create(isWord, lines))).Message));
    }

    [Fact]
    public void A_file_with_no_text_gets_a_message() =>
        Assert.IsType<LayoutResult.NotFound>(LayoutFinder.Find(new Example([], false)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_paragraph_above_the_headings_is_a_summary_without_a_title(bool isWord)
    {
        var layout = FindLayout(Create(
            isWord, "#Ana Sample", Paragraph, Paragraph, "#Experience", "Nurse", "#Education", "Example College"));

        Assert.Equal(new ExampleSection("", ExampleTopic.Summary), layout.Sections[0]);
        Assert.Equal(3, layout.Sections.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Contact_details_are_not_a_section(bool isWord)
    {
        var layout = FindLayout(Create(
            isWord,
            "#Contact", "0900 000 0000", "#Profile", "ana@example.com", "Quezon City", "#Experience", Paragraph, "#Skills", "Excel"));

        Assert.Equal(["Experience", "Skills"], Titles(layout));
    }

    [Theory]
    [InlineData(50, 380)] // the main column is on the left
    [InlineData(250, 40)] // the main column is on the right
    public void The_main_column_of_a_pdf_comes_first(double main, double side)
    {
        const string text = "Kept the records of a small shop";
        var layout = FindLayout(PdfFile.Create(
            Column(main, 700, "#Work", text, text, text, "#Proud Moments", text, text, "#Education", text)
            + Column(side, 700, "#Contact", "0900 000 0000", "#Skills", "Excel", "Leadership", "#Superpowers", "Patience", "#Languages", "English")));

        Assert.Equal(["Work", "Proud Moments", "Education", "Skills", "Superpowers", "Languages"], Titles(layout));
        Assert.True(layout.HasTwoColumns);
    }

    [Fact]
    public void The_main_column_of_a_word_table_comes_first()
    {
        const string heading = """<w:b/><w:sz w:val="28"/>""";
        var side = WordFile.Write("Skills", textSettings: heading) + WordFile.Write("Excel")
            + WordFile.Write("Languages", textSettings: heading) + WordFile.Write("English");
        var main = WordFile.Write("About Me", textSettings: heading) + WordFile.Write(Paragraph)
            + WordFile.Write("Experience", textSettings: heading) + WordFile.Write(Paragraph);

        var layout = FindLayout(WordFile.Create(WordFile.Table([150, 300], "", [side, main])));

        Assert.Equal(["About Me", "Experience", "Skills", "Languages"], Titles(layout));
        Assert.True(layout.HasTwoColumns);
    }

    [Fact]
    public void Sections_across_the_page_stay_above_and_below_the_columns()
    {
        var layout = FindLayout(PdfFile.Create(
            Column(50, 750, "#Summary", Paragraph, "#Experience", Paragraph, Paragraph)
            + Column(50, 600, "#Education", "Example College, with honors", "#Awards", "Best nurse of the year")
            + Column(330, 600, "#Skills", "Excel", "#Interests", "Chess")
            + Column(50, 480, "#References", Paragraph)));

        Assert.Equal(["Summary", "Experience", "Education", "Awards", "Skills", "Interests", "References"], Titles(layout));
        Assert.True(layout.HasTwoColumns);
    }

    [Fact]
    public void Contact_details_across_the_top_do_not_hide_two_columns()
    {
        const string text = "Kept the records of a small shop";
        var layout = FindLayout(PdfFile.Create(
            Column(150, 750, "ana@example.com, 0900 000 0000, Quezon City, Philippines")
            + Column(40, 700, "#Profile", text, "#Experience", text, text)
            + Column(310, 700, "#Education", "Example College", "#Skills", "Excel")));

        Assert.Equal(["Profile", "Experience", "Education", "Skills"], Titles(layout));
        Assert.Equal(SideColumn.Right, layout.Look.SideColumn);
    }

    [Fact]
    public void The_exact_color_behind_a_side_column_is_found()
    {
        const string text = "Kept the records of a small shop";
        var look = FindLayout(PdfFile.Create(
            "q 0.2 0.4 0.4 rg 0 0 200 842 re f Q\n" + Column(30, 700, "#Skills", "Excel", "#Languages", "English")
            + Column(230, 700, "#Experience", text, text, text, "#Education", text))).Look;

        Assert.Equal((true, "#336666"), (look.SideIsColored, look.ExampleColors?.Side?.ToLowerInvariant()));
    }

    [Theory]
    [InlineData("0.1 0.2 0.5", "#1a3380")]
    [InlineData("0.8 0.8 0.8", "#cccccc")]
    public void Bars_behind_the_titles_without_a_frame_are_found(string color, string expected)
    {
        string Bar(int y) => $"q {color} rg 40 {y - 6} 500 20 re f Q\n";
        var look = FindLayout(PdfFile.Create(
            Bar(700) + Column(45, 700, "#Experience") + Column(40, 670, Paragraph)
            + Bar(600) + Column(45, 600, "#Skills") + Column(40, 570, Paragraph))).Look;

        Assert.Equal((SectionDesign.Bars, expected), (look.SectionDesign, look.ExampleColors?.Band?.ToLowerInvariant()));
    }

    [Fact]
    public void A_name_at_the_start_of_a_column_on_the_right_is_not_centered()
    {
        const string text = "Kept the records of a small shop";
        var layout = FindLayout(PdfFile.Create(
            PdfFile.Write("Ana Example", 240, 750, 24, "F2") + Column(40, 700, "#Skills", "Excel", "#Languages", "English")
            + Column(240, 700, "#Experience", text, text, text, "#Education", text)));

        Assert.Equal((SideColumn.Left, TextPosition.Left), (layout.Look.SideColumn, layout.Look.NamePosition));
    }

    [Fact]
    public void Two_short_sections_side_by_side_do_not_make_two_columns()
    {
        var layout = FindLayout(PdfFile.Create(
            Column(50, 750, "#Summary", Paragraph, "#Experience", Paragraph, Paragraph, Paragraph, Paragraph, "#Education", Paragraph)
            + Column(50, 560, "#Languages", "English") + Column(350, 560, "#References", "On request")));

        Assert.Equal(["Summary", "Experience", "Education", "Languages", "References"], Titles(layout));
        Assert.False(layout.HasTwoColumns);
    }

    [Fact]
    public void Headings_beside_their_sections_are_one_column()
    {
        var layout = FindLayout(PdfFile.Create(
            Column(50, 700, "#Experience") + Column(200, 700, "Nurse, 2020 - 2024", "Example Hospital")
            + Column(50, 640, "#Causes I", "#Care About") + Column(200, 640, "Clean water", "Safe streets")
            + Column(50, 580, "#Education") + Column(200, 580, "Example College", Paragraph)));

        Assert.Equal(["Experience", "Causes I Care About", "Education"], Titles(layout));
        Assert.False(layout.HasTwoColumns);
    }

    [Theory]
    [InlineData("0900 000 0000", true)]
    [InlineData("2018 - 2022", false)]
    public void Contact_details_beside_the_sections_are_a_column(string text, bool expected)
    {
        var layout = FindLayout(PdfFile.Create(
            Column(40, 660, text)
            + Column(220, 700, "#Experience", "Kept the records of a small shop", "Answered questions from customers", "#Skills", "Excel", "Filing")));

        Assert.Equal(["Experience", "Skills"], Titles(layout));
        Assert.Equal(expected, layout.HasTwoColumns);
    }

    [Fact]
    public void A_heading_repeated_on_the_next_page_is_one_section()
    {
        var layout = FindLayout(PdfFile.Create(Column(50, 700, "#Experience", Paragraph, "#Education", Paragraph), pages: 2));

        Assert.Equal(["Experience", "Education"], Titles(layout));
    }

    [Theory]
    [MemberData(nameof(Looks.Rows), MemberType = typeof(Looks))]
    public void The_look_of_the_apps_own_resumes_is_found(int row)
    {
        var data = SampleData.Create();
        var content = ResumeContent.From(data, data.Resumes[0]) with { Look = Looks.All[row] };

        var layout = FindLayout(ResumePdf.Create(ResumeLayout.Create(content), "Alex Sample"));

        Assert.Equal(Looks.All[row], layout.Look);
        Assert.Equal(Looks.All[row].TextSize, layout.TextSize);

        // The main column comes first, when there are two.
        bool IsInSide(Section section) => layout.Look.SideColumn != SideColumn.None && content.SideIds.Contains(section.Id);
        Assert.Equal(
            content.Sections.OrderBy(IsInSide)
                .Select(section => (layout.Look.TitlesInCapitals ? section.Title.ToUpperInvariant() : section.Title, IsInSide(section))),
            layout.Sections.Select(section => (section.Title, section.IsInSide)));
    }

    [Theory]
    [InlineData("Georgia", 24, 276, 1440, "1F3864", ResumeFont.Serif, 12, LineSpacing.Normal, Margins.Wide, HeadingColor.Navy, "#1f3864")]
    [InlineData("Arial", 20, 240, 720, "C00000", ResumeFont.Sans, 10, LineSpacing.Tight, Margins.Narrow, HeadingColor.Maroon, "#c00000")]
    [InlineData("Noto Sans", 16, 320, 840, "2E8B57", ResumeFont.Sans, 9.5, LineSpacing.Roomy, Margins.Normal, HeadingColor.Teal, "#2c8554")] // a little darker, so it is easy to read on white
    [InlineData("Garamond", 21, 240, 720, "404040", ResumeFont.Serif, 10.5, LineSpacing.Tight, Margins.Narrow, HeadingColor.Black, null)]
    public void The_look_of_a_word_file_is_found(
        string font, int halfPoints, int line, int margin, string color,
        ResumeFont expectedFont, double textSize, LineSpacing lineSpacing, Margins margins, HeadingColor headingColor, string? exactColor)
    {
        var styles =
            $"""
            <w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="{font}"/><w:sz w:val="{halfPoints}"/></w:rPr></w:rPrDefault>
            <w:pPrDefault><w:pPr><w:spacing w:line="{line}" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults>
            """;
        var heading = $"""<w:b/><w:sz w:val="32"/><w:color w:val="{color}"/>""";
        var page = $"""<w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="720" w:right="{margin}" w:bottom="720" w:left="{margin}"/>""";
        var body = WordFile.Write("Experience", textSettings: heading) + WordFile.Write(Paragraph + ", and " + Paragraph.ToLowerInvariant())
            + WordFile.Write("Skills", textSettings: heading) + WordFile.Write("Excel");

        var layout = FindLayout(WordFile.Create(body, page, styles));

        Assert.Equal(
            new ResumeLook
            {
                Font = expectedFont,
                TextSize = textSize,
                LineSpacing = lineSpacing,
                Margins = margins,
                HeadingColor = headingColor,
                ExampleColors = exactColor is null ? null : new ExampleColors { Heading = exactColor },
                UsesExampleColors = exactColor is not null,
                TitlesInCapitals = false,
                TitlesHaveLines = false,
            },
            layout.Look);
        Assert.Equal(halfPoints / 2.0, layout.TextSize);
    }

    [Theory]
    [InlineData("center", "ANA SAMPLE", TextPosition.Centered, true)]
    [InlineData("left", "Ana Sample", TextPosition.Left, false)]
    [InlineData("right", "Ana Sample", TextPosition.Left, false)]
    public void The_name_of_a_word_file_shows_where_it_goes(string alignment, string name, TextPosition position, bool inCapitals)
    {
        var center = """<w:jc w:val="center"/>""";
        const string heading = """<w:b/><w:sz w:val="28"/>""";
        var look = FindLayout(WordFile.Create(
            WordFile.Write(name, $"""<w:jc w:val="{alignment}"/>""", """<w:sz w:val="40"/>""")
            + WordFile.Write("ana@example.com", center)
            + WordFile.Write("WORK HISTORY", center, heading) + WordFile.Write(Paragraph)
            + WordFile.Write("EDUCATION", center, heading) + WordFile.Write("Example College"))).Look;

        Assert.Equal((position, inCapitals), (look.NamePosition, look.NameInCapitals));
        Assert.Equal((TextPosition.Centered, true, false), (look.TitlePosition, look.TitlesInCapitals, look.TitlesHaveLines));
        Assert.Equal(PaperSize.Letter, look.PaperSize);
    }

    [Theory]
    [InlineData("Nurse", "Example Hospital, Manila", false)]
    [InlineData("Example Hospital, Manila", "Nurse", true)]
    [InlineData("Nurse at Example Hospital", "Manila", false)]
    [InlineData("Example Hospital - Nurse", "2020 - 2024", true)]
    [InlineData("2020 - 2024", "Example Hospital | Nurse", true)]
    [InlineData("University Registrar", "Example College", false)]
    [InlineData("Example Trading", "Sales Associate", true)]
    [InlineData("Example Trading Inc.", "Zookeeper", true)]
    [InlineData("Zookeeper", "Example Trading Inc.", false)]
    [InlineData("Zookeeper", "Sample and Sons", false)]
    public void What_comes_first_in_a_job_is_found(string first, string second, bool organizationFirst)
    {
        var look = FindLayout(Create(
            false, "#Education", "Example College", "Diploma in Nursing", "#Experience", "*" + first, second, "-Helped the lead nurse", Paragraph)).Look;

        Assert.Equal(organizationFirst, look.OrganizationFirst);
    }

    [Theory]
    [InlineData("Example College", "Diploma in Nursing", true)]
    [InlineData("Diploma in Nursing", "Example College", false)]
    public void Schools_show_what_comes_first_when_there_are_no_jobs(string first, string second, bool organizationFirst)
    {
        var look = FindLayout(Create(false, "#Education", "*" + first, second, "#Skills", Paragraph)).Look;

        Assert.Equal(organizationFirst, look.OrganizationFirst);
    }

    [Fact]
    public void White_headings_on_colored_bars_have_the_color_of_the_bar()
    {
        string Bar(string title, double y) => $"q {Blue} 40 {y - 6} 500 22 re f Q\n" + PdfFile.Write(title, 50, y, 13, "F2", "1 g");

        var layout = FindLayout(PdfFile.Create(
            Bar("Experience", 700) + PdfFile.Write(Paragraph, 50, 670, steps: "0 g") + Bar("Education", 640)
            + PdfFile.Write("Example College", 50, 610, steps: "0 g")));

        Assert.Equal(["Experience", "Education"], Titles(layout));
        Assert.Equal(HeadingColor.Navy, layout.Look.HeadingColor);
    }

    // A Word table with a line on top of each section, in two columns.
    private static string Box(string title, string text) =>
        WordFile.Write(title, textSettings: """<w:b/><w:color w:val="2A4F86"/>""") + WordFile.Write(text);

    [Fact]
    public void Boxes_and_a_banner_in_a_word_table_are_found()
    {
        const string line = """<w:tblBorders><w:top w:val="single" w:sz="24" w:color="2A4F86"/><w:left w:val="single" w:sz="4" w:color="CCCCCC"/><w:bottom w:val="single" w:sz="4" w:color="CCCCCC"/><w:right w:val="single" w:sz="4" w:color="CCCCCC"/></w:tblBorders>""";
        const string gap = """<w:p><w:pPr><w:spacing w:before="200"/></w:pPr></w:p>""";
        string Row(string left, string right) => WordFile.Table([330, 160], line, [left, right]) + gap;
        var name = WordFile.Write("Ana Sample", """<w:shd w:val="clear" w:fill="2A4F86"/>""", """<w:b/><w:sz w:val="56"/><w:color w:val="FFFFFF"/>""");

        var layout = FindLayout(WordFile.Create(
            Row(name, WordFile.Write("0900 000 0000") + WordFile.Write("ana@example.com"))
            + Row(Box("PROFILE", Paragraph + ". " + Paragraph), Box("EDUCATION", "Example College"))
            + Row(Box("EXPERIENCE", Paragraph + ". " + Paragraph), Box("SKILLS", "Excel and filing"))));

        Assert.Equal((SectionDesign.Boxes, SideColumn.Right), (layout.Look.SectionDesign, layout.Look.SideColumn));
        Assert.True(layout.Look is { NameHasBanner: true, NameIsLarge: true, ContactBesideName: true });
        Assert.Equal([false, false, true, true], layout.Sections.Select(section => section.IsInSide));
    }

    [Fact]
    public void Lines_between_sections_and_a_colored_column_are_not_a_design()
    {
        const string line = "0 0 0 RG 1 w 50 {0} m 550 {0} l S\n";
        var lines = FindLayout(PdfFile.Create(
            Column(50, 740, "Ana Sample", "ana@example.com") + string.Format(line, 700) + Column(50, 680, "#Experience", Paragraph)
            + string.Format(line, 640) + Column(50, 620, "#Education", Paragraph)));

        Assert.Equal(SectionDesign.Open, lines.Look.SectionDesign);

        const string text = "Kept the records of a small shop";
        var column = FindLayout(PdfFile.Create(
            "q 0.9 0.93 0.97 rg 30 100 180 660 re f Q\n" + Column(40, 700, "#Skills", "Excel", "#Languages", "English")
            + Column(250, 700, "#Work", text, text, "#Education", text)));

        Assert.Equal((SectionDesign.Open, SideColumn.Left), (column.Look.SectionDesign, column.Look.SideColumn));
        Assert.False(column.Look.NameHasBanner);
    }

    [Fact]
    public void Dates_on_the_left_can_end_at_the_same_place()
    {
        var layout = FindLayout(PdfFile.Create(
            Column(50, 700, "#Experience") + Column(100, 680, "2024") + Column(200, 680, "Nurse", "Example Hospital")
            + Column(60, 630, "2020 - 2023") + Column(200, 630, "Assistant", "Example Clinic")
            + Column(50, 580, "#Skills", Paragraph)));

        Assert.True(layout.Look.DatesOnLeft);
    }

    [Theory]
    [InlineData(50, 200, true)]
    [InlineData(400, 50, false)]
    public void Dates_beside_the_jobs_are_found(double dates, double jobs, bool isLeft)
    {
        var layout = FindLayout(PdfFile.Create(
            Column(50, 700, "#Experience") + Column(dates, 680, "2020 - 2024") + Column(jobs, 680, "Nurse", "Example Hospital")
            + Column(50, 620, "#Skills", Paragraph)));

        Assert.Equal(isLeft, layout.Look.DatesOnLeft);
    }

    [Fact]
    public void A_heading_on_two_lines_keeps_what_joins_them()
    {
        var layout = FindLayout(PdfFile.Create(
            PdfFile.Write("Achievements &", 50, 700, 14, "F2") + PdfFile.Write("Certifications", 50, 684, 14, "F2")
            + Column(50, 660, Paragraph, "#Skills", Paragraph)));

        Assert.Equal(["Achievements & Certifications", "Skills"], Titles(layout));
    }
}
