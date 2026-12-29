using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using ResumeAgad.Core.Matching;
using static ResumeAgad.Tests.PdfFile;

namespace ResumeAgad.Tests;

public sealed class ExampleFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly string _path;

    public ExampleFileTests()
    {
        Directory.CreateDirectory(_folder);
        _path = Path.Combine(_folder, "example.pdf");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private ExampleResult ReadFile(byte[] bytes)
    {
        File.WriteAllBytes(_path, bytes);
        return ExampleFile.Read(_path);
    }

    private Example ReadExample(byte[] bytes) => Assert.IsType<ExampleResult.Read>(ReadFile(bytes)).Example;

    // The paragraph is far from everything else, so it does not change what is found.
    private List<ExampleText> ReadTexts(string content) =>
        [.. ReadExample(PdfFile.Create(Write(Paragraph, 50, 100) + content)).Pages[0].Rows
            .SelectMany(row => row.Texts).Where(text => text.Text != Paragraph)];

    private string Message(byte[] bytes) => Assert.IsType<ExampleResult.NotRead>(ReadFile(bytes)).Message;

    [Theory]
    [MemberData(nameof(Looks.Rows), MemberType = typeof(Looks))]
    public void Text_is_read_with_its_position_and_style(int row)
    {
        var data = SampleData.Create();
        var layout = ResumeLayout.Create(ResumeContent.From(data, data.Resumes[0]) with { Look = Looks.All[row] });

        var example = ReadExample(ResumePdf.Create(layout, "Alex Sample"));

        Assert.Equal(layout.Pages.Count, example.Pages.Count);
        foreach (var (page, examplePage) in layout.Pages.Zip(example.Pages))
        {
            Assert.Equal(page.Width, examplePage.Width, 0.5);
            Assert.Equal(page.Height, examplePage.Height, 0.5);

            var found = examplePage.Rows.SelectMany(line => line.Texts).ToList();
            if (Looks.All[row] is not { SectionDesign: SectionDesign.Open, SideColumn: SideColumn.None, NameHasBanner: false })
            {
                // Frames have more lines than the ones under titles, and columns have texts in the same row.
                Assert.All(page.Texts.Where(text => text.Style.Face == FontFace.Bold), text =>
                    Assert.Contains(found, other => other.Text.Contains(text.Text) && Math.Abs(other.Y - text.Y) < 0.5));
                continue;
            }

            foreach (var title in page.Texts.Where(text => page.Rules.Any(rule => IsUnder(rule, text))))
            {
                var heading = Assert.Single(found, text => text.Text == title.Text && text.HasLine);
                Assert.Equal(title.X, heading.X, 0.1);
                Assert.Equal(title.Y, heading.Y, 0.5);
                Assert.Equal(title.Width, heading.Width, 0.5);
                Assert.Equal(title.Style.Size, heading.Size, 0.1);
                Assert.Equal(title.Style.Color, heading.Color, ignoreCase: true);
                Assert.Equal(title.Style.Face == FontFace.Bold, heading.IsBold);

                // The file has a tag before this name, as in ABCDEF+LiberationSans-Bold.
                Assert.StartsWith($"Liberation{title.Style.Font}", heading.Font);
            }

            Assert.Equal(page.Rules.Count, found.Count(text => text.HasLine));
        }
    }

    private static bool IsUnder(PlacedRule rule, PlacedText text) =>
        rule.Y > text.Y && rule.Y < text.Y + text.Style.Size && text.X < rule.X + rule.Width;

    [Fact]
    public void A_wide_gap_separates_texts_in_a_row()
    {
        var example = ReadExample(PdfFile.Create(
            Write(Paragraph, 50, 100) + Write("2020 - 2024", 480, 700) + Write("Staff", 50, 700) + Write("Nurse", 77, 700)));

        Assert.Equal(["Staff Nurse", "2020 - 2024"], example.Pages[0].Rows[0].Texts.Select(text => text.Text));
        Assert.Equal(2, example.Pages[0].Rows.Count);
    }

    [Theory]
    [InlineData("4 Tc", "WORK EXPERIENCE")]
    [InlineData("0 Tc", "WORK EXPERIENCE")]
    public void Extra_space_between_letters_does_not_split_words(string steps, string text) =>
        Assert.Equal(text, Assert.Single(ReadTexts(Write(text, 50, 700, 14, "F2", steps))).Text);

    [Fact]
    public void Text_made_bold_by_drawing_it_twice_is_read_once()
    {
        var text = Assert.Single(ReadTexts(Write("Hill Skills", 50, 700) + Write("Hill Skills", 50.4, 700)));

        Assert.Equal("Hill Skills", text.Text);
        Assert.True(text.IsBold);
    }

    [Fact]
    public void Text_is_bold_only_when_all_of_it_is()
    {
        var texts = ReadTexts(
            Write("Skills", 50, 700, 11, "F2") + Write("Tools:", 50, 650, 11, "F2") + Write("Excel", 82, 650));

        Assert.Equal([("Skills", true), ("Tools: Excel", false)], texts.Select(text => (text.Text, text.IsBold)));
    }

    [Theory]
    [InlineData("50 695 m 560 695 l S", true)] // a drawn line
    [InlineData("50 695 510 -1 re f", true)] // a thin box
    [InlineData("[1 3] 0 d 50 695 m 560 695 l S", true)] // a dotted line
    [InlineData("50 695 250 -1 re 302 695 250 -1 re f", true)] // a line in two parts
    [InlineData("50 695 m 90 695 l S", true)] // as long as the title
    [InlineData("120 704 m 560 704 l S", true)] // beside the title
    [InlineData("", false)]
    [InlineData("50 670 m 560 670 l S", false)] // too far down
    [InlineData("50 720 m 560 720 l S", false)] // above
    [InlineData("50 695 m 50 400 l S", false)] // upright
    [InlineData("300 704 m 560 704 l S", false)] // in the next column
    [InlineData("300 695 m 560 695 l S", false)] // under the next column
    [InlineData("1 G 50 695 m 560 695 l S", false)] // white on white
    public void Lines_under_or_beside_a_title_are_found(string line, bool expected) =>
        Assert.Equal(expected, Assert.Single(ReadTexts(line + "\n" + Write("SKILLS", 50, 700, 14, "F2", "0 g"))).HasLine);

    [Fact]
    public void Text_on_a_colored_bar_has_both_colors()
    {
        var texts = ReadTexts(
            "0 0.2 0.4 rg 40 690 500 24 re f\n" + Write("SKILLS", 50, 700, 14, "F2", "1 g")
            + Write("Excel", 50, 650, 11, "F1", "0.2 g"));

        Assert.Equal(
            [("#FFFFFF", "#003366"), ("#333333", "#FFFFFF")],
            texts.Select(text => (text.Color, text.Background)));
    }

    [Fact]
    public void A_frame_around_the_page_does_not_color_it()
    {
        var text = Assert.Single(ReadTexts("10 10 580 780 re 12 12 576 776 re f*\n" + Write("Skills", 50, 700)));

        Assert.Equal("#FFFFFF", text.Background);
    }

    [Fact]
    public void Typed_bullets_are_not_part_of_the_text()
    {
        var texts = ReadTexts(
            Write("\\225", 50, 700) + Write("First", 65, 700) + Write("- Second", 50, 680)
            + Write("\\225", 300, 680) + Write("Next column", 315, 680)
            + Write("Manila \\225 0900 000 0000", 50, 650) + Write("2019", 50, 630) + Write("-", 95, 630) + Write("2020", 120, 630));

        Assert.Equal(["First", "Second", "Next column"], texts.Where(text => text.HasBullet).Select(text => text.Text));
        Assert.Contains(texts, text => text.Text == "Manila • 0900 000 0000");
    }

    [Fact]
    public void Drawn_bullets_are_found_in_every_column()
    {
        var texts = ReadTexts(
            "55 702 3 3 re f 305 702 3 3 re f 50 648 11 11 re f\n"
            + Write("First", 65, 700) + Write("Second", 315, 700) + Write("After an icon", 65, 650) + Write("Plain", 65, 600));

        Assert.Equal(["First", "Second"], texts.Where(text => text.HasBullet).Select(text => text.Text));
    }

    [Fact]
    public void A_turned_page_is_read_upright()
    {
        var page = ReadExample(PdfFile.Create("0 1 -1 0 600 0 cm\n" + Write(Paragraph, 50, 500, 14), "/Rotate 90")).Pages[0];

        var text = Assert.Single(Assert.Single(page.Rows).Texts);
        Assert.Equal((800, 600), (page.Width, page.Height));
        Assert.Equal((50, 100, 14), (Math.Round(text.X), Math.Round(text.Y), Math.Round(text.Size)));
    }

    [Theory]
    [InlineData(4, 4, false)]
    [InlineData(5, 4, true)]
    public void Only_the_first_four_pages_are_read(int pages, int expected, bool hasMore)
    {
        var example = ReadExample(PdfFile.Create(Write(Paragraph, 50, 700), pages: pages));

        Assert.Equal((expected, hasMore), (example.Pages.Count, example.HasMorePages));
    }

    [Fact]
    public void A_scan_gets_a_message()
    {
        Assert.Contains("scan", Message(PdfFile.Create("0.9 g 0 0 600 800 re f")));

        // Text that a scanning app puts over the picture to make it searchable is invisible.
        Assert.Contains("scan", Message(PdfFile.Create(Write(Paragraph, 50, 700, steps: "3 Tr"))));
    }

    [Fact]
    public void A_damaged_file_gets_a_message()
    {
        var whole = PdfFile.Create(Write(Paragraph, 50, 700));

        Assert.Contains("damaged", Message(whole[..200]));
        Assert.Contains("damaged", Message("%PDF-1.7"u8.ToArray()));
        Assert.Contains("damaged", Message([]));
    }

    [Fact]
    public void A_file_of_another_kind_gets_a_message() =>
        Assert.Contains("not a PDF", Message("Alex Sample, content writer"u8.ToArray()));

    [Fact]
    public void A_file_with_a_password_gets_a_message()
    {
        var key = string.Concat(Enumerable.Repeat("41", 32));
        var locked = PdfFile.Create(
            Write(Paragraph, 50, 700),
            trailer: $"/Encrypt << /Filter /Standard /V 1 /R 2 /P -4 /O <{key}> /U <{key}> >> /ID [<00> <00>]");

        Assert.Contains("password", Message(locked));
    }

    [Fact]
    public void A_file_that_is_too_large_gets_a_message()
    {
        using (var file = File.Create(_path))
            file.SetLength(ExampleFile.LargestSize + 1L);

        Assert.Contains("20 MB", Assert.IsType<ExampleResult.NotRead>(ExampleFile.Read(_path)).Message);
    }

    [Fact]
    public void Reading_leaves_the_file_as_it_was_and_adds_no_other()
    {
        var bytes = PdfFile.Create(Write(Paragraph, 50, 700));

        ReadExample(bytes);

        Assert.Equal([_path], Directory.GetFiles(_folder));
        Assert.Equal(bytes, File.ReadAllBytes(_path));
    }

    [Fact]
    public void A_file_that_is_open_in_another_program_can_be_read()
    {
        File.WriteAllBytes(_path, PdfFile.Create(Write(Paragraph, 50, 700)));
        using var other = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

        Assert.IsType<ExampleResult.Read>(ExampleFile.Read(_path));
    }
}
