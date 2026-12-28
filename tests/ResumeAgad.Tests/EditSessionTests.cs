using System.Text.Json;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.Tests;

public sealed class EditSessionTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 10, 0, 0, TimeSpan.FromHours(8));

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly DataStore _store;
    private readonly EditSession _session;

    public EditSessionTests()
    {
        _store = new DataStore(_folder);
        _session = new EditSession(_store, SampleData.Create(), new FixedClock());
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private class FixedClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.CreateCustomTimeZone("Test", Now.Offset, null, null);

        public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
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
        Assert.Equivalent(before.ChangeResume("r1", resume => resume with { ChangedAt = Now }), Loaded(), strict: true);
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

    private string Shown(string resumeId) =>
        JsonSerializer.Serialize(ResumeContent.From(_session.Data, _session.Data.FindResume(resumeId)!));

    [Fact]
    public void Each_resume_keeps_its_own_job_posting_with_its_line_breaks()
    {
        const string posting = "Content Writer, Example Bank\r\n\r\nWhat you will do\n\t- Write articles\n  • Edit “stories” for ₱ and 🎓\n\n";
        var before = SampleData.Create();

        _session.ChangeJobPosting("r2", posting);
        Assert.True(_session.TrySave());

        var saved = Loaded();
        Assert.Equal(posting, saved.Resumes[1].JobPosting);
        Assert.Equivalent(before.Resumes[0], saved.Resumes[0], strict: true);
        Assert.Equivalent(before.Resumes[1] with { JobPosting = posting, ChangedAt = Now }, saved.Resumes[1], strict: true);
        Assert.Equivalent(before.Sections, saved.Sections, strict: true);
    }

    [Fact]
    public void Typing_in_a_job_posting_is_undone_in_one_step()
    {
        foreach (var text in new[] { "E", "Ed", "Ed\r\n", "Ed\r\ni" })
            _session.ChangeJobPosting("r2", text);

        _session.Undo();
        Assert.Equal("", _session.Data.Resumes[1].JobPosting);
        Assert.False(_session.CanUndo);

        _session.Redo();
        Assert.Equal("Ed\r\ni", _session.Data.Resumes[1].JobPosting);
    }

    [Theory]
    [InlineData("")]
    [InlineData("X")]
    [InlineData("Another job posting")]
    public void Undo_brings_back_a_job_posting_that_was_replaced_right_after_it_was_pasted(string replacement)
    {
        _session.ChangeJobPosting("r2", "A long job posting");
        _session.ChangeJobPosting("r2", replacement);

        _session.Undo();
        Assert.Equal("A long job posting", _session.Data.Resumes[1].JobPosting);

        _session.Undo();
        Assert.Equal("", _session.Data.Resumes[1].JobPosting);
    }

    [Fact]
    public void A_new_resume_shows_everything_is_opened_and_is_saved()
    {
        var before = SampleData.Create();

        _session.AddResume();
        Assert.True(_session.TrySave());

        var saved = Loaded();
        Assert.Equal(3, saved.Resumes.Count);
        Assert.Equivalent(before.Resumes, saved.Resumes.Take(2), strict: true);
        Assert.Equivalent(before.Sections, saved.Sections, strict: true);

        var made = saved.LastUsedResume;
        Assert.Equal(saved.Resumes[2].Id, made.Id);
        Assert.Equal(("Resume 3", "", Now), (made.Name, made.JobPosting, made.ChangedAt));
        var content = ResumeContent.From(saved, made);
        Assert.Equivalent(before.Profile, content.Profile, strict: true);
        Assert.Equivalent(before.Sections, content.Sections, strict: true);
        Assert.Equal(new ResumeLook(), content.Look);
    }

    [Fact]
    public void New_resumes_have_different_ids_and_names()
    {
        _session.ChangeResume("r1", resume => resume with { Name = "Resume 3" });
        _session.AddResume();
        _session.AddResume();

        Assert.Equal(["Resume 3", "Content writer", "Resume 4", "Resume 5"], _session.Data.Resumes.Select(resume => resume.Name));
        Assert.Equal(4, _session.Data.Resumes.Select(resume => resume.Id).Distinct().Count());
    }

    [Fact]
    public void A_new_resume_can_be_named_when_it_is_made()
    {
        _session.AddResume(" Marketing officer, Example Bank ");
        Assert.True(_session.TrySave());

        Assert.Equal("Marketing officer, Example Bank", Loaded().LastUsedResume.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void A_new_resume_left_without_a_name_gets_a_numbered_one(string name)
    {
        _session.AddResume(name);

        Assert.Equal("Resume 3", _session.Data.LastUsedResume.Name);
    }

    [Fact]
    public void Renaming_a_resume_is_saved_and_changes_nothing_else()
    {
        var before = SampleData.Create();

        TypeResumeName("r2", "Editor");
        Assert.True(_session.TrySave());

        var saved = Loaded();
        Assert.Equivalent(before.Resumes[0], saved.Resumes[0], strict: true);
        Assert.Equivalent(before.Resumes[1] with { Name = "Editor", ChangedAt = Now }, saved.Resumes[1], strict: true);
        Assert.Equivalent(before.Sections, saved.Sections, strict: true);
    }

    [Fact]
    public void Typing_a_resume_name_is_undone_and_redone_in_one_step()
    {
        TypeResumeName("r2", "E", "Ed", "Editor");

        _session.Undo();
        Assert.Equal("Content writer", _session.Data.Resumes[1].Name);
        Assert.False(_session.CanUndo);

        _session.Redo();
        Assert.Equal("Editor", _session.Data.Resumes[1].Name);
    }

    [Theory]
    [InlineData("", "Unnamed resume")]
    [InlineData("  ", "Unnamed resume")]
    [InlineData(" Content writer ", "Content writer")]
    public void Every_resume_has_a_label_even_without_a_name(string name, string label)
    {
        TypeResumeName("r1", name);
        Assert.True(_session.TrySave());

        Assert.Equal(label, _session.Data.Resumes[0].Label);
        Assert.Equal(label, Loaded().Resumes[0].Label);
    }

    [Fact]
    public void Adding_a_resume_is_undone_and_redone_in_one_step()
    {
        var before = _session.Data;
        _session.AddResume();
        var after = _session.Data;

        _session.Undo();
        Assert.Same(before, _session.Data);
        Assert.Equal("r1", _session.Data.LastUsedResume.Id);

        _session.Redo();
        Assert.Equal(after.Resumes, _session.Data.Resumes);
    }

    [Fact]
    public void Changing_a_new_resume_changes_no_other()
    {
        _session.AddResume();
        var id = _session.Data.LastUsedResume.Id;
        var others = (Shown("r1"), Shown("r2"));
        var summary = RewordableText.TextOf(_session.Data.Sections[0]);

        _session.ChangeResume(id, resume => resume.Hide("j1").Hide(ProfileDetail.Phone));
        _session.ChangeResume(id, resume => resume.MoveTo("projects", "summary", _session.Data));
        _session.ChangeResume(id, resume => summary.Reword(resume, "Only here"));
        _session.ChangeResume(id, resume => resume with { Look = Looks.Roomiest });

        Assert.Contains("Only here", Shown(id));
        Assert.Equal(others, (Shown("r1"), Shown("r2")));
        Assert.Equivalent(SampleData.Create().Resumes, _session.Data.Resumes.Take(2), strict: true);
    }

    [Fact]
    public void A_copy_keeps_the_choices_order_wording_and_look()
    {
        var summary = RewordableText.TextOf(_session.Data.Sections[0]);
        _session.ChangeResume("r1", resume => summary.Reword(resume.Hide("j1").Hide(ProfileDetail.Phone), "Only here"));
        _session.ChangeResume("r1", resume => resume.MoveTo("projects", "summary", _session.Data) with { Look = Looks.Roomiest });
        var before = _session.Data;
        var original = before.Resumes[0];
        Assert.NotEqual("", original.JobPosting);

        _session.AddResume("Marketing officer", copyOf: "r1");
        Assert.True(_session.TrySave());

        var saved = Loaded();
        var copy = saved.LastUsedResume;
        Assert.Equal(3, saved.Resumes.Count);
        Assert.Equal(copy.Id, saved.Resumes[2].Id);
        Assert.DoesNotContain(copy.Id, before.Resumes.Select(resume => resume.Id));
        Assert.Equivalent(
            original with { Id = copy.Id, Name = "Marketing officer", JobPosting = "", ChangedAt = Now }, copy, strict: true);
        Assert.Equal(Shown("r1"), Shown(copy.Id));
        Assert.Equivalent(before.Resumes, saved.Resumes.Take(2), strict: true);
        Assert.Equivalent(before.Sections, saved.Sections, strict: true);
    }

    [Fact]
    public void A_copy_left_without_a_name_gets_a_numbered_one()
    {
        _session.AddResume(copyOf: "r1");

        Assert.Equal("Resume 3", _session.Data.LastUsedResume.Name);
    }

    [Fact]
    public void Changing_a_copy_does_not_change_the_original_and_the_other_way_around()
    {
        var summary = RewordableText.TextOf(_session.Data.Sections[0]);
        _session.AddResume(copyOf: "r2");
        var id = _session.Data.LastUsedResume.Id;
        var original = Shown("r2");

        _session.ChangeResume(id, resume => summary.Reword(resume.Hide("j1"), "Only in the copy"));
        _session.ChangeResume(id, resume => resume.MoveTo("projects", "summary", _session.Data) with { Look = Looks.Roomiest });
        Assert.Contains("Only in the copy", Shown(id));
        Assert.Equal(original, Shown("r2"));
        Assert.Equivalent(SampleData.Create().Resumes, _session.Data.Resumes.Take(2), strict: true);

        var copy = Shown(id);
        _session.ChangeResume("r2", resume => summary.Reword(resume.Hide("projects"), "Only in the original"));
        Assert.Contains("Only in the original", Shown("r2"));
        Assert.Equal(copy, Shown(id));
    }

    [Fact]
    public void Copying_a_resume_is_undone_and_redone_in_one_step()
    {
        var before = _session.Data;
        _session.AddResume(copyOf: "r2");
        var after = _session.Data;

        _session.Undo();
        Assert.Same(before, _session.Data);

        _session.Redo();
        Assert.Equal(after.Resumes, _session.Data.Resumes);
    }

    [Fact]
    public void Deleting_a_resume_is_saved_and_deletes_nothing_else()
    {
        var before = SampleData.Create();

        _session.DeleteResume("r1");
        Assert.True(_session.TrySave());

        var saved = Loaded();
        Assert.Equivalent(before.Resumes.Skip(1), saved.Resumes, strict: true);
        Assert.Equivalent(before.Profile, saved.Profile, strict: true);
        Assert.Equivalent(before.Sections, saved.Sections, strict: true);
    }

    [Fact]
    public void Deleting_a_resume_is_undone_and_redone_in_one_step()
    {
        var before = _session.Data;
        _session.DeleteResume("r1");

        _session.Undo();
        Assert.Equal(before.Resumes, _session.Data.Resumes);
        Assert.False(_session.CanUndo);

        _session.Redo();
        Assert.Equal(["r2"], _session.Data.Resumes.Select(resume => resume.Id));
    }

    [Fact]
    public void Deleting_the_open_resume_opens_the_first_one_and_undo_opens_it_again()
    {
        _session.AddResume();
        _session.OpenResume("r2");

        _session.DeleteResume("r2");
        Assert.True(_session.TrySave());
        Assert.Equal("r1", _session.Data.LastUsedResume.Id);
        Assert.Equal("r1", Loaded().LastUsedResume.Id);

        _session.Undo();
        Assert.Equal("r2", _session.Data.LastUsedResume.Id);
    }

    [Fact]
    public void Deleting_another_resume_keeps_the_open_one_open()
    {
        _session.OpenResume("r2");

        _session.DeleteResume("r1");

        Assert.Equal("r2", _session.Data.LastUsedResume.Id);
    }

    [Fact]
    public void The_last_resume_cannot_be_deleted()
    {
        _session.DeleteResume("r1");
        var before = _session.Data;

        _session.DeleteResume("r2");

        Assert.Same(before, _session.Data);
        _session.Undo();
        Assert.Equal(2, _session.Data.Resumes.Count);
    }

    [Fact]
    public void Changing_the_information_updates_every_resume_except_reworded_text()
    {
        _session.AddResume();
        var id = _session.Data.LastUsedResume.Id;
        var times = _session.Data.Resumes.Select(resume => resume.ChangedAt).ToList();

        // The second resume words the summary in its own way.
        _session.ChangeSection("summary", section => section with { Text = "New summary" });
        Rename("Sam Sample");

        Assert.All(["r1", "r2", id], resumeId => Assert.Contains("Sam Sample", Shown(resumeId)));
        Assert.All(["r1", id], resumeId => Assert.Contains("New summary", Shown(resumeId)));
        Assert.DoesNotContain("New summary", Shown("r2"));
        Assert.Equal(times, _session.Data.Resumes.Select(resume => resume.ChangedAt));
    }

    [Fact]
    public void Changing_a_resume_saves_when_and_that_it_was_used_last()
    {
        _session.ChangeResume("r2", resume => resume.Hide("j2"));
        Assert.True(_session.TrySave());

        Assert.Equal(Now, Loaded().Resumes[1].ChangedAt);
        Assert.Equal(SampleData.Create().Resumes[0].ChangedAt, Loaded().Resumes[0].ChangedAt);
        Assert.Equal("r2", Loaded().LastUsedResume.Id);
    }

    [Fact]
    public void The_resume_opened_last_is_saved_without_changing_it_or_adding_a_step()
    {
        _session.OpenResume("r2");
        Assert.True(_session.TrySave());

        Assert.Equal("r2", Loaded().LastUsedResume.Id);
        Assert.Equivalent(SampleData.Create().Resumes, Loaded().Resumes, strict: true);
        Assert.False(_session.CanUndo);
    }

    [Fact]
    public void Opening_the_resume_that_is_open_saves_nothing()
    {
        _session.OpenResume("r1");

        Assert.False(_session.HasUnsavedChanges);
    }

    [Fact]
    public void Undo_and_redo_open_the_resume_they_change()
    {
        _session.ChangeResume("r1", resume => resume.Hide("j2"));
        _session.OpenResume("r2");

        _session.Undo();
        Assert.Equal("r1", _session.Data.LastUsedResume.Id);

        _session.OpenResume("r2");
        _session.Redo();
        Assert.Equal("r1", _session.Data.LastUsedResume.Id);
    }

    [Fact]
    public void Undoing_a_change_to_the_information_keeps_the_open_resume_open()
    {
        Rename("Sam Sample");
        _session.OpenResume("r2");

        _session.Undo();

        Assert.Equal("Alex Sample", _session.Data.Profile.Name);
        Assert.Equal("r2", _session.Data.LastUsedResume.Id);
    }

    [Fact]
    public void Typing_in_the_same_box_of_another_resume_is_another_step()
    {
        _session.ChangeResume("r1", resume => resume.Reword("summary", "One"), typingIn: "summary");
        _session.OpenResume("r2");
        _session.ChangeResume("r2", resume => resume.Reword("summary", "Two"), typingIn: "summary");

        _session.Undo();

        Assert.Equal("One", _session.Data.Resumes[0].Wording["summary"]);
        Assert.Equal(SampleData.Create().Resumes[1].Wording["summary"], _session.Data.Resumes[1].Wording["summary"]);
    }

    private void TypeName(params string[] texts)
    {
        foreach (var text in texts)
            _session.ChangeProfile(profile => profile with { Name = text }, typingIn: "name");
    }

    private void TypeResumeName(string id, params string[] texts)
    {
        foreach (var text in texts)
            _session.ChangeResume(id, resume => resume with { Name = text }, typingIn: $"{id} name");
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
