using System.Text;
using ResumeAgad.Core.Matching;
using static ResumeAgad.Tests.WordFile;

namespace ResumeAgad.Tests;

public sealed class WordExampleTests : IDisposable
{
    private const string Bold = "<w:b/>";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly string _path;

    public WordExampleTests()
    {
        Directory.CreateDirectory(_folder);
        _path = Path.Combine(_folder, "example.docx");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private ExampleResult ReadFile(byte[] bytes)
    {
        File.WriteAllBytes(_path, bytes);
        return ExampleFile.Read(_path);
    }

    private Example ReadExample(byte[] bytes) => Assert.IsType<ExampleResult.Read>(ReadFile(bytes)).Example;

    // The paragraph makes sure that there is enough text. It is last, so it does not move anything.
    private List<ExampleText> ReadTexts(string body, string page = Page, string styles = "", string numbering = "", string header = "") =>
        [.. ReadExample(WordFile.Create(body + Write(PdfFile.Paragraph), page, styles, numbering, header)).Pages
            .SelectMany(found => found.Rows).SelectMany(row => row.Texts).Where(text => text.Text != PdfFile.Paragraph)];

    private ExampleText ReadText(string body, string page = Page, string styles = "", string numbering = "") =>
        Assert.Single(ReadTexts(body, page, styles, numbering));

    private string Message(byte[] bytes) => Assert.IsType<ExampleResult.NotRead>(ReadFile(bytes)).Message;

    [Fact]
    public void Text_is_read_with_its_position_and_style()
    {
        var example = ReadExample(WordFile.Create(
            Write("SKILLS", textSettings: """<w:rFonts w:ascii="Georgia"/><w:b/><w:color w:val="1f3864"/><w:sz w:val="28"/>""")
            + Write(PdfFile.Paragraph)));

        var page = Assert.Single(example.Pages);
        Assert.Equal((612, 792, false), (page.Width, page.Height, example.HasMorePages));
        Assert.Equal(2, page.Rows.Count);

        var title = Assert.Single(page.Rows[0].Texts);
        Assert.Equal(("SKILLS", 14, "Georgia", true, "#1F3864"), (title.Text, title.Size, title.Font, title.IsBold, title.Color));
        Assert.Equal((72, "#FFFFFF", false, false), (title.X, title.Background, title.HasLine, title.HasBullet));
        Assert.InRange(title.Y, 72 + 10, 72 + 16);
        Assert.InRange(title.Width, 40, 75);

        var text = Assert.Single(page.Rows[1].Texts);
        Assert.Equal((10, "Times New Roman", false, "#000000"), (text.Size, text.Font, text.IsBold, text.Color));
    }

    [Fact]
    public void Styles_are_followed_to_the_ones_they_are_based_on()
    {
        const string styles =
            """
            <w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:asciiTheme="minorHAnsi"/><w:sz w:val="22"/></w:rPr></w:rPrDefault></w:docDefaults>
            <w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:rPr><w:color w:val="333333"/></w:rPr></w:style>
            <w:style w:type="paragraph" w:styleId="Heading"><w:basedOn w:val="Normal"/><w:rPr><w:rFonts w:asciiTheme="majorHAnsi"/><w:b/><w:caps/><w:sz w:val="28"/></w:rPr></w:style>
            <w:style w:type="paragraph" w:styleId="Heading1"><w:basedOn w:val="Heading"/><w:pPr><w:ind w:left="200"/></w:pPr><w:rPr><w:color w:val="1F3864"/></w:rPr></w:style>
            <w:style w:type="character" w:styleId="Strong"><w:rPr><w:b/></w:rPr></w:style>
            <w:style w:type="paragraph" w:styleId="Loop"><w:basedOn w:val="Loop"/><w:rPr><w:sz w:val="40"/></w:rPr></w:style>
            """;

        var texts = ReadTexts(
            Write("Skills", """<w:pStyle w:val="Heading1"/>""")
            + Write("Plain", """<w:pStyle w:val="Heading1"/>""", """<w:b w:val="0"/><w:sz w:val="24"/>""")
            + Write("Excel", textSettings: """<w:rStyle w:val="Strong"/>""")
            + Write("Word")
            + Write("Round", """<w:pStyle w:val="Loop"/>"""),
            styles: styles);

        Assert.Equal(
            [
                ("SKILLS", 82, 14, "Georgia", true, "#1F3864"),
                ("PLAIN", 82, 12, "Georgia", false, "#1F3864"),
                ("Excel", 72, 11, "Arial", true, "#333333"),
                ("Word", 72, 11, "Arial", false, "#333333"),
                ("Round", 72, 20, "Arial", false, "#000000"),
            ],
            texts.Select(text => (text.Text, text.X, text.Size, text.Font, text.IsBold, text.Color)));
    }

    [Fact]
    public void Long_text_goes_on_to_the_next_line()
    {
        var texts = ReadTexts(Write(PdfFile.Paragraph + " " + PdfFile.Paragraph, """<w:spacing w:line="360" w:lineRule="auto"/>"""));

        Assert.Equal(2, texts.Count);
        Assert.Equal(PdfFile.Paragraph + " " + PdfFile.Paragraph, string.Join(' ', texts.Select(text => text.Text)));
        Assert.All(texts, text => Assert.InRange(text.Right, 72, 541));
        Assert.Equal(10 * 1.15 * 1.5, texts[1].Y - texts[0].Y, 0.1);
    }

    [Theory]
    [InlineData("""<w:tabs><w:tab w:val="right" w:pos="9360"/></w:tabs>""", 540.0)]
    [InlineData("""<w:tabs><w:tab w:val="left" w:pos="7200"/></w:tabs>""", null)]
    public void A_tab_separates_a_job_from_its_dates(string settings, double? right)
    {
        var texts = ReadTexts($"<w:p><w:pPr>{settings}</w:pPr>{Run("Nurse")}<w:r><w:tab/></w:r>{Run("2020 – 2024")}</w:p>");

        Assert.Equal(["Nurse", "2020 – 2024"], texts.Select(text => text.Text));
        Assert.Equal(texts[0].Y, texts[1].Y);
        if (right is null)
            Assert.Equal(72 + 360, texts[1].X, 0.1);
        else
            Assert.Equal(right.Value, texts[1].Right, 0.1);
    }

    [Fact]
    public void A_tab_typed_in_the_text_is_a_tab() =>
        Assert.Equal(["Nurse", "2024"], ReadTexts(Write("Nurse\t2024")).Select(text => text.Text));

    [Fact]
    public void Text_can_be_in_the_center_or_on_the_right()
    {
        var texts = ReadTexts(Write("Alex Sample", """<w:jc w:val="center"/>""") + Write("2024", """<w:jc w:val="right"/>"""));

        Assert.Equal(306, texts[0].X + texts[0].Width / 2, 0.1);
        Assert.Equal(540, texts[1].Right, 0.1);
    }

    [Theory]
    [InlineData("""<w:pBdr><w:bottom w:val="single" w:sz="6" w:color="000000"/></w:pBdr>""", "", true)]
    [InlineData("", """<w:u w:val="single"/>""", true)]
    [InlineData("""<w:pBdr><w:bottom w:val="nil"/></w:pBdr>""", """<w:u w:val="none"/>""", false)]
    [InlineData("""<w:pBdr><w:bottom w:val="single" w:color="FFFFFF"/></w:pBdr>""", "", false)]
    [InlineData("""<w:pBdr><w:top w:val="single" w:color="000000"/></w:pBdr>""", "", false)]
    public void Lines_under_a_title_are_found(string settings, string textSettings, bool expected) =>
        Assert.Equal(expected, ReadText(Write("SKILLS", settings, textSettings)).HasLine);

    [Fact]
    public void Drawn_lines_under_a_title_are_found()
    {
        const string line = """<a:prstGeom prst="line"/><a:ln><a:solidFill><a:schemeClr val="tx1"/></a:solidFill></a:ln>""";
        const string older = """<w:r><w:pict><v:rect style="width:0;height:1.5pt" o:hr="t" fillcolor="#a0a0a0"/></w:pict></w:r>""";

        var texts = ReadTexts(
            $"<w:p>{Anchor(72, 88, 468, 0, Shape(look: line))}{Run("SKILLS")}</w:p>"
            + Write("Excel") + Write("EDUCATION") + $"<w:p>{older}</w:p>");

        Assert.Equal(["SKILLS", "EDUCATION"], texts.Where(text => text.HasLine).Select(text => text.Text));
    }

    [Fact]
    public void Text_on_a_colored_bar_has_both_colors()
    {
        const string bar = """<w:shd w:val="clear" w:fill="003366"/>""";

        var texts = ReadTexts(
            Write("SKILLS", bar) + Write("WORK", bar, """<w:color w:val="FFCC00"/>""")
            + Write("Word", textSettings: bar) + Write("Excel")
            + Table([468], "", [$"<w:tcPr>{bar}</w:tcPr>{Write("EDUCATION")}"]));

        Assert.Equal(
            [
                ("SKILLS", "#FFFFFF", "#003366"), ("WORK", "#FFCC00", "#003366"), ("Word", "#FFFFFF", "#003366"),
                ("Excel", "#000000", "#FFFFFF"), ("EDUCATION", "#FFFFFF", "#003366"),
            ],
            texts.Select(text => (text.Text, text.Color, text.Background)));
    }

    [Fact]
    public void Bullets_are_not_part_of_the_text()
    {
        const string numbering =
            """
            <w:abstractNum w:abstractNumId="5"><w:lvl w:ilvl="0"><w:numFmt w:val="bullet"/><w:lvlText w:val="&#xF0A7;"/><w:pPr><w:ind w:left="720" w:hanging="360"/></w:pPr></w:lvl></w:abstractNum>
            <w:abstractNum w:abstractNumId="6"><w:lvl w:ilvl="0"><w:numFmt w:val="decimal"/><w:lvlText w:val="%1."/></w:lvl></w:abstractNum>
            <w:num w:numId="1"><w:abstractNumId w:val="5"/></w:num><w:num w:numId="2"><w:abstractNumId w:val="6"/></w:num>
            """;
        const string styles =
            """<w:style w:type="paragraph" w:styleId="ListBullet"><w:pPr><w:numPr><w:numId w:val="1"/></w:numPr></w:pPr></w:style>""";

        var texts = ReadTexts(
            Write("Listed", """<w:numPr><w:ilvl w:val="0"/><w:numId w:val="1"/></w:numPr>""")
            + Write("From a style", """<w:pStyle w:val="ListBullet"/>""")
            + Write("Turned off", """<w:pStyle w:val="ListBullet"/><w:numPr><w:numId w:val="0"/></w:numPr>""")
            + $"""<w:p><w:pPr><w:ind w:left="360" w:hanging="360"/></w:pPr>{Run("•")}<w:r><w:tab/></w:r>{Run("Typed")}</w:p>"""
            + Write("Numbered", """<w:numPr><w:numId w:val="2"/></w:numPr>"""),
            styles: styles, numbering: numbering);

        Assert.Equal(
            [("Listed", true), ("From a style", true), ("Turned off", false), ("Typed", true), ("Numbered", false)],
            texts.Select(text => (text.Text, text.HasBullet)));
        Assert.Equal(108, texts[0].X, 0.1);
    }

    [Fact]
    public void Cells_of_a_table_are_placed_side_by_side()
    {
        var texts = ReadTexts(Table(
            [150, 318], "",
            [Write("Skills") + Write("Excel"), Write("Experience") + Write("Nurse") + Write("2020")],
            [Write("Languages"), Write("Education")]));

        ExampleText Find(string name) => Assert.Single(texts, text => text.Text == name);
        Assert.Equal(Find("Skills").Y, Find("Experience").Y);
        Assert.Equal(150, Find("Experience").X - Find("Skills").X, 0.1);
        Assert.Equal(Find("Languages").Y, Find("Education").Y);
        Assert.True(Find("Languages").Y > Find("2020").Y);
    }

    [Fact]
    public void Text_of_cells_that_touch_stays_apart()
    {
        const string noSpace = """<w:tblCellMar><w:left w:w="0" w:type="dxa"/><w:right w:w="0" w:type="dxa"/></w:tblCellMar>""";

        var texts = ReadTexts(Table([24, 100], noSpace, [Write("Tool"), Write("Level")]));

        Assert.Equal(["Tool", "Level"], texts.Select(text => text.Text));
    }

    [Fact]
    public void A_cell_that_continues_in_the_rows_below_does_not_move_them()
    {
        const string first = """<w:tcPr><w:vMerge w:val="restart"/></w:tcPr>""";
        const string more = "<w:tcPr><w:vMerge/></w:tcPr>";

        var texts = ReadTexts(
            Table(
                [150, 318], "",
                [first + string.Concat(Enumerable.Repeat(Write("Side"), 6)), Write("Experience")],
                [more + "<w:p/>", Write("Education")])
            + Write("After"));

        var rows = texts.Where(text => text.Text != "Side").ToDictionary(text => text.Text, text => text.Y);
        Assert.InRange(rows["Education"] - rows["Experience"], 5, 20);
        Assert.True(rows["After"] > texts.Last(text => text.Text == "Side").Y);
    }

    [Fact]
    public void Lines_of_a_table_are_found()
    {
        const string line = """<w:tcPr><w:tcBorders><w:bottom w:val="single" w:color="auto"/></w:tcBorders></w:tcPr>""";

        var texts = ReadTexts(Table([468], "", [line + Write("SKILLS")], [Write("Excel")]));

        Assert.Equal([("SKILLS", true), ("Excel", false)], texts.Select(text => (text.Text, text.HasLine)));
    }

    [Fact]
    public void Text_boxes_are_read_where_they_are_on_the_page()
    {
        const string fill = """<a:solidFill><a:schemeClr val="accent1"><a:lumMod val="50000"/></a:schemeClr></a:solidFill>""";

        var texts = ReadTexts(
            $"<w:p>{Anchor(20, 300, 150, 200, Shape(Write("CONTACT") + Write("Manila"), fill))}{Run("Alex Sample")}</w:p>");

        Assert.Equal(["Alex Sample", "CONTACT", "Manila"], texts.Select(text => text.Text));
        Assert.Equal(("#FFFFFF", "#203050"), (texts[1].Color, texts[1].Background));
        Assert.Equal(27.2, texts[1].X, 0.1);
        Assert.InRange(texts[1].Y, 300, 320);
    }

    [Fact]
    public void Text_goes_around_a_text_box()
    {
        var texts = ReadTexts(
            $"<w:p>{Anchor(60, 60, 150, 300, Shape(Write("CONTACT")), "<wp:wrapSquare/>")}{Run("Alex Sample")}</w:p>");

        // The last paragraph is beside the box too, which gives it less room.
        Assert.Equal("CONTACT", texts[0].Text);
        Assert.Equal("Alex Sample", texts[1].Text);
        Assert.All(texts.Skip(1), text => Assert.Equal(210, text.X, 0.1));
    }

    [Fact]
    public void Text_boxes_in_a_group_are_read()
    {
        static string At(int x, int y) => $"""<a:xfrm><a:off x="{x}" y="{y}"/><a:ext cx="100" cy="100"/></a:xfrm>""";
        var group =
            $"""
            <wpg:wgp><wpg:cNvGrpSpPr/><wpg:grpSpPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="1" cy="1"/><a:chOff x="1000" y="0"/><a:chExt cx="200" cy="200"/></a:xfrm></wpg:grpSpPr>
            {Shape(Write("Left"), At(1000, 0))}{Shape(Write("Right"), At(1100, 0))}</wpg:wgp>
            """;

        var texts = ReadTexts($"<w:p>{Anchor(100, 300, 400, 200, group)}</w:p>");

        Assert.Equal([("Left", 107.2), ("Right", 307.2)], texts.Select(text => (text.Text, Math.Round(text.X, 1))));
    }

    [Fact]
    public void Text_boxes_of_older_versions_are_read()
    {
        const string place = "position:absolute;margin-left:300pt;margin-top:1in;width:150pt;height:80pt;mso-position-horizontal-relative:page";

        var texts = ReadTexts(
            $"""<w:p><w:r><w:pict><v:shape style="{place}" fillcolor="#1f3864 [3204]"><v:textbox><w:txbxContent>{Write("CONTACT")}</w:txbxContent></v:textbox></v:shape></w:pict></w:r>{Run("Alex Sample")}</w:p>""");

        Assert.Equal(["Alex Sample", "CONTACT"], texts.Select(text => text.Text));
        Assert.Equal((307.2, "#1F3864"), (Math.Round(texts[1].X, 1), texts[1].Background));
        Assert.InRange(texts[1].Y, 144, 164);
    }

    [Fact]
    public void Headers_are_read()
    {
        const string page = """<w:headerReference w:type="default" r:id="rHeader"/>""" + Page;

        var texts = ReadTexts(
            Write("Summary"), page, header: string.Concat(Enumerable.Repeat(Write("Alex Sample", textSettings: """<w:sz w:val="48"/>"""), 2)));

        Assert.Equal(["Alex Sample", "Alex Sample", "Summary"], texts.Select(text => text.Text));
        Assert.InRange(texts[0].Y, 36, 72);

        // The header is taller than the margin, so the text starts lower.
        Assert.InRange(texts[2].Y, 95, 125);
    }

    [Fact]
    public void Columns_are_placed_side_by_side()
    {
        const string columns = Page + """<w:cols w:num="2" w:equalWidth="0"><w:col w:w="3000" w:space="360"/><w:col w:w="6000"/></w:cols>""";
        var texts = ReadTexts(
            Write("Alex Sample", $"<w:sectPr>{Page}</w:sectPr>")
            + Write("Skills") + """<w:p><w:r><w:br w:type="column"/></w:r></w:p>""" + Write("Experience"),
            """<w:type w:val="continuous"/>""" + columns);

        Assert.Equal((72, 240), (Math.Round(texts[1].X), Math.Round(texts[2].X)));
        Assert.True(texts[1].Y > texts[0].Y);
        Assert.InRange(texts[2].Y - texts[1].Y, 0, 15);
    }

    [Fact]
    public void Only_text_that_is_shown_is_read()
    {
        var texts = ReadTexts(
            $"""
            <w:p>{Run("Kept ")}<w:ins>{Run("added")}</w:ins><w:del><w:r><w:delText>deleted</w:delText></w:r></w:del>{Run("hidden", "<w:vanish/>")}</w:p>
            <w:p><w:hyperlink>{Run("alex@example.com")}</w:hyperlink><w:r><w:fldChar w:fldCharType="begin"/></w:r><w:r><w:instrText>HYPERLINK</w:instrText></w:r></w:p>
            <w:sdt><w:sdtContent>{Write("In a field")}</w:sdtContent></w:sdt>
            <w:p><w:sdt><w:sdtContent>{Run("In a line")}</w:sdtContent></w:sdt></w:p>
            """);

        Assert.Equal(["Kept added", "alex@example.com", "In a field", "In a line"], texts.Select(text => text.Text));
    }

    [Theory]
    [InlineData("720", "28")]
    [InlineData("720.0000000000001", "28.0")] // Google Docs
    [InlineData("36pt", "14pt")] // Strict Open XML
    public void Sizes_are_read_in_every_form(string left, string size)
    {
        var text = ReadText(Write("Skills", $"""<w:ind w:left="{left}"/>""", $"""<w:sz w:val="{size}"/>"""));

        Assert.Equal((108, 14), (Math.Round(text.X), text.Size));
    }

    [Theory]
    [InlineData(4, 4, false)]
    [InlineData(5, 4, true)]
    public void Only_the_first_four_pages_are_read(int pages, int expected, bool hasMore)
    {
        var example = ReadExample(WordFile.Create(
            string.Concat(Enumerable.Range(1, pages).Select(page => Write(PdfFile.Paragraph, page == 1 ? "" : "<w:pageBreakBefore/>")))));

        Assert.Equal((expected, hasMore), (example.Pages.Count, example.HasMorePages));
        Assert.All(example.Pages, page => Assert.Single(page.Rows));
    }

    [Fact]
    public void Text_that_does_not_fit_goes_on_to_the_next_page()
    {
        var example = ReadExample(WordFile.Create(string.Concat(Enumerable.Repeat(Write("Row"), 80))));

        Assert.Equal(2, example.Pages.Count);
        Assert.Equal(80, example.Pages.Sum(page => page.Rows.Count));
        Assert.All(example.Pages.SelectMany(page => page.Rows), row => Assert.InRange(row.Texts[0].Y, 72, 720));
    }

    [Fact]
    public void A_file_without_text_gets_a_message() =>
        Assert.Contains("almost no text", Message(WordFile.Create(Write("Alex Sample"))));

    [Fact]
    public void A_damaged_file_gets_a_message()
    {
        var whole = WordFile.Create(Write(PdfFile.Paragraph));

        Assert.Contains("damaged", Message(whole[..200]));
        Assert.Contains("damaged", Message(whole[..^30]));
        Assert.Contains("damaged", Message("PK"u8.ToArray()));
        Assert.Contains("damaged", Message(WordFile.Create("<w:p>")));
    }

    [Theory]
    [InlineData("WordDocument", "older Word file")]
    [InlineData("EncryptedPackage", "password")]
    [InlineData("Workbook", "not a PDF or a Word")]
    public void An_older_file_gets_a_message(string part, string expected) =>
        Assert.Contains(expected, Message(
            [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, .. new byte[600], .. Encoding.Unicode.GetBytes(part), .. new byte[600]]));

    [Fact]
    public void Reading_leaves_the_file_as_it_was_and_adds_no_other()
    {
        var bytes = WordFile.Create(Write(PdfFile.Paragraph));

        ReadExample(bytes);

        Assert.Equal([_path], Directory.GetFiles(_folder));
        Assert.Equal(bytes, File.ReadAllBytes(_path));
    }
}
