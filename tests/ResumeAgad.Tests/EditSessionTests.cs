using System.Text.Json;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.Tests;

public sealed class EditSessionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly DataStore _store;
    private readonly EditSession _session;

    public EditSessionTests()
    {
        _store = new DataStore(_folder);
        _session = new EditSession(_store, SampleData.Create());
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private void Rename(string name) => _session.ChangeProfile(profile => profile with { Name = name });

    private SavedData Loaded() => Assert.IsType<LoadResult.Loaded>(_store.Load()).Data;

    [Fact]
    public void A_change_is_saved_and_the_rest_stays_the_same()
    {
        Rename("Sam Sample");

        Assert.True(_session.HasUnsavedChanges);
        Assert.True(_session.TrySave());
        Assert.False(_session.HasUnsavedChanges);

        var before = SampleData.Create();
        Assert.Equivalent(before with { Profile = before.Profile with { Name = "Sam Sample" } }, Loaded(), strict: true);
    }

    [Fact]
    public void Every_change_is_announced()
    {
        var names = new List<string>();
        _session.Changed += () => names.Add(_session.Data.Profile.Name);

        Rename("S");
        Rename("Sa");

        Assert.Equal(["S", "Sa"], names);
    }

    [Fact]
    public void Nothing_is_written_until_something_changes()
    {
        Assert.True(_session.TrySave());

        Assert.False(File.Exists(_store.FilePath));
    }

    [Fact]
    public void A_failed_save_keeps_the_change_so_it_can_be_saved_later()
    {
        // A folder with the unfinished file's name makes writing it fail.
        var blocker = Directory.CreateDirectory(_store.FilePath + ".tmp");
        Rename("Sam Sample");

        Assert.False(_session.TrySave());
        Assert.True(_session.HasUnsavedChanges);
        Assert.Equal("Sam Sample", _session.Data.Profile.Name);

        blocker.Delete();
        Assert.True(_session.TrySave());
        Assert.Equal("Sam Sample", Loaded().Profile.Name);
    }

    [Fact]
    public void The_example_can_be_changed_but_is_never_saved()
    {
        Rename("Sam Sample");
        Assert.True(_session.TrySave());
        var example = new EditSession(store: null, SampleData.Create());

        example.ChangeProfile(profile => profile with { Name = "Changed example" });

        Assert.Equal("Changed example", example.Data.Profile.Name);
        Assert.False(example.HasUnsavedChanges);
        Assert.True(example.TrySave());
        Assert.Equal("Sam Sample", Loaded().Profile.Name);

        example.Undo();
        Assert.Equal("Alex Sample", example.Data.Profile.Name);
        Assert.False(example.HasUnsavedChanges);
    }

    [Fact]
    public void Links_can_be_added_changed_and_deleted()
    {
        _session.ChangeProfile(profile => profile
            .AddLink(new ProfileLink { Id = "new" })
            .ChangeLink("new", link => link with { Label = "Shop", Url = "shop.example.com" })
            .DeleteLink("l1"));
        _session.TrySave();

        Assert.Equal(
            [
                new ProfileLink { Id = "l2", Label = "Blog", Url = "notes.alexsample.example.com" },
                new ProfileLink { Id = "new", Label = "Shop", Url = "shop.example.com" },
            ],
            Loaded().Profile.Links);
    }

    private Section Saved(string sectionId)
    {
        Assert.True(_session.TrySave());
        return Loaded().Sections.Single(section => section.Id == sectionId);
    }

    [Fact]
    public void The_summary_can_be_changed_and_other_sections_stay_the_same()
    {
        _session.ChangeSection("summary", section => section with { Text = "New summary" });

        Assert.Equal("New summary", Saved("summary").Text);
        Assert.Equivalent(SampleData.Create().Sections.Skip(1), Loaded().Sections.Skip(1), strict: true);
    }

    [Theory]
    [InlineData("education")]
    [InlineData("experience")]
    [InlineData("projects")]
    [InlineData("skills")]
    [InlineData("certs")]
    public void Entries_can_be_added_changed_moved_and_deleted(string sectionId)
    {
        var ids = _session.Data.Sections.Single(section => section.Id == sectionId).Entries.Select(entry => entry.Id).ToList();

        _session.ChangeSection(sectionId, section => section
            .AddEntry(new Entry { Id = "new" })
            .ChangeEntry("new", entry => entry with { Title = "New title" }));
        Assert.Equal([.. ids, "new"], Saved(sectionId).Entries.Select(entry => entry.Id));
        Assert.Equal("New title", Saved(sectionId).Entries[^1].Title);

        _session.ChangeSection(sectionId, section => section.MoveEntry("new", -ids.Count));
        Assert.Equal(["new", .. ids], Saved(sectionId).Entries.Select(entry => entry.Id));

        _session.ChangeSection(sectionId, section => section.DeleteEntry(ids[0]));
        Assert.Equal(["new", .. ids.Skip(1)], Saved(sectionId).Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void Points_can_be_added_changed_moved_and_deleted()
    {
        _session.ChangeSection("experience", section => section.ChangeEntry("j2", job => job
            .AddPoint(new Point { Id = "new" })
            .ChangePoint("new", point => point with { Text = "New point" })
            .MovePoint("new", -1)
            .MovePoint("j2a", 1)
            .DeletePoint("j2c")));

        var jobs = Saved("experience").Entries;
        Assert.Equal(["j2b", "j2a", "new"], jobs[1].Points.Select(point => point.Id));
        Assert.Equal("New point", jobs[1].Points[2].Text);
        Assert.Equal(["j1a", "j1b", "j1c", "j1d"], jobs[0].Points.Select(point => point.Id));
    }

    [Theory]
    [InlineData("j1", -1)]
    [InlineData("j3", 1)]
    [InlineData("deleted", 1)]
    public void Moving_past_the_end_or_moving_a_deleted_entry_changes_nothing(string id, int places)
    {
        _session.ChangeSection("experience", section => section.MoveEntry(id, places));

        Assert.Equal(["j1", "j2", "j3"], Saved("experience").Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void Turning_a_section_off_and_on_again_keeps_its_information()
    {
        var before = _session.Data.Sections.Single(section => section.Id == "experience");
        Assert.True(before.IsOn);

        _session.ChangeSection("experience", section => section with { IsOn = false });
        Assert.Equivalent(before with { IsOn = false }, Saved("experience"), strict: true);

        _session.ChangeSection("experience", section => section with { IsOn = true });
        Assert.Equivalent(before, Saved("experience"), strict: true);
    }

    [Fact]
    public void Own_sections_can_be_added_renamed_and_deleted()
    {
        _session.AddSection(new Section { Id = "new", Kind = SectionKind.Custom });
        _session.ChangeSection("new", section => section
            .AddEntry(new Entry { Id = "v1", Title = "Tutor" }) with { Title = "Volunteer work" });
        Assert.Equal("Volunteer work", Saved("new").Title);
        Assert.Equal("Tutor", Assert.Single(Saved("new").Entries).Title);

        _session.DeleteSection("new");
        Assert.True(_session.TrySave());
        Assert.Equivalent(SampleData.Create().Sections, Loaded().Sections, strict: true);
    }

    [Theory]
    [InlineData(ProfileDetail.Headline)]
    [InlineData(ProfileDetail.Location)]
    [InlineData(ProfileDetail.Phone)]
    [InlineData(ProfileDetail.Email)]
    [InlineData("l1")]
    [InlineData("projects")]
    [InlineData("j2")]
    [InlineData("j1b")]
    public void Hiding_and_showing_are_saved_and_change_only_that_resume(string id)
    {
        var before = SampleData.Create();

        _session.ChangeResume("r1", resume => resume.Hide(id));
        Assert.True(_session.TrySave());
        Assert.Contains(id, Loaded().Resumes[0].HiddenIds);
        Assert.Equivalent(before.Profile, Loaded().Profile, strict: true);
        Assert.Equivalent(before.Sections, Loaded().Sections, strict: true);
        Assert.Equivalent(before.Resumes[1], Loaded().Resumes[1], strict: true);

        _session.ChangeResume("r1", resume => resume.Show(id));
        Assert.True(_session.TrySave());
        Assert.Equivalent(before, Loaded(), strict: true);
    }

    [Theory]
    [InlineData("projects", "summary")]
    [InlineData("j1", "j2")]
    [InlineData("j1b", "j1a")]
    public void Moving_is_saved_changes_only_that_resume_and_can_be_undone(string id, string otherId)
    {
        var before = SampleData.Create();

        _session.ChangeResume("r1", resume => resume.MoveTo(id, otherId, _session.Data));
        Assert.True(_session.TrySave());
        var moved = Loaded();
        Assert.NotEqual(
            JsonSerializer.Serialize(ResumeContent.From(before, before.Resumes[0])),
            JsonSerializer.Serialize(ResumeContent.From(moved, moved.Resumes[0])));
        Assert.Equivalent(before.Profile, moved.Profile, strict: true);
        Assert.Equivalent(before.Sections, moved.Sections, strict: true);
        Assert.Equivalent(before.Resumes[1], moved.Resumes[1], strict: true);

        _session.Undo();
        Assert.True(_session.TrySave());
        Assert.Equivalent(before, Loaded(), strict: true);
    }

    [Fact]
    public void Rewording_is_saved_changes_only_that_resume_and_is_undone_in_one_step()
    {
        var before = SampleData.Create();
        var summary = RewordableText.TextOf(before.Sections[0]);
        foreach (var text in new[] { "N", "Ne", "New" })
            _session.ChangeResume("r1", resume => summary.Reword(resume, text), typingIn: "summary");

        Assert.True(_session.TrySave());
        Assert.Equal("New", summary.In(Loaded().Resumes[0]));
        Assert.Equivalent(before.Profile, Loaded().Profile, strict: true);
        Assert.Equivalent(before.Sections, Loaded().Sections, strict: true);
        Assert.Equivalent(before.Resumes[1], Loaded().Resumes[1], strict: true);

        _session.ChangeResume("r1", summary.UseSaved);
        Assert.False(summary.IsRewordedIn(_session.Data.Resumes[0]));

        _session.Undo();
        Assert.Equal("New", summary.In(_session.Data.Resumes[0]));

        _session.Undo();
        Assert.False(_session.CanUndo);
        Assert.True(_session.TrySave());
        Assert.Equivalent(before, Loaded(), strict: true);
    }

    [Fact]
    public void Changing_the_look_is_saved_changes_only_that_resume_and_can_be_undone()
    {
        var before = SampleData.Create();

        _session.ChangeResume("r1", resume => resume with { Look = resume.Look with { Font = ResumeFont.Sans } });
        _session.ChangeResume("r1", resume => resume with { Look = resume.Look with { TextSize = 11 } });
        Assert.True(_session.TrySave());
        Assert.Equal(new ResumeLook { Font = ResumeFont.Sans, TextSize = 11 }, Loaded().Resumes[0].Look);
        Assert.Equivalent(before.Profile, Loaded().Profile, strict: true);
        Assert.Equivalent(before.Sections, Loaded().Sections, strict: true);
        Assert.Equivalent(before.Resumes[1], Loaded().Resumes[1], strict: true);

        _session.Undo();
        Assert.Equal(new ResumeLook { Font = ResumeFont.Sans }, _session.Data.Resumes[0].Look);

        _session.Undo();
        Assert.True(_session.TrySave());
        Assert.Equivalent(before, Loaded(), strict: true);
    }

    [Fact]
    public void Each_choice_is_undone_and_redone_on_its_own()
    {
        var before = _session.Data;
        _session.ChangeResume("r1", resume => resume.Hide("j2"));
        _session.ChangeResume("r1", resume => resume.Hide("projects"));

        _session.Undo();
        Assert.Contains("j2", _session.Data.Resumes[0].HiddenIds);
        Assert.DoesNotContain("projects", _session.Data.Resumes[0].HiddenIds);

        _session.Undo();
        Assert.Same(before, _session.Data);

        _session.Redo();
        Assert.Contains("j2", _session.Data.Resumes[0].HiddenIds);
    }

    [Fact]
    public void Something_added_later_shows_in_the_resume()
    {
        _session.ChangeSection("experience", section => section.ChangeEntry("j1", job => job.AddPoint(new Point { Id = "new", Text = "New point" })));

        var jobs = ResumeContent.From(_session.Data, _session.Data.Resumes[0]).Sections.Single(section => section.Id == "experience").Entries;
        Assert.Equal(["j1a", "j1b", "j1c", "new"], jobs[0].Points.Select(point => point.Id));
    }

    private void TypeName(params string[] texts)
    {
        foreach (var text in texts)
            _session.ChangeProfile(profile => profile with { Name = text }, typingIn: "name");
    }

    private void TypeHeadline(params string[] texts)
    {
        foreach (var text in texts)
            _session.ChangeProfile(profile => profile with { Headline = text }, typingIn: "headline");
    }

    [Fact]
    public void Typing_in_one_field_is_one_step()
    {
        var before = _session.Data;
        TypeName("S", "Sa", "Sam");

        _session.Undo();
        Assert.Same(before, _session.Data);
        Assert.False(_session.CanUndo);

        _session.Redo();
        Assert.Equal("Sam", _session.Data.Profile.Name);
        Assert.False(_session.CanRedo);
    }

    [Fact]
    public void Typing_in_another_field_is_another_step()
    {
        var before = _session.Data.Profile;
        TypeName("S", "Sam");
        TypeHeadline("C", "Cook");
        TypeName("Sami");

        _session.Undo();
        Assert.Equal(("Sam", "Cook"), (_session.Data.Profile.Name, _session.Data.Profile.Headline));

        _session.Undo();
        Assert.Equal(("Sam", before.Headline), (_session.Data.Profile.Name, _session.Data.Profile.Headline));

        _session.Undo();
        Assert.Equal(before, _session.Data.Profile);
    }

    [Fact]
    public void Typing_after_undo_is_a_new_step()
    {
        TypeName("Sam");
        TypeHeadline("Cook");
        _session.Undo();
        TypeName("Sami");

        _session.Undo();

        Assert.Equal("Sam", _session.Data.Profile.Name);
    }

    [Fact]
    public void Deleting_can_be_undone_and_redone()
    {
        var before = _session.Data;
        _session.ChangeSection("experience", section => section.ChangeEntry("j1", job => job.DeletePoint("j1a")));
        _session.ChangeSection("experience", section => section.DeleteEntry("j2"));
        _session.ChangeProfile(profile => profile.DeleteLink("l1"));
        _session.DeleteSection("projects");
        var after = _session.Data;

        for (var step = 0; step < 4; step++)
            _session.Undo();
        Assert.Same(before, _session.Data);

        for (var step = 0; step < 4; step++)
            _session.Redo();
        Assert.Same(after, _session.Data);
    }

    [Fact]
    public void A_new_change_clears_what_could_be_redone()
    {
        TypeName("Sam");
        _session.Undo();
        Assert.True(_session.CanRedo);

        TypeHeadline("Cook");

        Assert.False(_session.CanRedo);
        _session.Redo();
        Assert.Equal("Cook", _session.Data.Profile.Headline);
    }

    [Fact]
    public void Undone_and_redone_results_are_announced_and_saved()
    {
        var before = SampleData.Create();
        _session.DeleteSection("projects");
        Assert.True(_session.TrySave());
        var announced = 0;
        _session.Changed += () => announced++;

        _session.Undo();
        Assert.True(_session.HasUnsavedChanges);
        Assert.True(_session.TrySave());
        Assert.Equivalent(before, Loaded(), strict: true);

        _session.Redo();
        Assert.True(_session.TrySave());
        Assert.DoesNotContain(Loaded().Sections, section => section.Id == "projects");
        Assert.Equal(2, announced);
    }

    [Fact]
    public void With_nothing_to_undo_or_redo_nothing_happens()
    {
        var before = _session.Data;

        _session.Undo();
        _session.Redo();

        Assert.Same(before, _session.Data);
        Assert.False(_session.HasUnsavedChanges);
    }

    [Fact]
    public void Deleting_something_a_resume_uses_leaves_the_resume_working()
    {
        _session.ChangeSection("experience", section => section
            .DeleteEntry("j2")
            .ChangeEntry("j1", job => job.DeletePoint("j1a")));
        _session.TrySave();

        var data = Loaded();
        var jobs = ResumeContent.From(data, data.Resumes[1]).Sections.Single(section => section.Id == "experience").Entries;
        Assert.Equal(["j1", "j3"], jobs.Select(job => job.Id));
        Assert.Equal(["j1d"], jobs[0].Points.Select(point => point.Id));
    }
}
