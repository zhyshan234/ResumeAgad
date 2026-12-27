using System.Text.Json;
using ResumeAgad.Core;

namespace ResumeAgad.Tests;

public class ResumeContentTests
{
    private static readonly SavedData Data = SampleData.Create();
    private static readonly Resume Everything = new() { Id = "test" };

    private static Section SectionOf(Resume resume, string id) =>
        ResumeContent.From(Data, resume).Sections.Single(section => section.Id == id);

    private static Entry FirstJob(Resume resume) =>
        SectionOf(resume, "experience").Entries.Single(entry => entry.Id == "j1");

    [Fact]
    public void Resume_without_choices_shows_everything_in_saved_order()
    {
        var content = ResumeContent.From(Data, Everything);

        Assert.Equal(Data.Sections.Select(s => s.Id), content.Sections.Select(s => s.Id));
        Assert.Equal(["j1", "j2", "j3"], SectionOf(Everything, "experience").Entries.Select(e => e.Id));
        Assert.Equal(["j1a", "j1b", "j1c", "j1d"], FirstJob(Everything).Points.Select(p => p.Id));
    }

    [Fact]
    public void Hidden_items_are_left_out()
    {
        var resume = Everything.Hide("l1").Hide("projects").Hide("j2").Hide("j1b");
        var content = ResumeContent.From(Data, resume);

        Assert.Equal(["l2"], content.Profile.Links.Select(link => link.Id));
        Assert.DoesNotContain(content.Sections, section => section.Id == "projects");
        Assert.Equal(["j1", "j3"], SectionOf(resume, "experience").Entries.Select(e => e.Id));
        Assert.Equal(["j1a", "j1c", "j1d"], FirstJob(resume).Points.Select(p => p.Id));
    }

    [Fact]
    public void Each_detail_can_be_hidden_on_its_own()
    {
        var saved = Data.Profile;

        Profile Hiding(string id) => ResumeContent.From(Data, Everything.Hide(id)).Profile;

        Assert.Equal(saved with { Headline = "" }, Hiding(ProfileDetail.Headline));
        Assert.Equal(saved with { Location = "" }, Hiding(ProfileDetail.Location));
        Assert.Equal(saved with { Phone = "" }, Hiding(ProfileDetail.Phone));
        Assert.Equal(saved with { Email = "" }, Hiding(ProfileDetail.Email));
    }

    [Fact]
    public void Hidden_headline_stays_hidden_when_the_resume_has_its_own()
    {
        var resume = Everything.Hide(ProfileDetail.Headline) with { Headline = "New headline" };

        Assert.Equal("", ResumeContent.From(Data, resume).Profile.Headline);
        Assert.Equal("New headline", ResumeContent.WithHidden(Data, resume).Profile.Headline);
    }

    [Fact]
    public void Hidden_item_can_be_shown_again()
    {
        var resume = Everything.Hide("j1b").Show("j1b");

        Assert.Contains(FirstJob(resume).Points, point => point.Id == "j1b");
    }

    [Fact]
    public void Section_with_nothing_to_show_is_left_out()
    {
        var content = ResumeContent.From(Data, Everything.Hide("c1"));

        Assert.DoesNotContain(content.Sections, section => section.Id == "certs");
    }

    [Fact]
    public void With_hidden_lists_everything_in_the_resumes_order_and_wording()
    {
        var data = Data.AddSection(new Section { Id = "empty", Kind = SectionKind.Custom });
        var resume = Everything
            .Hide(ProfileDetail.Phone).Hide("l1").Hide("projects").Hide("j2").Hide("j1b")
            .ReorderSections("skills")
            .ReorderItems("experience", "j3", "j2")
            .Reword("j1b", "New point");

        var all = ResumeContent.WithHidden(data, resume);

        Assert.Equal(data.Profile.Phone, all.Profile.Phone);
        Assert.Equal(["l1", "l2"], all.Profile.Links.Select(link => link.Id));
        Assert.Equal(
            ["skills", "summary", "education", "experience", "projects", "certs", "empty"],
            all.Sections.Select(section => section.Id));
        var jobs = all.Sections.Single(section => section.Id == "experience").Entries;
        Assert.Equal(["j3", "j2", "j1"], jobs.Select(job => job.Id));
        Assert.Equal("New point", jobs[2].Points.Single(point => point.Id == "j1b").Text);
    }

    [Fact]
    public void With_hidden_leaves_out_sections_that_are_off()
    {
        var off = Data.ChangeSection("projects", section => section with { IsOn = false });

        Assert.DoesNotContain(ResumeContent.WithHidden(off, Everything).Sections, section => section.Id == "projects");
    }

    [Fact]
    public void Section_that_is_off_is_left_out_until_it_is_on_again()
    {
        var off = Data.ChangeSection("projects", section => section with { IsOn = false });
        var onAgain = off.ChangeSection("projects", section => section with { IsOn = true });

        Assert.All(Data.Resumes.Add(Everything), resume =>
        {
            var before = ResumeContent.From(Data, resume);

            Assert.Equal(
                before.Sections.Select(s => s.Id).Where(id => id != "projects"),
                ResumeContent.From(off, resume).Sections.Select(s => s.Id));
            Assert.Equivalent(before, ResumeContent.From(onAgain, resume), strict: true);
        });
    }

    [Fact]
    public void Sections_entries_and_points_can_be_reordered()
    {
        var resume = Everything
            .ReorderSections("skills", "experience", "summary", "education", "projects", "certs")
            .ReorderItems("experience", "j3", "j1", "j2")
            .ReorderItems("j1", "j1d", "j1c", "j1b", "j1a");

        Assert.Equal(
            ["skills", "experience", "summary", "education", "projects", "certs"],
            ResumeContent.From(Data, resume).Sections.Select(s => s.Id));
        Assert.Equal(["j3", "j1", "j2"], SectionOf(resume, "experience").Entries.Select(e => e.Id));
        Assert.Equal(["j1d", "j1c", "j1b", "j1a"], FirstJob(resume).Points.Select(p => p.Id));
    }

    [Fact]
    public void Items_missing_from_the_order_come_last_and_deleted_ones_are_ignored()
    {
        var resume = Everything.ReorderItems("j1", "deleted", "j1c");

        Assert.Equal(["j1c", "j1a", "j1b", "j1d"], FirstJob(resume).Points.Select(p => p.Id));
    }

    [Fact]
    public void Wording_can_change_for_one_resume_and_go_back()
    {
        var resume = Everything.Reword("j1a", "New point").Reword("summary", "New summary").Reword("s1", "New skills") with
        {
            Headline = "New headline",
            SectionTitles = Everything.SectionTitles.Add("experience", "Work History"),
        };

        Assert.Equal("New headline", ResumeContent.From(Data, resume).Profile.Headline);
        Assert.Equal("Work History", SectionOf(resume, "experience").Title);
        Assert.Equal("New summary", SectionOf(resume, "summary").Text);
        Assert.Equal("New skills", SectionOf(resume, "skills").Entries[0].Text);
        Assert.Equal("New point", FirstJob(resume).Points[0].Text);
        Assert.Equal(FirstJob(Everything).Points[0], FirstJob(resume.UseSavedWording("j1a")).Points[0]);
    }

    [Fact]
    public void Rewording_an_entry_keeps_its_facts()
    {
        var saved = FirstJob(Everything);
        var shown = FirstJob(Everything.Reword("j1", "Something else"));

        Assert.Equal(
            (saved.Title, saved.Organization, saved.Dates, saved.Location),
            (shown.Title, shown.Organization, shown.Dates, shown.Location));
    }

    [Fact]
    public void Making_a_resume_does_not_change_the_saved_information()
    {
        var before = JsonSerializer.Serialize(Data);

        ResumeContent.From(Data, Everything.Hide("j2").ReorderItems("j1", "j1d").Reword("j1a", "New point"));

        Assert.Equal(before, JsonSerializer.Serialize(Data));
    }

    [Fact]
    public void Saved_data_keeps_its_version_and_contents_as_json()
    {
        var json = JsonSerializer.Serialize(Data);
        var loaded = JsonSerializer.Deserialize<SavedData>(json)!;

        Assert.Contains($"\"Version\":{SavedData.CurrentVersion}", json);
        Assert.Equal(SavedData.CurrentVersion, loaded.Version);
        Assert.Equal(Data.Resumes.Count, loaded.Resumes.Count);
        foreach (var (saved, copy) in Data.Resumes.Zip(loaded.Resumes))
        {
            Assert.Equal(
                JsonSerializer.Serialize(ResumeContent.From(Data, saved)),
                JsonSerializer.Serialize(ResumeContent.From(loaded, copy)));
        }
    }

    [Fact]
    public void Sample_resumes_only_refer_to_items_that_exist()
    {
        var entries = Data.Sections.SelectMany(s => s.Entries).ToList();
        List<string> ids =
        [
            ProfileDetail.Headline, ProfileDetail.Location, ProfileDetail.Phone, ProfileDetail.Email,
            .. Data.Profile.Links.Select(l => l.Id),
            .. Data.Sections.Select(s => s.Id),
            .. entries.Select(e => e.Id),
            .. entries.SelectMany(e => e.Points).Select(p => p.Id),
        ];

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(2, Data.Resumes.Count);
        Assert.All(Data.Resumes, resume =>
        {
            Assert.Subset(ids.ToHashSet(), resume.HiddenIds.ToHashSet());
            Assert.Subset(ids.ToHashSet(), resume.SectionOrder.ToHashSet());
            Assert.Subset(ids.ToHashSet(), resume.ItemOrder.SelectMany(o => o.Value.Add(o.Key)).ToHashSet());
            Assert.Subset(ids.ToHashSet(), resume.Wording.Keys.ToHashSet());
        });
    }
}
