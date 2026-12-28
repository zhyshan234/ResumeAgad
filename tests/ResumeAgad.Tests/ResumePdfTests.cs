using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace ResumeAgad.Tests;

public class ResumePdfTests
{
    private static readonly SavedData Data = SampleData.Create();

    private static ResumeContent Sample => ResumeContent.From(Data, Data.Resumes[0]);

    // Every section twice, which takes two pages.
    private static ResumeContent LongSample => Sample with { Sections = [.. Sample.Sections, .. Sample.Sections] };

    private static PdfDocument Open(PageLayout layout) => PdfDocument.Open(ResumePdf.Create(layout, "Alex Sample"));

    // Spaces are left out because each PDF reader decides for itself where one word ends and the next begins.
    private static string WithoutSpaces(string text) => text.Replace(" ", "");

    private static string TextOf(Core.Layout.Page page) =>
        WithoutSpaces(string.Concat(page.Texts.Select(text => text.Text)));

    private static List<Letter> LettersOn(UglyToad.PdfPig.Content.Page page) =>
        [.. page.Letters.Where(letter => !string.IsNullOrWhiteSpace(letter.Value))];

    [Fact]
    public void Every_page_reads_the_same_as_the_layout()
    {
        var layout = ResumeLayout.Create(LongSample);

        using var pdf = Open(layout);

        Assert.Equal(2, pdf.NumberOfPages);
        Assert.Equal(layout.Pages.Select(TextOf), pdf.GetPages().Select(page => WithoutSpaces(page.Text)));
    }

    [Fact]
    public void Hidden_items_are_not_in_the_pdf()
    {
        var resume = new Resume { Id = "test" };

        string PdfText(Resume shown)
        {
            using var pdf = Open(ResumeLayout.Create(ResumeContent.From(Data, shown)));
            return WithoutSpaces(string.Concat(pdf.GetPages().Select(page => page.Text)));
        }

        foreach (var (id, text) in new[]
        {
            (ProfileDetail.Headline, "Digital Marketing Specialist"), (ProfileDetail.Location, "Quezon City, Philippines"),
            (ProfileDetail.Phone, "(02) 5550 0142"), (ProfileDetail.Email, "alex.sample@example.com"),
            ("l2", "notes.alexsample"), ("projects", "PROJECTS"), ("j2", "Example Foods"), ("j1d", "Wrote product stories"),
        })
        {
            Assert.Contains(WithoutSpaces(text), PdfText(resume));
            Assert.DoesNotContain(WithoutSpaces(text), PdfText(resume.Hide(id)));
        }
    }

    [Fact]
    public void The_job_posting_is_not_in_the_pdf()
    {
        var resume = Data.Resumes[0] with { JobPosting = "Zookeeper wanted\n\nFeed the zebras" };
        var layout = ResumeLayout.Create(ResumeContent.From(Data, resume));

        using var pdf = Open(layout);
        using var without = Open(ResumeLayout.Create(ResumeContent.From(Data, resume with { JobPosting = "" })));

        var text = string.Concat(pdf.GetPages().Select(page => page.Text));
        Assert.Equal(string.Concat(without.GetPages().Select(page => page.Text)), text);
        Assert.DoesNotContain("zookeeper", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("zebras", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(Looks.Rows), MemberType = typeof(Looks))]
    public void Every_line_starts_and_ends_where_the_layout_puts_it(int row)
    {
        var layout = ResumeLayout.Create(LongSample with { Look = Looks.All[row] });

        using var pdf = Open(layout);

        Assert.Equal(layout.Pages.Count, pdf.NumberOfPages);
        foreach (var (page, pdfPage) in layout.Pages.Zip(pdf.GetPages()))
        {
            Assert.Equal(page.Width, pdfPage.Width, 0.5);
            Assert.Equal(page.Height, pdfPage.Height, 0.5);
            var letters = new Queue<Letter>(LettersOn(pdfPage));
            foreach (var text in page.Texts)
            {
                var line = WithoutSpaces(text.Text).Select(_ => letters.Dequeue()).ToList();

                // A PDF measures up from the bottom of the page.
                Assert.All(line, letter => Assert.Equal(pdfPage.Height - text.Y, letter.StartBaseLine.Y, 0.1));
                Assert.Equal(text.X, line[0].StartBaseLine.X, 0.1);

                // PDF letter widths are rounded, which adds up to a fraction of a point over a long line.
                Assert.Equal(text.X + text.Width, line[^1].EndBaseLine.X, 0.5);

                Assert.Equal(WithoutSpaces(text.Text), string.Concat(line.Select(letter => letter.Value)));
                Assert.All(line, letter => Assert.Contains($"Liberation{text.Style.Font}", letter.FontName));
            }

            Assert.Empty(letters);
        }
    }

    [Theory]
    [MemberData(nameof(Looks.Rows), MemberType = typeof(Looks))]
    public void The_preview_and_the_pdf_have_lines_in_the_same_places(int row)
    {
        var layout = ResumeLayout.Create(LongSample with { Look = Looks.All[row] });

        using var pdf = Open(layout);

        foreach (var (page, pdfPage) in layout.Pages.Zip(pdf.GetPages()))
        {
            var lines = pdfPage.Paths.Select(path => path.GetBoundingRectangle()!.Value).ToList();
            Assert.Equal(page.Rules.Count, lines.Count);
            Assert.All(page.Rules.Zip(lines), pair =>
            {
                Assert.Equal(pair.First.X, pair.Second.Left, 0.1);
                Assert.Equal(pair.First.X + pair.First.Width, pair.Second.Right, 0.1);
                Assert.Equal(pdfPage.Height - pair.First.Y, pair.Second.Top, 0.1);
            });
        }
    }

    [Fact]
    public void Peso_signs_and_accented_letters_can_be_read_back()
    {
        const string text = "Señor Peña of Parañaque raised ₱150,000";
        var section = new Section { Id = "about", Kind = SectionKind.Text, Title = "About", Text = text };
        var profile = new Profile { Name = "Niña Sample" };

        using var pdf = Open(ResumeLayout.Create(new ResumeContent(profile, [section])));

        Assert.Equal(WithoutSpaces("NIÑA SAMPLE" + "ABOUT" + text), WithoutSpaces(pdf.GetPage(1).Text));
    }

    // The page size is rounded to whole points, less than 0.2 mm from the exact size.
    [Theory]
    [InlineData(PaperSize.A4, 210, 297)]
    [InlineData(PaperSize.Letter, 215.9, 279.4)]
    public void Pages_have_the_chosen_paper_size(PaperSize size, double millimetersWide, double millimetersHigh)
    {
        using var pdf = Open(ResumeLayout.Create(LongSample with { Look = new() { PaperSize = size } }));

        Assert.All(pdf.GetPages(), page =>
        {
            Assert.Equal(millimetersWide, page.Width / 72 * 25.4, 0.2);
            Assert.Equal(millimetersHigh, page.Height / 72 * 25.4, 0.2);
        });
    }

    [Fact]
    public void Links_open_their_address()
    {
        using var pdf = Open(ResumeLayout.Create(Sample));

        Assert.Equal(
            ["mailto:alex.sample@example.com", "https://alexsample.example.com", "https://alexsample.example.com/shop"],
            pdf.GetPage(1).GetHyperlinks().Select(link => link.Uri));
    }

    [Fact]
    public void The_title_is_saved_in_the_file()
    {
        using var pdf = Open(ResumeLayout.Create(Sample));

        Assert.Equal("Alex Sample", pdf.Information.Title);
    }

    [Theory]
    [InlineData("Alex Sample", "Content writer", "Alex Sample - Content writer")]
    [InlineData("Alex Sample", "Nurse/Caregiver: Manila?", "Alex Sample - Nurse Caregiver Manila")]
    [InlineData("Alex Sample Jr.", "", "Alex Sample Jr")]
    [InlineData("", " ", "Resume")]
    [InlineData("Alex Sample", " ", "Alex Sample")]
    [InlineData("", "Content writer", "Content writer")]
    [InlineData("Alex Sample", "Nurse, St. Luke's", "Alex Sample - Nurse, St. Luke's")]
    [InlineData("Alex Sample", "<a|b>\t\"c\"\\d*", "Alex Sample - a b c d")]
    [InlineData("Alex Sample", "Con", "Alex Sample - Con")]
    [InlineData("", "Con", "Resume - Con")]
    [InlineData("", "nul.v2", "Resume - nul.v2")]
    [InlineData("", "LPT1", "Resume - LPT1")]
    [InlineData("", "Console operator", "Console operator")]
    public void Suggested_file_names_work_on_Windows(string personName, string resumeName, string expected)
    {
        Assert.Equal(expected, ResumePdf.SuggestFileName(personName, resumeName));
    }

    [Fact]
    public void Long_suggested_file_names_are_cut_short()
    {
        var name = ResumePdf.SuggestFileName("Alex Sample", new string('a', 300));

        Assert.StartsWith("Alex Sample - aaa", name);
        Assert.Equal(120, name.Length);
    }

    [Fact]
    public void Cutting_a_file_name_short_does_not_split_a_character()
    {
        var name = ResumePdf.SuggestFileName("", new string('a', 119) + "🎓 and more");

        Assert.Equal(new string('a', 119), name);
    }
}
