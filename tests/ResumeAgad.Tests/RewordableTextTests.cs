using System.Text.Json;
using ResumeAgad.Core;

namespace ResumeAgad.Tests;

public class RewordableTextTests
{
    private static readonly SavedData Data = SampleData.Create();
    private static readonly Resume Saved = new() { Id = "test" };

    // Everything that can be reworded, with where the resume shows it.
    private static readonly Dictionary<string, (Func<SavedData, RewordableText> Find, Func<ResumeContent, string> Shown)> Texts = new()
    {
        ["headline"] = (data => RewordableText.HeadlineOf(data.Profile), content => content.Profile.Headline),
        ["section title"] = (data => RewordableText.TitleOf(SectionIn(data.Sections, "experience")), content => SectionIn(content.Sections, "experience").Title),
        ["summary"] = (data => RewordableText.TextOf(SectionIn(data.Sections, "summary")), content => SectionIn(content.Sections, "summary").Text),
        ["point"] = (data => RewordableText.TextOf(FirstJob(data.Sections).Points[0]), content => FirstJob(content.Sections).Points[0].Text),
        ["skills"] = (data => RewordableText.SkillsOf(FirstSkills(data.Sections)), content => FirstSkills(content.Sections).Text),
    };

    public static TheoryData<string> Names => [.. Texts.Keys];

    private static Section SectionIn(IEnumerable<Section> sections, string id) => sections.Single(section => section.Id == id);

    private static Entry FirstJob(IEnumerable<Section> sections) => SectionIn(sections, "experience").Entries[0];

    private static Entry FirstSkills(IEnumerable<Section> sections) => SectionIn(sections, "skills").Entries[0];

    // The same information after every text in it was edited in My information.
    private static SavedData Edited() => Data with
    {
        Profile = Data.Profile with { Headline = "Edited" },
        Sections = [.. Data.Sections.Select(section => section with
        {
            Title = "Edited",
            Text = section.Text == "" ? "" : "Edited",
            Entries = [.. section.Entries.Select(entry => entry with
            {
                Text = entry.Text == "" ? "" : "Edited",
                Points = [.. entry.Points.Select(point => point with { Text = "Edited" })],
            })],
        })],
    };

    [Theory]
    [MemberData(nameof(Names))]
    public void Text_can_be_reworded_and_go_back(string name)
    {
        var (find, shown) = Texts[name];
        var text = find(Data);
        Assert.False(text.IsRewordedIn(Saved));
        Assert.Equal(text.Saved, shown(ResumeContent.From(Data, Saved)));

        var reworded = text.Reword(Saved, "New wording");
        Assert.True(text.IsRewordedIn(reworded));
        Assert.Equal("New wording", text.In(reworded));
        Assert.Equal("New wording", shown(ResumeContent.From(Data, reworded)));

        var back = text.UseSaved(reworded);
        Assert.False(text.IsRewordedIn(back));
        Assert.Equal(text.Saved, shown(ResumeContent.From(Data, back)));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Editing_the_saved_text_changes_the_resume_only_where_it_has_no_wording_of_its_own(string name)
    {
        var (find, shown) = Texts[name];
        var reworded = find(Data).Reword(Saved, "New wording");
        var edited = Edited();

        Assert.Equal("Edited", shown(ResumeContent.From(edited, Saved)));
        Assert.Equal("New wording", shown(ResumeContent.From(edited, reworded)));
        Assert.Equal("Edited", shown(ResumeContent.From(edited, find(edited).UseSaved(reworded))));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Typing_the_saved_wording_again_goes_back_to_it(string name)
    {
        var text = Texts[name].Find(Data);

        var typedBack = text.Reword(text.Reword(Saved, "New wording"), text.Saved);

        Assert.False(text.IsRewordedIn(typedBack));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Text_can_be_left_blank_in_one_resume(string name)
    {
        var text = Texts[name].Find(Data);

        var blank = text.Reword(Saved, "");

        Assert.True(text.IsRewordedIn(blank));
        Assert.Equal("", text.In(blank));
    }

    [Fact]
    public void Rewording_everything_keeps_the_facts()
    {
        var resume = Texts.Values.Aggregate(Saved, (resume, text) => text.Find(Data).Reword(resume, "New wording"));

        var content = ResumeContent.From(Data, resume);

        Assert.Equal(Data.Profile with { Headline = "New wording" }, content.Profile);
        Assert.Equal(Facts(Data.Sections), Facts(content.Sections));

        static IEnumerable<string> Facts(IEnumerable<Section> sections) => sections.SelectMany(section => section.Entries)
            .Select(entry => JsonSerializer.Serialize(entry with { Text = "", Points = [] }));
    }

    [Fact]
    public void With_saved_wording_keeps_every_other_choice()
    {
        var choices = Saved.Hide("j2").MoveTo("skills", "summary", Data);
        var resume = Texts.Values.Aggregate(choices, (resume, text) => text.Find(Data).Reword(resume, "New wording"));

        Assert.Equivalent(choices, resume.WithSavedWording(), strict: true);
    }
}
