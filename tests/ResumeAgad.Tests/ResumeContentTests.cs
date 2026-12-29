using System.Text.Json;
using ResumeAgad.Core;

namespace ResumeAgad.Tests;

public class ResumeContentTests
{
    [Fact]
    public void Sections_go_in_the_side_column_by_kind_until_the_user_moves_them()
    {
        var data = SampleData.Create();
        var resume = new Resume { Id = "test" };
        IEnumerable<string> Side(Resume choices) => ResumeContent.From(data, choices).SideIds.Order();

        Assert.Equal(["certs", "skills"], Side(resume));
        Assert.Equal(["certs", "education"], Side(resume.PutInSideColumn("skills", false).PutInSideColumn("education", true)));

        // A section without a title stays with the one above it.
        var shared = resume.ReorderSections("education", "certs", "skills") with
        {
            SectionTitles = resume.SectionTitles.Add("certs", ""),
        };
        Assert.Equal(["skills"], Side(shared));
        Assert.Equal(["certs", "education", "skills"], Side(shared.PutInSideColumn("education", true)));
        Assert.Equal(["certs", "skills"], Side(shared.PutInSideColumn("certs", true)));
    }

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

    private static IEnumerable<string> JobIds(SavedData data, Resume resume) =>
        ResumeContent.From(data, resume).Sections.Single(section => section.Id == "experience").Entries.Select(job => job.Id);

    [Fact]
    public void Sections_entries_and_points_can_be_moved_up_and_down()
    {
        var resume = Everything
            .MoveTo("skills", "summary", Data)
            .MoveTo("j1", "j2", Data)
            .MoveTo("j1d", "j1c", Data)
            .MoveTo("j1a", "j1b", Data);

        Assert.Equal(
            ["skills", "summary", "education", "experience", "projects", "certs"],
            ResumeContent.From(Data, resume).Sections.Select(section => section.Id));
        Assert.Equal(["j2", "j1", "j3"], JobIds(Data, resume));
        Assert.Equal(["j1b", "j1a", "j1d", "j1c"], FirstJob(resume).Points.Select(point => point.Id));
    }

    [Fact]
    public void Moving_past_a_hidden_item_keeps_the_hidden_item_in_its_place()
    {
        var resume = Everything.Hide("j2").Hide("j1b").Hide("education")
            .MoveTo("j3", "j2", Data)
            .MoveTo("j1a", "j1c", Data)
            .MoveTo("experience", "summary", Data);

        Assert.Equal(["j1", "j3"], JobIds(Data, resume));
        Assert.Equal(["j1c", "j1a", "j1d"], FirstJob(resume).Points.Select(point => point.Id));

        resume = resume.Show("j2").Show("j1b").Show("education");
        Assert.Equal(["j1", "j3", "j2"], JobIds(Data, resume));
        Assert.Equal(["j1b", "j1c", "j1a", "j1d"], FirstJob(resume).Points.Select(point => point.Id));
        Assert.Equal(
            ["experience", "summary", "education"],
            ResumeContent.From(Data, resume).Sections.Take(3).Select(section => section.Id));
    }

    [Fact]
    public void A_hidden_item_can_be_moved()
    {
        var resume = Everything.Hide("j3").MoveTo("j3", "j1", Data);

        Assert.Equal(["j1", "j2"], JobIds(Data, resume));
        Assert.Equal(["j3", "j1", "j2"], JobIds(Data, resume.Show("j3")));
    }

    [Fact]
    public void A_section_that_is_off_keeps_its_place_when_others_move()
    {
        var off = Data.ChangeSection("education", section => section with { IsOn = false });
        var resume = Everything.MoveTo("experience", "summary", off);

        Assert.Equal(
            ["experience", "summary", "education", "projects", "skills", "certs"],
            ResumeContent.From(Data, resume).Sections.Select(section => section.Id));
    }

    [Fact]
    public void Something_added_after_a_move_comes_last()
    {
        var resume = Everything.MoveTo("j3", "j1", Data).MoveTo("j1d", "j1a", Data).MoveTo("certs", "summary", Data);
        var added = Data
            .AddSection(new Section { Id = "new", Kind = SectionKind.Custom, Text = "New section" })
            .ChangeSection("experience", section => section
                .ChangeEntry("j1", job => job.AddPoint(new Point { Id = "new point" }))
                .AddEntry(new Entry { Id = "new job" })
                .MoveEntry("new job", -3));

        var content = ResumeContent.From(added, resume);
        Assert.Equal("new", content.Sections[^1].Id);
        Assert.Equal(["j3", "j1", "j2", "new job"], JobIds(added, resume));
        Assert.Equal(
            ["j1d", "j1a", "j1b", "j1c", "new point"],
            content.Sections.Single(section => section.Id == "experience").Entries[1].Points.Select(point => point.Id));
    }

    [Theory]
    [InlineData("j1", "j1a")]
    [InlineData("j1a", "j2a")]
    [InlineData("deleted", "j1")]
    [InlineData("j1", "deleted")]
    public void Moving_to_another_list_or_with_something_deleted_changes_nothing(string id, string otherId) =>
        Assert.Same(Everything, Everything.MoveTo(id, otherId, Data));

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
