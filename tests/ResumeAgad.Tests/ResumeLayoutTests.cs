using System.Collections.Immutable;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.Tests;

public class ResumeLayoutTests
{
    // The margins and A4 page of the original look.
    private const double Left = 42;
    private const double PageWidth = 595.28;
    private const double Right = PageWidth - Left;

    private const string LongText =
        "Planned and ran email campaigns for the online store, then compared the results each week with the sales team to choose what to test next.";

    private static readonly SavedData Data = SampleData.Create();

    private static PageLayout LayOut(Resume resume) => ResumeLayout.Create(ResumeContent.From(Data, resume));

    private static PageLayout LayOut(params Section[] sections) =>
        ResumeLayout.Create(new ResumeContent(new Profile { Name = "Alex Sample" }, [.. sections]));

    private static Section Paragraph(string text) =>
        new() { Id = "about", Kind = SectionKind.Text, Title = "About", Text = text };

    private static Section Jobs(params Entry[] entries) =>
        new() { Id = "jobs", Kind = SectionKind.Experience, Title = "Experience", Entries = [.. entries] };

    private static Entry Job(string title, params string[] points) => new()
    {
        Id = title,
        Title = title,
        Organization = "Example Co.",
        Dates = "2024",
        Points = [.. points.Select((text, index) => new Point { Id = $"{title}-{index}", Text = text })],
    };

    private static IEnumerable<PlacedText> TextsOn(PageLayout layout) => layout.Pages.SelectMany(page => page.Texts);

    private static PlacedText Find(PageLayout layout, string text) => TextsOn(layout).Single(t => t.Text == text);

    private static int PageOf(PageLayout layout, string text) =>
        layout.Pages.FindIndex(page => page.Texts.Any(t => t.Text == text));

    /// <summary>The text of each line, from top to bottom.</summary>
    private static List<string> LinesOf(PageLayout layout) =>
        [.. layout.Pages.SelectMany(page => page.Texts
            .GroupBy(text => text.Y)
            .Select(line => string.Join(" ", line.Select(text => text.Text))))];

    private static void AssertInsideMargins(PageLayout layout, double margin = Left)
    {
        Assert.All(layout.Pages, page => Assert.All(page.Texts, text =>
        {
            Assert.InRange(text.X, margin - 0.01, page.Width - margin);
            Assert.InRange(text.X + text.Width, margin, page.Width - margin + 0.01);
            Assert.InRange(text.Y, margin, page.Height - margin);
        }));
    }

    private static PageLayout LayOut(ResumeLook look, params Section[] sections) =>
        ResumeLayout.Create(new ResumeContent(new Profile { Name = "Alex Sample" }, [.. sections]) { Look = look });

    // Enough jobs for several pages.
    private static Section ManyJobs => Jobs([.. Enumerable.Range(1, 40).Select(n => Job($"Job {n}", $"{n} {LongText}"))]);

    [Fact]
    public void Sample_resume_follows_the_template()
    {
        var layout = LayOut(Data.Resumes[0]);

        Assert.Single(layout.Pages);
        Assert.Equal(
            [
                "ALEX SAMPLE",
                "Digital Marketing Specialist",
                "Quezon City, Philippines • (02) 5550 0142 • alex.sample@example.com • alexsample.example.com",
                "SUMMARY",
                "Digital marketer with four years of experience running email and paid social campaigns for retail brands. Known for",
                "clear reporting and for testing ideas on a small budget before scaling them.",
                "EXPERIENCE",
                "Digital Marketing Associate Mar 2024 – Present",
                "Example Retail Co. Makati",
                "• Raised email click rate from 2.1% to 3.4% in six months by testing subject lines and send times.",
                "• Managed a monthly ad budget of ₱150,000 across Facebook and Instagram.",
                "• Built a weekly dashboard that replaced three separate manual reports.",
                "Marketing Assistant Jun 2022 – Feb 2024",
                "Example Foods Inc. Pasig",
                "• Wrote and scheduled 20 social media posts a month for two product lines.",
                "• Coordinated four in-store launches with the sales and design teams.",
                "PROJECTS",
                "Local Shop Online Launch | Shopify, Meta Ads Manager alexsample.example.com/shop",
                "• Set up an online store and a first ad campaign for a family bakery, which brought in 120 orders in its first month.",
                "SKILLS",
                "Marketing: Email campaigns, paid social, search engine optimization, A/B testing",
                "Tools: Google Analytics, Meta Ads Manager, Mailchimp, Excel, Canva",
                "Languages: English, Filipino",
                "EDUCATION",
                "Bachelor of Science in Business Administration, Marketing 2018 – 2022",
                "Example University Manila",
                "ACHIEVEMENTS & CERTIFICATIONS",
                "Example Analytics Certificate 2024",
            ],
            LinesOf(layout));
        AssertInsideMargins(layout);
    }

    [Fact]
    public void Name_is_centered_and_dates_end_at_the_right_margin()
    {
        var layout = LayOut(Data.Resumes[0]);
        var name = Find(layout, "ALEX SAMPLE");
        var dates = Find(layout, "Mar 2024 – Present");

        Assert.Equal(PageWidth / 2, name.X + name.Width / 2, precision: 2);
        Assert.Equal(Right, dates.X + dates.Width, precision: 2);
        Assert.Equal(Find(layout, "Digital Marketing Associate").Y, dates.Y);
    }

    [Fact]
    public void Each_section_title_has_a_line_under_it()
    {
        var page = LayOut(Data.Resumes[0]).Pages[0];

        Assert.Equal(6, page.Rules.Count);
        Assert.All(page.Rules, rule => Assert.Equal((Left, Right - Left), (rule.X, rule.Width)));
        Assert.True(page.Rules[0].Y > page.Texts.Single(text => text.Text == "SUMMARY").Y);
    }

    [Theory]
    [InlineData("alexsample.example.com", "https://alexsample.example.com", "alexsample.example.com")]
    [InlineData("http://example.com/work", "http://example.com/work", "example.com/work")]
    [InlineData("Available on request", null, "Available on request")]
    public void Web_addresses_become_links(string saved, string? address, string shown)
    {
        var layout = LayOut(Jobs(new Entry { Id = "p", Title = "Project", Link = saved }));

        Assert.Equal(address, Find(layout, shown).Style.Link);
    }

    [Fact]
    public void Link_is_kept_when_dates_and_location_fill_the_right_side()
    {
        var job = Job("Designer") with { Location = "Manila", Link = "example.com" };

        Assert.Equal(["Designer 2024", "Example Co. Manila", "example.com"], LinesOf(LayOut(Jobs(job)))[2..]);
    }

    [Fact]
    public void Empty_details_leave_no_blank_lines()
    {
        var job = new Entry { Id = "j", Title = "Designer", Points = [new Point { Id = "p", Text = " " }] };

        Assert.Equal(["ALEX SAMPLE", "EXPERIENCE", "Designer"], LinesOf(LayOut(Jobs(job))));
    }

    [Fact]
    public void Section_with_only_blank_entries_has_no_title()
    {
        var blank = new Entry { Id = "blank", Points = [new Point { Id = "point" }] };

        Assert.Equal(["ALEX SAMPLE"], LinesOf(LayOut(Jobs(blank), new Section { Id = "skills", Kind = SectionKind.Skills, Title = "Skills", Entries = [blank] })));
    }

    [Fact]
    public void Long_text_wraps_between_words_and_fills_each_line()
    {
        var text = string.Join(" ", Enumerable.Repeat(LongText, 5));
        var layout = LayOut(Paragraph(text));
        var lines = TextsOn(layout).Skip(2).ToList();

        Assert.True(lines.Count > 2);
        Assert.Equal(text, string.Join(" ", lines.Select(line => line.Text)));
        AssertInsideMargins(layout);
        Assert.All(lines.Zip(lines.Skip(1)), pair =>
        {
            var nextWord = " " + pair.Second.Text.Split(' ')[0];
            Assert.True(pair.First.X + pair.First.Width + ResumeFonts.Measure(nextWord, pair.First.Style) > Right);
        });
    }

    [Fact]
    public void Wrapped_point_lines_up_with_its_first_line()
    {
        var layout = LayOut(Jobs(Job("Designer", LongText)));
        var lines = TextsOn(layout).SkipWhile(text => text.Text != "•").Skip(1).ToList();

        Assert.Equal(2, lines.Count);
        Assert.Equal(lines[0].X, lines[1].X);
        Assert.True(lines[0].X > Find(layout, "•").X);
    }

    [Fact]
    public void Word_longer_than_a_line_is_split_without_losing_characters()
    {
        var word = string.Concat(Enumerable.Repeat("example-ñ-₱-", 30));
        var layout = LayOut(Paragraph(word));

        Assert.Equal(word, string.Concat(TextsOn(layout).Skip(2).Select(text => text.Text)));
        AssertInsideMargins(layout);
    }

    [Fact]
    public void Long_title_wraps_without_touching_the_date()
    {
        var layout = LayOut(Jobs(Job(LongText)));
        var date = Find(layout, "2024");
        var title = TextsOn(layout).Where(text => text.Style.Face == FontFace.Bold && text.Y >= date.Y).ToList();

        Assert.Equal(2, title.Count);
        Assert.All(title, line => Assert.True(line.X + line.Width < date.X));
    }

    [Fact]
    public void Long_text_on_the_right_moves_below()
    {
        var link = "example.com/" + new string('a', 200);
        var layout = LayOut(Jobs(new Entry { Id = "p", Title = "Project", Link = link }));

        Assert.Equal("Project", LinesOf(layout)[2]);
        Assert.Equal(link, string.Concat(LinesOf(layout).Skip(3)));
        AssertInsideMargins(layout);
    }

    [Theory]
    [InlineData("", "Quezon City, Philippines • (02) 5550 0142 • alex.sample@example.com • alexsample.example.com")]
    [InlineData(ProfileDetail.Location, "(02) 5550 0142 • alex.sample@example.com • alexsample.example.com")]
    [InlineData(ProfileDetail.Phone, "Quezon City, Philippines • alex.sample@example.com • alexsample.example.com")]
    [InlineData(ProfileDetail.Email, "Quezon City, Philippines • (02) 5550 0142 • alexsample.example.com")]
    public void Hiding_a_contact_detail_leaves_no_extra_dot(string hidden, string expected)
    {
        var lines = LinesOf(LayOut(new Resume { Id = "test" }.Hide("l2").Hide(hidden)));

        Assert.Equal(["ALEX SAMPLE", "Digital Marketing Specialist", expected, "SUMMARY"], lines.Take(4));
    }

    [Fact]
    public void Hiding_the_headline_or_every_contact_detail_leaves_no_gap()
    {
        var shown = new Resume { Id = "test" };
        var noHeadline = shown.Hide(ProfileDetail.Headline);
        var noContacts = shown
            .Hide(ProfileDetail.Location).Hide(ProfileDetail.Phone).Hide(ProfileDetail.Email).Hide("l1").Hide("l2");

        double LineAfterName(Resume resume) => TextsOn(LayOut(resume)).Select(text => text.Y).Distinct().ElementAt(1);

        Assert.True(LineAfterName(noHeadline) < LineAfterName(shown) + 2);
        Assert.Equal(["ALEX SAMPLE", "Digital Marketing Specialist", "SUMMARY"], LinesOf(LayOut(noContacts)).Take(3));
        Assert.Equal(["ALEX SAMPLE", "SUMMARY"], LinesOf(LayOut(noContacts.Hide(ProfileDetail.Headline))).Take(2));
    }

    [Fact]
    public void Wrapped_contact_details_have_no_loose_separators()
    {
        // Different lengths make the line break fall before, after and between the separators.
        for (var length = 1; length <= 80; length++)
        {
            var profile = Data.Profile with { Location = new string('a', length) };
            var layout = ResumeLayout.Create(new ResumeContent(profile, []));

            Assert.All(LinesOf(layout), line => Assert.Equal(line.Trim(' ', '•'), line));
            AssertInsideMargins(layout);
        }
    }

    [Fact]
    public void Long_resume_continues_on_the_next_page()
    {
        var jobs = Enumerable.Range(1, 30).Select(n => Job($"Job {n}", $"First point {n}", $"Second point {n}")).ToArray();
        var layout = LayOut(Jobs(jobs));

        Assert.True(layout.Pages.Count > 1);
        Assert.Equal(
            jobs.SelectMany(job => job.Points).Select(point => point.Text),
            TextsOn(layout).Select(text => text.Text).Where(text => text.Contains("point")));
        AssertInsideMargins(layout);
        Assert.All(layout.Pages.Skip(1), page => Assert.InRange(page.Texts[0].Y, Left, Left + 14));
    }

    [Fact]
    public void Headings_stay_with_the_text_below_them()
    {
        // Each extra line moves the headings further down, so some of these runs reach the bottom of the page.
        var moved = 0;
        for (var lines = 1; lines <= 60; lines++)
        {
            var filler = Enumerable.Range(1, lines).Select(n => new Entry { Id = $"s{n}", Text = $"Skill {n}" });
            var skills = new Section { Id = "skills", Kind = SectionKind.Skills, Title = "Skills", Entries = [.. filler] };
            var layout = LayOut(skills, Jobs(Job("Designer", LongText, "Second point")));

            var page = PageOf(layout, "EXPERIENCE");
            Assert.Equal(page, PageOf(layout, "Designer"));
            Assert.Equal(page, PageOf(layout, "Example Co."));
            Assert.Equal(page, PageOf(layout, "•"));
            AssertInsideMargins(layout);

            if (page == 1 && PageOf(layout, $"Skill {lines}") == 0)
                moved++;
        }

        Assert.True(moved > 1);
    }

    [Fact]
    public void Point_longer_than_a_page_is_split_across_pages()
    {
        var text = string.Join(" ", Enumerable.Repeat(LongText, 60));
        var layout = LayOut(Jobs(Job("Designer", text)));

        Assert.True(layout.Pages.Count > 1);
        Assert.Equal(text, string.Join(" ", TextsOn(layout).SkipWhile(t => t.Text != "•").Skip(1).Select(t => t.Text)));
        AssertInsideMargins(layout);
    }

    [Fact]
    public void Invisible_characters_are_left_out_of_the_text_and_the_links()
    {
        var profile = new Profile
        {
            Phone = "\u202A(02) 5550 0142\u202C",
            Email = "alex@example.com\u200B",
            Links = [new ProfileLink { Id = "l1", Url = "\u200Eexample.com" }],
        };

        var layout = ResumeLayout.Create(new ResumeContent(profile, []));

        Assert.Equal(["(02) 5550 0142 • alex@example.com • example.com"], LinesOf(layout));
        Assert.Equal(
            ["mailto:alex@example.com", "https://example.com"],
            TextsOn(layout).Select(text => text.Style.Link).OfType<string>());
    }

    [Fact]
    public void Each_part_of_the_look_is_used()
    {
        var resume = Data.Resumes[0];
        var original = LayOut(resume);
        PageLayout With(ResumeLook look) => LayOut(resume with { Look = look });

        Assert.All(TextsOn(With(new() { Font = ResumeFont.Sans })), text => Assert.Equal(ResumeFont.Sans, text.Style.Font));
        Assert.Equal(12, Find(With(new() { TextSize = 12 }), "Mar 2024 – Present").Style.Size);
        Assert.True(TextsOn(With(new() { TextSize = 12 })).First().Style.Size > TextsOn(original).First().Style.Size);

        double LastLine(LineSpacing spacing) => TextsOn(With(new() { LineSpacing = spacing })).Last().Y;
        Assert.True(LastLine(LineSpacing.Tight) < LastLine(LineSpacing.Normal));
        Assert.True(LastLine(LineSpacing.Normal) < With(new() { LineSpacing = LineSpacing.Roomy }).Pages.Sum(page => page.Texts[^1].Y));

        Assert.Equal(32, With(new() { Margins = Margins.Narrow }).Pages[0].Rules[0].X);
        Assert.Equal(56, With(new() { Margins = Margins.Wide }).Pages[0].Rules[0].X);
    }

    [Fact]
    public void Paper_size_changes_the_page_and_where_the_right_side_ends()
    {
        var page = LayOut(Data.Resumes[0] with { Look = new() { PaperSize = PaperSize.Letter } }).Pages[0];
        var dates = page.Texts.Single(text => text.Text == "Mar 2024 – Present");

        Assert.Equal((612, 792), (page.Width, page.Height));
        Assert.Equal(612 - Left, dates.X + dates.Width, precision: 2);
        Assert.Equal(612 / 2, page.Texts[0].X + page.Texts[0].Width / 2, precision: 2);
        Assert.All(page.Rules, rule => Assert.Equal(612 - 2 * Left, rule.Width));
    }

    [Fact]
    public void Name_headline_and_contact_details_can_be_on_the_left()
    {
        var profile = Data.Profile with { Location = new string('a', 80) };
        var layout = ResumeLayout.Create(new ResumeContent(profile, []) { Look = new() { NamePosition = TextPosition.Left } });

        // The contact details take two lines here, and neither has a loose dot.
        var lines = TextsOn(layout).GroupBy(text => text.Y).ToList();
        Assert.Equal(4, lines.Count);
        Assert.All(lines, line => Assert.Equal(Left, line.First().X));
        Assert.All(LinesOf(layout), line => Assert.Equal(line.Trim(' ', '•'), line));
    }

    [Fact]
    public void Section_titles_can_be_centered_with_their_line_across_the_page()
    {
        var layout = LayOut(new ResumeLook { TitlePosition = TextPosition.Centered }, Paragraph(LongText));
        var title = Find(layout, "ABOUT");

        Assert.Equal(PageWidth / 2, title.X + title.Width / 2, precision: 2);
        Assert.Equal((Left, Right - Left), (layout.Pages[0].Rules[0].X, layout.Pages[0].Rules[0].Width));
        Assert.Equal(Left, TextsOn(layout).Last().X);
    }

    [Theory]
    [InlineData(true, true, "ALEX SAMPLE", "ABOUT")]
    [InlineData(false, true, "Alex Sample", "ABOUT")]
    [InlineData(true, false, "ALEX SAMPLE", "About")]
    public void Name_and_section_titles_can_be_as_typed(bool name, bool titles, string expectedName, string expectedTitle)
    {
        var layout = LayOut(new ResumeLook { NameInCapitals = name, TitlesInCapitals = titles }, Paragraph("Text"));

        Assert.Equal([expectedName, expectedTitle, "Text"], LinesOf(layout));
    }

    [Fact]
    public void Section_titles_without_a_line_take_less_space()
    {
        var layout = LayOut(new ResumeLook { TitlesHaveLines = false }, Paragraph("Text"));

        Assert.All(layout.Pages, page => Assert.Empty(page.Rules));
        Assert.True(Find(layout, "Text").Y < Find(LayOut(Paragraph("Text")), "Text").Y);
    }

    [Theory]
    [InlineData("2024", "Manila", "Example Co. Manila", "Designer 2024")]
    [InlineData("2024", "", "Example Co. 2024", "Designer")]
    [InlineData("", "Manila", "Example Co. Manila", "Designer")]
    [InlineData("", "", "Example Co.", "Designer")]
    public void The_employer_can_come_first_with_its_location(string dates, string location, string first, string second)
    {
        var job = Job("Designer") with { Dates = dates, Location = location };
        var layout = LayOut(new ResumeLook { OrganizationFirst = true }, Jobs(job));

        Assert.Equal([first, second], LinesOf(layout)[2..]);
        Assert.Equal((FontFace.Bold, FontFace.Italic), (Find(layout, "Example Co.").Style.Face, Find(layout, "Designer").Style.Face));
    }

    [Theory]
    [InlineData(SectionKind.Experience, "Example Co.")]
    [InlineData(SectionKind.Education, "Example Co.")]
    [InlineData(SectionKind.Custom, "Example Co.")]
    [InlineData(SectionKind.Certificates, "First aid")]
    public void Certificates_keep_their_name_first(SectionKind kind, string expected)
    {
        var section = Jobs(Job("First aid")) with { Kind = kind };

        Assert.Equal(expected, TextsOn(LayOut(new ResumeLook { OrganizationFirst = true }, section)).ElementAt(2).Text);
    }

    [Fact]
    public void An_entry_without_an_employer_keeps_its_title_first()
    {
        var job = Job("Designer") with { Organization = " ", Location = "Manila" };

        Assert.Equal(["Designer 2024", "Manila"], LinesOf(LayOut(new ResumeLook { OrganizationFirst = true }, Jobs(job)))[2..]);
    }

    [Fact]
    public void Heading_color_is_used_for_section_titles_their_lines_and_links_only()
    {
        var resume = Data.Resumes[0];
        var page = LayOut(resume with { Look = new() { HeadingColor = HeadingColor.Maroon } }).Pages[0];

        const string maroon = "#7a1f35";
        Assert.All(page.Rules, rule => Assert.Equal(maroon, rule.Color));
        Assert.Equal(
            ["alex.sample@example.com", "alexsample.example.com", "SUMMARY", "EXPERIENCE", "PROJECTS", "alexsample.example.com/shop", "SKILLS", "EDUCATION", "ACHIEVEMENTS & CERTIFICATIONS"],
            page.Texts.Where(text => text.Style.Color == maroon).Select(text => text.Text));
    }

    [Theory]
    [MemberData(nameof(Looks.Rows), MemberType = typeof(Looks))]
    public void Every_color_is_easy_to_read_on_what_is_behind_it(int row)
    {
        AssertReadable(LayOut(Data.Resumes[0] with { Look = Looks.All[row] }));
    }

    [Fact]
    public void Every_heading_color_is_easy_to_read_in_every_design()
    {
        foreach (var color in Enum.GetValues<HeadingColor>())
        foreach (var design in Enum.GetValues<SectionDesign>())
            AssertReadable(LayOut(Data.Resumes[0] with { Look = new() { HeadingColor = color, SectionDesign = design, NameHasBanner = true } }));
    }

    [Theory]
    [InlineData("#ffd400")]
    [InlineData("#808080")]
    [InlineData("#42a8c0")]
    [InlineData("not a color")]
    public void Any_color_of_an_example_is_easy_to_read(string color)
    {
        var colors = new ExampleColors { Heading = HexColor.IsValid(color) ? HexColor.DarkenForWhite(color) : color, Banner = color, Band = color, Side = color };
        foreach (var design in Enum.GetValues<SectionDesign>())
        {
            AssertReadable(LayOut(Data.Resumes[0] with
            {
                Look = Looks.ColoredColumns with { ExampleColors = colors, SectionDesign = design, NameHasBanner = true },
            }));
        }
    }

    [Fact]
    public void The_color_behind_the_side_column_fills_every_page()
    {
        var look = Looks.ColoredColumns;
        var layout = LayOutWith(look);
        var width = layout.Pages[0].Rules[0].Width;

        Assert.True(layout.Pages.Count > 1);
        Assert.All(layout.Pages, page => Assert.Equal(new PlacedRule(0, 0, width, page.Height, "#23395b"), page.Rules[0]));
        Assert.All(layout.Pages.SelectMany(page => page.Texts), text => Assert.Equal(text.X < width, text.Style.Color == HexColor.White));

        // Below a name across the page, it starts under the name.
        var below = LayOutWith(look with { ContactBesideName = false }).Pages;
        Assert.True(below[0].Rules[0].Y > below[0].Texts[0].Y);
        Assert.Equal(0, below[1].Rules[0].Y);

        static PageLayout LayOutWith(ResumeLook look) => ResumeLayout.Create(
            new ResumeContent(new Profile { Name = "Alex Sample", Email = "alex@example.com" }, [ManyJobs, Paragraph("More")])
            {
                Look = look,
                SideIds = ["about"],
            });
    }

    [Fact]
    public void A_name_beside_a_colored_column_has_space_in_its_frame()
    {
        var layout = LayOut(Data.Resumes[0] with { Look = Looks.ColoredColumns with { SectionDesign = SectionDesign.Bands } });
        var frame = layout.Pages[0].Rules.First(rule => rule.Width < 1);
        var name = Find(layout, "ALEX SAMPLE");

        Assert.True(name.X > frame.X + 5);
        Assert.True(name.Y - name.Style.Size > frame.Y + 5);
    }

    private static void AssertReadable(PageLayout layout) => Assert.All(layout.Pages, page => Assert.All(page.Texts, text =>
    {
        var behind = page.Rules.LastOrDefault(rule => rule.X <= text.X && rule.X + rule.Width > text.X && rule.Y < text.Y && rule.Y + rule.Thickness > text.Y);
        Assert.True(Contrast(text.Style.Color, behind?.Color ?? "#ffffff") >= 4.5);
    }));

    // The contrast ratio from the Web Content Accessibility Guidelines.
    private static double Contrast(string color, string other)
    {
        var lights = new[] { LightOf(color), LightOf(other) }.Order().ToList();
        return (lights[1] + 0.05) / (lights[0] + 0.05);
    }

    private static double LightOf(string color)
    {
        double Light(int start)
        {
            var share = Convert.ToInt32(color.Substring(start, 2), 16) / 255.0;
            return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Light(1) + 0.7152 * Light(3) + 0.0722 * Light(5);
    }

    [Theory]
    [MemberData(nameof(Looks.Rows), MemberType = typeof(Looks))]
    public void Lines_and_pages_break_inside_the_margins_with_every_look(int row)
    {
        var look = Looks.All[row];
        var margin = ResumeLayout.MarginOf(look);
        var word = new string('w', 300);
        var layout = LayOut(look, ManyJobs, Paragraph(word));

        AssertInsideMargins(layout, margin);
        Assert.True(layout.Pages.Count > 1);

        // Nothing is lost or put in another order.
        Assert.Equal(
            string.Concat(Enumerable.Range(1, 40).Select(n =>
                (look, look.OrganizationFirst) switch
                {
                    ({ DatesOnLeft: true }, true) => $"2024Example Co.Job {n}",
                    ({ DatesOnLeft: true }, false) => $"2024Job {n}Example Co.",
                    (_, true) => $"Example Co.2024Job {n}",
                    _ => $"Job {n}2024Example Co.",
                } + $"•{n} {LongText}")).Replace(" ", ""),
            string.Concat(TextsOn(layout).Skip(2).Select(text => text.Text)).Replace(" ", "")
                .Replace((look.TitlesInCapitals ? "ABOUT" : "About") + word, ""));

        // A line breaks only when the next word does not fit.
        var inset = look.SectionDesign == SectionDesign.Open ? 0 : look.TextSize * 1.4;
        var right = layout.Pages[0].Width - margin - inset;
        var pointStart = TextsOn(layout).SkipWhile(text => text.Text != "•").ElementAt(1).X;
        var lines = TextsOn(layout).Where(text => Math.Abs(text.X - pointStart) < 0.01).ToList();
        Assert.All(lines.Zip(lines.Skip(1)).Where(pair => !pair.First.Text.EndsWith("next.")), pair =>
        {
            var nextWord = " " + pair.Second.Text.Split(' ')[0];
            Assert.True(pair.First.X + pair.First.Width + ResumeFonts.Measure(nextWord, pair.First.Style) > right);
        });

        // Each job stays with the first line of its point.
        Assert.All(layout.Pages, page => Assert.Equal(
            page.Texts.Count(text => text.Text.StartsWith("Job ")), page.Texts.Count(text => text.Text == "•")));
    }

    private static readonly ResumeContent Everything = ResumeContent.From(Data, new Resume { Id = "all" });

    // Rectangles that are thicker than a line and have a color of the look.
    private static List<PlacedRule> Bars(Page page) => [.. page.Rules.Where(rule => rule.Thickness > 5 && rule.Width > 5)];

    [Fact]
    public void Bands_are_behind_the_titles_in_one_frame()
    {
        var look = new ResumeLook { SectionDesign = SectionDesign.Bands, TextSize = 9.5 };
        var page = ResumeLayout.Create(Everything with { Look = look }).Pages[0];
        var bars = Bars(page);

        // One for the contact details, and one for each section.
        Assert.Equal(1 + Everything.Sections.Count, bars.Count);
        Assert.All(bars, bar => Assert.Equal((Left, Right - Left), (bar.X, bar.Width)));
        Assert.All(Everything.Sections.Zip(bars.Skip(1)), pair =>
        {
            var title = page.Texts.Single(text => text.Text == pair.First.Title.ToUpperInvariant());
            Assert.InRange(title.Y, pair.Second.Y, pair.Second.Y + pair.Second.Thickness);
        });

        var sides = page.Rules.Where(rule => rule.Width < 1).ToList();
        Assert.Equal(2, sides.Count);
        Assert.All(page.Texts, text => Assert.InRange(text.Y, sides[0].Y, sides[0].Y + sides[0].Thickness));
        AssertInsideMargins(new PageLayout([page]));
    }

    [Fact]
    public void Each_section_has_a_box_that_closes_on_every_page()
    {
        var layout = LayOut(new ResumeLook { SectionDesign = SectionDesign.Boxes }, Paragraph(LongText), ManyJobs);

        Assert.True(layout.Pages.Count > 1);
        Assert.Equal(4, layout.Pages[0].Rules.Count(rule => rule.Width < 1));
        Assert.All(layout.Pages.Skip(1), page => Assert.Equal(2, page.Rules.Count(rule => rule.Width < 1)));
        Assert.All(layout.Pages, page =>
        {
            var sides = page.Rules.Where(rule => rule.Width < 1).ToList();
            Assert.All(page.Texts.Where(text => text.Text != "ALEX SAMPLE"), text =>
                Assert.Contains(sides, side => text.Y > side.Y + 5 && text.Y < side.Y + side.Thickness));
            Assert.All(sides, side => Assert.InRange(side.Y + side.Thickness, 0, page.Height - Left + 0.01));
        });
    }

    [Theory]
    [InlineData(SectionDesign.Open, 0)]
    [InlineData(SectionDesign.Bands, 1)]
    [InlineData(SectionDesign.Boxes, 1)]
    public void A_section_without_a_title_goes_on_with_the_one_above(SectionDesign design, int frames)
    {
        var layout = LayOut(new ResumeLook { SectionDesign = design }, Jobs(Job("Nurse")), Paragraph("More") with { Title = " " });

        Assert.Equal(["ALEX SAMPLE", "EXPERIENCE", "Nurse 2024", "Example Co.", "More"], LinesOf(layout));
        Assert.Equal(2 * frames, layout.Pages[0].Rules.Count(rule => rule.Width < 1));
    }

    [Fact]
    public void Dates_on_the_left_are_read_first_and_are_beside_the_job()
    {
        var job = Job("Designer", LongText) with { Dates = "August 2022 - October 2025, and then again in 2026", Location = "Manila" };
        var layout = LayOut(new ResumeLook { DatesOnLeft = true }, Jobs(job, Job("Nurse")), Paragraph(LongText));
        var texts = TextsOn(layout).Skip(2).ToList();

        Assert.True(texts.IndexOf(Find(layout, "Designer")) > 1);
        Assert.Equal(job.Dates, string.Join(" ", texts.TakeWhile(text => text.Text != "Designer").Select(text => text.Text)));
        Assert.All(texts.TakeWhile(text => text.Text != "Designer"), date => Assert.Equal(Left, date.X));
        Assert.Contains("| Manila", texts.Select(text => text.Text));
        Assert.Equal(Find(layout, "Designer").X, Find(layout, "Nurse").X);
        Assert.Equal(Find(layout, "Nurse").Y, Find(layout, "2024").Y);

        // Text without dates uses the whole width.
        Assert.Equal(Left, texts[^1].X);
        AssertInsideMargins(layout);
    }

    [Fact]
    public void An_entry_with_only_dates_on_the_left_keeps_its_height()
    {
        var blank = new Entry { Id = "blank", Dates = "2020" };
        var layout = LayOut(new ResumeLook { DatesOnLeft = true }, Jobs(blank, Job("Nurse")));

        Assert.True(Find(layout, "2024").Y - Find(layout, "2020").Y > 10);
    }

    [Theory]
    [InlineData(SideColumn.Left)]
    [InlineData(SideColumn.Right)]
    public void Two_columns_are_beside_each_other_and_read_one_after_the_other(SideColumn side)
    {
        foreach (var design in Enum.GetValues<SectionDesign>())
        {
            var content = Everything with { Look = new() { SideColumn = side, SectionDesign = design }, SideIds = ["skills", "education"] };
            var layout = ResumeLayout.Create(content);
            var titles = TextsOn(layout).Where(text => content.Sections.Exists(section => section.Title.ToUpperInvariant() == text.Text)).ToList();

            Assert.Equal(["SUMMARY", "EXPERIENCE", "PROJECTS", "ACHIEVEMENTS & CERTIFICATIONS", "EDUCATION", "SKILLS"], titles.Select(title => title.Text));
            Assert.Equal(side == SideColumn.Left, titles[0].X > titles[^1].X);
            Assert.Equal(titles[0].Y, titles[4].Y);
            AssertInsideMargins(layout);

            // No text of one column reaches into the other.
            var page = layout.Pages[0];
            var first = page.Texts.IndexOf(titles[4]);
            var (main, narrow) = (page.Texts.Take(first).SkipWhile(text => text != titles[0]).ToList(), page.Texts.Skip(first).ToList());
            var (left, right) = side == SideColumn.Left ? (narrow, main) : (main, narrow);
            Assert.True(left.Max(text => text.X + text.Width) < right.Min(text => text.X));
        }
    }

    [Fact]
    public void Each_column_goes_on_to_the_next_page_by_itself()
    {
        var look = new ResumeLook { SideColumn = SideColumn.Right, SectionDesign = SectionDesign.Bands };
        var layout = ResumeLayout.Create(new ResumeContent(new Profile { Name = "Alex Sample" }, [ManyJobs, Paragraph("Beside")])
        {
            Look = look, SideIds = ["about"],
        });

        Assert.True(layout.Pages.Count > 2);
        Assert.Equal(0, PageOf(layout, "Beside"));
        Assert.Equal(Enumerable.Range(1, 40).Select(n => $"Job {n}"), TextsOn(layout).Select(text => text.Text).Where(text => text.StartsWith("Job ")));
        AssertInsideMargins(layout);

        // Both frames end together on the first page.
        Assert.Single(layout.Pages[0].Rules.Where(rule => rule.Width < 1).Skip(2).Select(rule => Math.Round(rule.Y + rule.Thickness, 3)).Distinct());
    }

    [Fact]
    public void A_column_with_nothing_in_it_leaves_one_column()
    {
        var one = ResumeLayout.Create(Everything);

        foreach (var ids in new[] { ImmutableHashSet<string>.Empty, [.. Everything.Sections.Select(section => section.Id)] })
        {
            var layout = ResumeLayout.Create(Everything with { Look = new() { SideColumn = SideColumn.Left }, SideIds = ids });
            Assert.Equal(LinesOf(one), LinesOf(layout));
        }
    }

    [Fact]
    public void Contact_details_can_be_beside_the_name()
    {
        var layout = ResumeLayout.Create(Everything with { Look = Looks.BoxedColumns });
        var texts = TextsOn(layout).Select(text => text.Text).ToList();

        Assert.Equal(
            ["Alex Sample", "Digital Marketing Specialist", "Quezon City, Philippines", "(02) 5550 0142", "alex.sample@example.com"],
            texts.Take(5).Select(text => text == "ALEX SAMPLE" ? "Alex Sample" : text));
        Assert.True(Find(layout, "(02) 5550 0142").X > layout.Pages[0].Width / 2);

        var bars = Bars(layout.Pages[0]).Take(2).ToList();
        Assert.Equal((bars[0].Y, bars[0].Thickness), (bars[1].Y, bars[1].Thickness));
        AssertInsideMargins(layout);

        // Someone without a name keeps the usual lines.
        var unnamed = ResumeLayout.Create(new ResumeContent(Data.Profile with { Name = "", Headline = "" }, []) { Look = Looks.BoxedColumns });
        Assert.Contains("(02) 5550 0142 •", LinesOf(unnamed)[0]);
    }

    [Fact]
    public void The_name_can_be_large_and_not_bold()
    {
        var name = LayOut(new ResumeLook { NameIsLarge = true, NameInBold = false }, Paragraph("Text")).Pages[0].Texts[0];

        Assert.Equal((FontFace.Regular, 10.5 * 2.7), (name.Style.Face, name.Style.Size));
    }

    [Fact]
    public void A_tighter_look_takes_fewer_pages()
    {
        var pages = new[] { Looks.Tightest, new(), Looks.Roomiest }.Select(look => LayOut(look, ManyJobs).Pages.Count).ToList();

        Assert.True(pages[0] < pages[1]);
        Assert.True(pages[1] < pages[2]);
    }

    [Theory]
    [InlineData(0, 9.5)]
    [InlineData(500, 12)]
    [InlineData(11, 11)]
    public void Text_sizes_stay_readable(double size, double expected) =>
        Assert.Equal(expected, new ResumeLook { TextSize = size }.TextSize);
}
