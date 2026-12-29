using ResumeAgad.Core;
using ResumeAgad.Core.Matching;

namespace ResumeAgad.Tests;

public class LayoutMatchTests
{
    private static readonly SavedData Data = SampleData.Create();

    private static LayoutMatch Match(SavedData data, params (string Title, ExampleTopic Topic)[] sections) => LayoutMatch.From(
        new ExampleLayout([.. sections.Select(section => new ExampleSection(section.Title, section.Topic))], new ResumeLook(), 11, HasTwoColumns: false),
        data);

    private static IEnumerable<string?> Ids(LayoutMatch match) => match.Sections.Select(section => section.SectionId);

    private static LayoutMatch Change(LayoutMatch match, int index, Func<MatchedSection, MatchedSection> change) =>
        match with { Sections = match.Sections.SetItem(index, change(match.Sections[index])) };

    [Fact]
    public void Headings_are_filled_with_the_saved_section_about_the_same_thing()
    {
        var match = Match(
            Data,
            ("", ExampleTopic.Summary),
            ("Work History", ExampleTopic.Experience),
            ("Awards", ExampleTopic.Certificates),
            ("Languages", ExampleTopic.Languages),
            ("Side Quests", ExampleTopic.Other));

        Assert.Equal(["summary", "experience", "certs", null, null], Ids(match));
    }

    [Fact]
    public void A_saved_section_goes_to_the_heading_with_the_same_title_and_is_used_once()
    {
        var match = Match(Data, ("Technical Skills", ExampleTopic.Skills), ("SKILLS", ExampleTopic.Skills));

        Assert.Equal([null, "skills"], Ids(match));
    }

    [Fact]
    public void Sections_that_the_user_added_or_renamed_are_found()
    {
        var data = Data
            .ChangeSection("experience", section => section with { Title = "My Journey" })
            .AddSection(new Section { Id = "own", Kind = SectionKind.Custom, Title = "Volunteer Work" })
            .AddSection(new Section { Id = "quests", Kind = SectionKind.Custom, Title = "Side quests" });

        var match = Match(
            data, ("Community", ExampleTopic.Volunteering), ("Experience", ExampleTopic.Experience), ("Side Quests", ExampleTopic.Other));

        Assert.Equal(["own", "experience", "quests"], Ids(match));
    }

    private static readonly ExampleSection EducationAndCertifications =
        new("EDUCATION & CERTIFICATIONS", ExampleTopic.Education) { OtherTopics = [ExampleTopic.Certificates] };

    private static LayoutMatch MatchJoined(SavedData data, params ExampleSection[] others) =>
        LayoutMatch.From(new ExampleLayout([EducationAndCertifications, .. others], new ResumeLook(), 11, HasTwoColumns: false), data);

    private static IEnumerable<(string Id, string Title)> Shown(LayoutMatch match, SavedData data) =>
        match.ContentFrom(data).Sections.Select(section => (section.Id, section.Title));

    [Fact]
    public void A_heading_that_joins_two_topics_holds_both_saved_sections()
    {
        var match = MatchJoined(Data, new ExampleSection("Skills", ExampleTopic.Skills));

        Assert.Equal(["education", "certs", "skills"], Ids(match));
        Assert.Equal(
            [("education", "Education & Certifications"), ("certs", ""), ("skills", "Skills")], Shown(match, Data));
    }

    [Fact]
    public void A_joined_heading_leaves_a_saved_section_to_a_heading_of_its_own()
    {
        Assert.Equal(["education", "certs"], Ids(MatchJoined(Data, new ExampleSection("Awards", ExampleTopic.Certificates))));

        // Nothing is made up for a topic without a saved section.
        Assert.Equal(["education"], Ids(MatchJoined(Data.DeleteSection("certs"))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_joined_heading_stays_when_its_first_section_does_not_show(bool isEmpty)
    {
        var data = isEmpty ? Data.ChangeSection("education", section => section with { Entries = [] }) : Data;
        var match = Change(MatchJoined(data), 0, section => section with { IsUsed = isEmpty });

        Assert.Equal([("certs", "Education & Certifications")], Shown(match, data));
    }

    [Fact]
    public void Saved_sections_without_a_heading_are_listed()
    {
        var data = Data
            .ChangeSection("projects", section => section with { IsOn = false })
            .AddSection(new Section { Id = "empty", Kind = SectionKind.Custom, Title = "Empty" });
        var match = Change(MatchJoined(data, new ExampleSection("Skills", ExampleTopic.Skills)), 2, section => section with { IsUsed = false });

        Assert.Equal(["summary", "experience", "skills"], match.LeftOut(data).Select(section => section.Id));
    }

    [Theory]
    [InlineData("WORK EXPERIENCE", "Work Experience")]
    [InlineData("HONORS AND AWARDS", "Honors and Awards")]
    [InlineData("IT SKILLS", "IT Skills")]
    [InlineData("OJT", "OJT")]
    [InlineData("ABOUT ME", "About me")]
    [InlineData("Skills in SQL", "Skills in SQL")]
    [InlineData("", "")]
    public void Only_headings_in_capitals_are_changed(string title, string expected) =>
        Assert.Equal(expected, Match(Data, (title, ExampleTopic.Other)).Sections[0].Title);

    [Fact]
    public void Preview_has_the_headings_order_and_look_of_the_example_with_the_saved_information()
    {
        var match = Match(Data, ("Skills", ExampleTopic.Skills), ("Work History", ExampleTopic.Experience), ("Languages", ExampleTopic.Languages))
            with { Look = new ResumeLook { OrganizationFirst = true } };
        var content = match.ContentFrom(Data);

        Assert.Equal(["Skills", "Work History"], content.Sections.Select(section => section.Title));
        Assert.Equal(["j1", "j2", "j3"], content.Sections[1].Entries.Select(entry => entry.Id));
        Assert.Equal(Data.Profile, content.Profile);
        Assert.True(content.Look.OrganizationFirst);
    }

    [Fact]
    public void Corrections_change_the_preview()
    {
        var match = Match(Data, ("Skills", ExampleTopic.Skills), ("Jobs", ExampleTopic.Experience), ("Languages", ExampleTopic.Languages));
        match = Change(match, 0, section => section with { IsUsed = false });
        match = Change(match, 1, section => section with { Title = "What I did" });
        match = Change(match, 2, section => section with { SectionId = "projects" });

        var content = match.ContentFrom(Data);

        Assert.Equal(["experience", "projects"], content.Sections.Select(section => section.Id));
        Assert.Equal(["What I did", "Languages"], content.Sections.Select(section => section.Title));
    }

    [Fact]
    public void A_section_chosen_twice_goes_under_the_first_heading_that_is_used()
    {
        var match = Match(Data, ("Skills", ExampleTopic.Skills), ("Tools", ExampleTopic.Skills));
        match = Change(match, 1, section => section with { SectionId = "skills" });

        Assert.True(match.IsRepeated(1));
        Assert.False(match.IsRepeated(0));
        Assert.Equal(["Skills"], match.ContentFrom(Data).Sections.Select(section => section.Title));

        match = Change(match, 0, section => section with { IsUsed = false });

        Assert.False(match.IsRepeated(1));
        Assert.Equal(["Tools"], match.ContentFrom(Data).Sections.Select(section => section.Title));
    }

    [Fact]
    public void Headings_without_a_saved_section_do_not_count_as_repeated()
    {
        var match = Match(Data, ("Languages", ExampleTopic.Languages), ("Interests", ExampleTopic.Interests));

        Assert.False(match.IsRepeated(1));
    }

    [Fact]
    public void A_heading_can_use_a_section_that_is_off()
    {
        var data = Data.ChangeSection("projects", section => section with { IsOn = false });
        var match = Match(data, ("Projects", ExampleTopic.Projects));

        Assert.Equal(["projects"], match.ContentFrom(data).Sections.Select(section => section.Id));
    }

    [Fact]
    public void People_without_information_see_a_made_up_person_in_the_layout()
    {
        var data = StartingData.Create().AddSection(new Section { Id = "own", Kind = SectionKind.Custom, Title = "Languages" });
        var match = Match(data, ("Education", ExampleTopic.Education), ("Languages", ExampleTopic.Languages));
        var filled = SampleData.CreateFor(data);

        Assert.False(data.HasContent);
        Assert.True(filled.HasContent);
        Assert.Equal(["education", "own"], Ids(match));
        Assert.Equal(["education"], match.ContentFrom(filled).Sections.Select(section => section.Id));
        Assert.Single(filled.Sections, section => section.Id == "own");
    }
}
