using System.Text.Json;
using System.Text.RegularExpressions;
using ResumeAgad.Core;
using ResumeAgad.Core.Matching;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.Tests;

/// <summary>Making a resume that follows an example.</summary>
public sealed class MatchedResumeTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly DataStore _store;
    private readonly EditSession _session;

    public MatchedResumeTests()
    {
        _store = new DataStore(_folder);
        _session = new EditSession(_store, SampleData.Create());
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static LayoutMatch Match(params MatchedSection[] sections) => new([.. sections], Looks.Roomiest);

    private Resume Make(LayoutMatch match, string name = "", string? copyOf = null)
    {
        _session.AddResume(match, name, copyOf);
        return _session.Data.LastUsedResume;
    }

    private ResumeContent Shown(Resume resume) => ResumeContent.From(_session.Data, resume);

    private string ShownBy(string id) => JsonSerializer.Serialize(Shown(_session.Data.FindResume(id)!));

    private void FillIn(string sectionId) =>
        _session.ChangeSection(sectionId, section => section.AddEntry(new Entry { Id = $"{sectionId} entry", Title = "Added later" }));

    [Fact]
    public void It_has_the_titles_order_and_look_of_the_example_and_nothing_else()
    {
        var made = Make(Match(new("Abilities", "skills"), new("", "summary"), new("Work History", "experience")), " Bank teller ");
        var content = Shown(made);

        Assert.Equal("Bank teller", made.Name);
        Assert.Equal(["skills", "summary", "experience"], content.Sections.Select(section => section.Id));
        Assert.Equal(["Abilities", "", "Work History"], content.Sections.Select(section => section.Title));
        Assert.Equal(Looks.Roomiest, content.Look);
        Assert.Equal(["j1", "j2", "j3"], content.Sections[2].Entries.Select(entry => entry.Id));
        Assert.Equal(SampleData.Create().Sections, _session.Data.Sections, (before, now) => before.Title == now.Title);
    }

    [Fact]
    public void The_preview_shows_what_is_made()
    {
        var match = Match(new("Abilities", "skills"), new("Languages", null), new("Jobs", "experience"), new("Again", "skills"));

        foreach (var copyOf in new[] { null, "r2" })
        {
            var preview = match.ContentFrom(_session.Data, copyOf);
            Assert.Equivalent(preview, Shown(Make(match, copyOf: copyOf)), strict: true);
        }
    }

    [Fact]
    public void Headings_that_are_left_out_or_repeated_are_not_made()
    {
        var made = Make(Match(
            new("Skills", "skills"), new("Tools", "skills"), new("Projects", "projects") { IsUsed = false }, new("Hobbies", null) { IsUsed = false }));

        Assert.Equal(["Skills"], Shown(made).Sections.Select(section => section.Title));
        Assert.Equal(SampleData.Create().Sections.Count, _session.Data.Sections.Count);
    }

    [Fact]
    public void It_can_start_with_the_choices_of_another_resume()
    {
        _session.ChangeResume("r1", resume => (resume with { Headline = "Only here", JobPosting = "A posting" })
            .Show("j3").Hide("j1").Hide("skills").Hide(ProfileDetail.Phone)
            .Reword("summary", "My own words")
            .ReorderItems("experience", "j3", "j2", "j1"));

        var made = Make(Match(new("Skills", "skills"), new("Jobs", "experience"), new("About me", "summary")), copyOf: "r1");
        var content = Shown(made);

        // The example decides which sections show, and the other resume decides what is in them.
        Assert.Equal(["Skills", "Jobs", "About me"], content.Sections.Select(section => section.Title));
        Assert.Equal(["j3", "j2"], content.Sections[1].Entries.Select(entry => entry.Id));
        Assert.Equal("My own words", content.Sections[2].Text);
        Assert.Equal(("Only here", ""), (content.Profile.Headline, content.Profile.Phone));
        Assert.Equal(Looks.Roomiest, content.Look);
        Assert.Equal("", made.JobPosting);
    }

    [Fact]
    public void A_title_that_is_the_same_as_the_saved_one_is_not_a_rewording()
    {
        var saved = _session.Data.Sections.Find(section => section.Id == "skills")!;
        _session.ChangeResume("r1", resume => RewordableText.TitleOf(saved).Reword(resume, "Strengths"));

        var made = Make(Match(new(saved.Title, "skills"), new("Languages", null)), copyOf: "r1");

        Assert.Empty(made.SectionTitles);
    }

    [Fact]
    public void Headings_without_a_section_add_one_and_the_other_resumes_never_change()
    {
        var before = _session.Data;
        var others = (ShownBy("r1"), ShownBy("r2"));

        var made = Make(Match(new("Languages", null), new("Skills", "skills"), new("Interests", null)));

        var added = _session.Data.Sections.Skip(before.Sections.Count).ToList();
        Assert.Equal(before.Sections, _session.Data.Sections.Take(before.Sections.Count));
        Assert.Equal(["Languages", "Interests"], added.Select(section => section.Title));
        Assert.All(added, section => Assert.Equal((SectionKind.Custom, true, "", 0), (section.Kind, section.IsOn, section.Text, section.Entries.Count)));

        FillIn(added[0].Id);

        Assert.Equal(["Languages", "Skills"], Shown(made).Sections.Select(section => section.Title));
        Assert.Equal(others, (ShownBy("r1"), ShownBy("r2")));

        // The others can still show it.
        _session.ChangeResume("r1", resume => resume.Show(added[0].Id));
        Assert.Contains("Added later", ShownBy("r1"));
    }

    [Fact]
    public void It_has_the_columns_of_the_example()
    {
        var match = Match(new("Jobs", "experience"), new("Skills", "skills"), new("Studies", "education") { IsInSide = true }, new("Languages", null) { IsInSide = true })
            with { Look = Looks.BoxedColumns };

        var made = Make(match);
        FillIn(_session.Data.Sections[^1].Id);

        Assert.Equivalent(new[] { "education", _session.Data.Sections[^1].Id }, Shown(made).SideIds, strict: true);

        // With one column, the sections go where they usually do if the user adds the other one.
        var one = Make(match with { Look = new ResumeLook() });
        Assert.Empty(one.InSideColumn);
        Assert.Contains("skills", Shown(one).SideIds);
    }

    [Fact]
    public void Each_new_section_has_its_own_id()
    {
        Make(Match(new("Languages", null), new("Interests", null)));
        Make(Match(new("Languages", null), new("Interests", null)));

        Assert.Distinct(_session.Data.Sections.Select(section => section.Id));
    }

    [Fact]
    public void A_section_that_is_off_is_turned_on_only_for_this_resume()
    {
        _session.ChangeSection("projects", section => section with { IsOn = false });
        var others = (ShownBy("r1"), ShownBy("r2"));

        var made = Make(Match(new MatchedSection("Projects", "projects")));

        Assert.True(_session.Data.Sections.Find(section => section.Id == "projects")!.IsOn);
        Assert.Equal(["projects"], Shown(made).Sections.Select(section => section.Id));
        Assert.Equal(others, (ShownBy("r1"), ShownBy("r2")));
    }

    [Fact]
    public void It_can_be_edited_without_changing_the_others()
    {
        var made = Make(Match(new("Skills", "skills"), new("Jobs", "experience")));
        var others = (ShownBy("r1"), ShownBy("r2"));

        _session.ChangeResume(made.Id, resume => resume.Show("projects").Hide("j1"));
        _session.ChangeResume(made.Id, resume => resume.MoveTo("projects", "skills", _session.Data));
        _session.ChangeResume(made.Id, resume => resume with { Look = new ResumeLook() });

        var content = Shown(_session.Data.LastUsedResume);
        Assert.Equal(["projects", "skills", "experience"], content.Sections.Select(section => section.Id));
        Assert.Equal(["j2", "j3"], content.Sections[2].Entries.Select(entry => entry.Id));
        Assert.Equal(new ResumeLook(), content.Look);
        Assert.Equal(others, (ShownBy("r1"), ShownBy("r2")));
    }

    [Theory]
    [InlineData("r1")]
    [InlineData("r2")]
    public void Making_it_is_undone_and_redone_in_one_step(string open)
    {
        _session.ChangeSection("projects", section => section with { IsOn = false });
        _session.OpenResume(open);
        var before = _session.Data;
        Make(Match(new("Languages", null), new("Projects", "projects")));
        var after = _session.Data;

        _session.Undo();

        // The same resume is open again, even though making one also changed what the others hide.
        Assert.Same(before, _session.Data);

        _session.Redo();
        Assert.Equal(after.Sections, _session.Data.Sections);
        Assert.Equal(after.Resumes, _session.Data.Resumes);
    }

    [Fact]
    public void Someone_without_information_gets_the_layout_to_fill_in()
    {
        var session = new EditSession(null, StartingData.Create());
        session.AddResume(Match(new("Languages", null), new("Studies", "education")));
        var made = session.Data.LastUsedResume;

        Assert.Empty(ResumeContent.From(session.Data, made).Sections);
        Assert.Equal(["Languages", "Studies"], ResumeContent.WithHidden(session.Data, made).Sections.Take(2).Select(section => section.Title));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Only_the_headings_of_the_example_are_saved(bool isWord)
    {
        string[] headings = ["Work History", "Education", "Languages"];
        string[] others =
        [
            "Robin Private", "robin.private@example.com", "Harbor Clerk", "Example Harbor Company", "Jan 2019 - Mar 2021",
            "Counted 4,310 crates each week for the harbor office", "Bachelor of Science in Shipping", "Example Sea College", "Tagalog and Spanish",
        ];
        string[] lines =
        [
            others[0], others[1], $"#{headings[0]}", others[2], others[3], others[4], others[5],
            $"#{headings[1]}", others[6], others[7], $"#{headings[2]}", others[8],
        ];
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "Robin Private resume");
        File.WriteAllBytes(path, isWord ? CreateWord(lines) : CreatePdf(lines));

        var example = Assert.IsType<ExampleResult.Read>(ExampleFile.Read(path)).Example;
        var found = Assert.IsType<LayoutResult.Found>(LayoutFinder.Find(example)).Layout;
        Make(LayoutMatch.From(found, _session.Data));
        Assert.True(_session.TrySave());

        // A random ID can have a year of the example in it.
        var saved = Regex.Replace(File.ReadAllText(_store.FilePath), "[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", "");
        Assert.All(headings, heading => Assert.Contains($"\"{heading}\"", saved));
        Assert.All(
            others.SelectMany(text => text.Split(' ')).Append("Robin").Where(IsOnlyInExample),
            word => Assert.DoesNotContain(word, saved, StringComparison.OrdinalIgnoreCase));

        // The made-up person's own information shares some words with the example.
        static bool IsOnlyInExample(string word) =>
            word.Length > 3 && !JsonSerializer.Serialize(SampleData.Create()).Contains(word, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] CreateWord(string[] lines) => WordFile.Create(string.Concat(lines.Select(line => line[0] == '#'
        ? WordFile.Write(line[1..], """<w:spacing w:before="200"/>""", """<w:b/><w:sz w:val="28"/>""")
        : WordFile.Write(line))));

    private static byte[] CreatePdf(string[] lines) => PdfFile.Create(string.Concat(lines.Select((line, index) => line[0] == '#'
        ? PdfFile.Write(line[1..], 50, 760 - index * 20, 14, "F2")
        : PdfFile.Write(line, 50, 760 - index * 20))));
}
