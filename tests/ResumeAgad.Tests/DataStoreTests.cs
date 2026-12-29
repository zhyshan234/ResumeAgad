using System.Text.Json.Nodes;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.Tests;

public sealed class DataStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly DataStore _store;

    public DataStoreTests() => _store = new DataStore(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static SavedData PersonNamed(string name) => new() { Profile = new Profile { Name = name } };

    private void SaveOn(DateTime day, string name)
    {
        _store.Save(PersonNamed(name));
        File.SetLastWriteTime(_store.FilePath, day);
    }

    private string LoadedName() => Assert.IsType<LoadResult.Loaded>(_store.Load()).Data.Profile.Name;

    private SavedCopy? OfferedCopy() => Assert.IsType<LoadResult.Damaged>(_store.Load()).NewestCopy;

    [Fact]
    public void Everything_saved_is_loaded_again()
    {
        var data = SampleData.Create();
        data = data with { Resumes = data.Resumes.Add(data.Resumes[0] with { Id = "r3", SectionTitles = data.Resumes[1].Wording, Look = Looks.Roomiest }) };

        _store.Save(data);

        // Records compare lists by reference, so the contents are compared instead.
        Assert.Equivalent(data, Assert.IsType<LoadResult.Loaded>(_store.Load()).Data, strict: true);
    }

    [Fact]
    public void Nothing_is_found_before_the_first_save()
    {
        Assert.IsType<LoadResult.NothingSaved>(_store.Load());
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void A_later_save_replaces_the_earlier_one()
    {
        _store.Save(PersonNamed("First"));
        _store.Save(PersonNamed("Second"));

        Assert.Equal("Second", LoadedName());
    }

    [Fact]
    public void A_failed_save_leaves_the_last_good_file()
    {
        _store.Save(PersonNamed("First"));

        // A folder with the unfinished file's name makes writing it fail.
        Directory.CreateDirectory(_store.FilePath + ".tmp");

        Assert.ThrowsAny<UnauthorizedAccessException>(() => _store.Save(PersonNamed("Second")));
        Assert.Equal("First", LoadedName());
    }

    [Fact]
    public void An_interrupted_save_is_ignored_and_the_next_one_works()
    {
        _store.Save(PersonNamed("First"));
        File.WriteAllText(_store.FilePath + ".tmp", """{ "Version": 1, "Prof""");

        Assert.Equal("First", LoadedName());

        _store.Save(PersonNamed("Second"));
        Assert.Equal("Second", LoadedName());
    }

    [Theory]
    [InlineData("")]
    [InlineData("\0\0\0\0")]
    [InlineData("""{ "Version": 1, "Profile": { "Na""")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "Version": "one" }""")]
    [InlineData("""{ "Version": 1.5 }""")]
    [InlineData("""{ "Version": 1 }""")]
    [InlineData("""{ "Version": 1, "Profile": null, "Sections": [], "Resumes": [] }""")]
    [InlineData("""{ "Version": 1, "Profile": {}, "Sections": [{ "Title": "No ID" }], "Resumes": [] }""")]
    public void A_damaged_file_offers_the_save_before_it(string damagedText)
    {
        _store.Save(PersonNamed("First"));
        _store.Save(PersonNamed("Second"));
        File.WriteAllText(_store.FilePath, damagedText);

        Assert.Equal("First", OfferedCopy()?.Data.Profile.Name);
        Assert.Equal(damagedText, File.ReadAllText(_store.FilePath));
    }

    [Fact]
    public void A_damaged_file_without_copies_offers_nothing()
    {
        _store.Save(PersonNamed("First"));
        File.WriteAllText(_store.FilePath, "");

        Assert.Null(OfferedCopy());
    }

    [Fact]
    public void A_missing_file_offers_a_copy()
    {
        _store.Save(PersonNamed("First"));
        _store.Save(PersonNamed("Second"));
        File.Delete(_store.FilePath);

        Assert.Equal("First", OfferedCopy()?.Data.Profile.Name);
    }

    [Fact]
    public void A_damaged_copy_is_passed_over_for_an_older_one()
    {
        var yesterday = DateTime.Today.AddDays(-1).AddHours(15);
        SaveOn(yesterday, "Yesterday");
        _store.Save(PersonNamed("Today"));
        _store.Save(PersonNamed("Later today"));
        File.WriteAllText(Path.Combine(_folder, "copies", "previous.json"), "");
        File.WriteAllText(_store.FilePath, "");

        var copy = OfferedCopy();

        Assert.Equal("Yesterday", copy?.Data.Profile.Name);
        Assert.Equal(yesterday, copy?.SavedAt);
    }

    [Fact]
    public void Saving_over_a_damaged_file_keeps_the_good_copy()
    {
        _store.Save(PersonNamed("First"));
        _store.Save(PersonNamed("Second"));
        File.WriteAllText(_store.FilePath, "");
        _store.Save(PersonNamed("Third"));
        File.WriteAllText(_store.FilePath, "");

        Assert.Equal("First", OfferedCopy()?.Data.Profile.Name);
    }

    [Fact]
    public void Copies_of_the_last_10_earlier_days_are_kept()
    {
        for (var daysAgo = 12; daysAgo >= 1; daysAgo--)
            SaveOn(DateTime.Today.AddDays(-daysAgo), $"{daysAgo} days ago");
        _store.Save(PersonNamed("Today"));

        var kept = Directory.GetFiles(Path.Combine(_folder, "copies"), "day-*.json").Select(Path.GetFileNameWithoutExtension);

        Assert.Equal(
            Enumerable.Range(1, 10).Select(daysAgo => $"day-{DateTime.Today.AddDays(-daysAgo):yyyy-MM-dd}"),
            kept.OrderDescending());
    }

    [Fact]
    public void Setting_a_damaged_file_aside_keeps_what_was_in_it()
    {
        _store.Save(PersonNamed("First"));
        File.WriteAllText(_store.FilePath, "damaged");

        _store.SetAsideDamagedFile();

        Assert.IsType<LoadResult.NothingSaved>(_store.Load());
        Assert.Equal("damaged", File.ReadAllText(Assert.Single(Directory.GetFiles(_folder, "damaged-*.json"))));
    }

    [Fact]
    public void A_file_from_a_newer_version_is_left_unchanged()
    {
        Directory.CreateDirectory(_folder);
        var newerText = $$"""{ "Version": {{SavedData.CurrentVersion + 1}}, "Profile": "in a new shape" }""";
        File.WriteAllText(_store.FilePath, newerText);

        Assert.IsType<LoadResult.FromNewerVersion>(_store.Load());
        Assert.Throws<InvalidOperationException>(() => _store.Save(PersonNamed("Older app")));
        Assert.Equal(newerText, File.ReadAllText(_store.FilePath));
    }

    [Fact]
    public void Sections_saved_before_they_could_be_turned_off_are_on()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_store.FilePath, """{ "Version": 1, "Profile": {}, "Sections": [{ "Id": "skills", "Kind": "Skills" }], "Resumes": [] }""");

        Assert.True(Assert.Single(Assert.IsType<LoadResult.Loaded>(_store.Load()).Data.Sections).IsOn);
    }

    [Fact]
    public void Information_saved_by_0_2_opens_with_everything_showing_and_its_original_look()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_store.FilePath, """
            {
              "Version": 2,
              "Profile": {
                "Name": "Alex Sample",
                "Headline": "Digital Marketing Specialist",
                "Location": "Quezon City, Philippines",
                "Phone": "(02) 5550 0142",
                "Email": "alex.sample@example.com",
                "Links": [{ "Id": "l1", "Label": "Portfolio", "Url": "alexsample.example.com" }]
              },
              "Sections": [
                { "Id": "summary", "Kind": "Text", "Title": "Summary", "IsOn": true, "Text": "Digital marketer", "Entries": [] }
              ],
              "Resumes": [
                {
                  "Id": "first", "Name": "My first resume", "JobPosting": "", "HiddenIds": [], "SectionOrder": [],
                  "ItemOrder": {}, "Headline": null, "SectionTitles": {}, "Wording": {}
                }
              ]
            }
            """);

        var data = Assert.IsType<LoadResult.Loaded>(_store.Load()).Data;
        var shown = ResumeContent.From(data, Assert.Single(data.Resumes));

        Assert.Equal("(02) 5550 0142", data.Profile.Phone);
        Assert.Equivalent(data.Profile, shown.Profile, strict: true);
        Assert.Equivalent(data.Sections, shown.Sections, strict: true);
        Assert.Equal(
            new ResumeLook
            {
                Font = ResumeFont.Serif,
                TextSize = 10.5,
                LineSpacing = LineSpacing.Normal,
                Margins = Margins.Normal,
                HeadingColor = HeadingColor.Black,
            },
            shown.Look);
    }

    [Fact]
    public void Information_saved_by_0_3_opens_with_its_resume_unchanged()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_store.FilePath, """
            {
              "Version": 3,
              "Profile": { "Name": "Alex Sample", "Headline": "Digital Marketing Specialist", "Location": "", "Phone": "(02) 5550 0142", "Email": "", "Links": [] },
              "Sections": [
                { "Id": "summary", "Kind": "Text", "Title": "Summary", "IsOn": true, "Text": "Digital marketer", "Entries": [] },
                {
                  "Id": "skills", "Kind": "Skills", "Title": "Skills", "IsOn": true, "Text": "",
                  "Entries": [
                    { "Id": "s1", "Title": "Marketing", "Organization": "", "Dates": "", "Location": "", "Tools": "", "Link": "", "Text": "Email", "Points": [] },
                    { "Id": "s2", "Title": "Design", "Organization": "", "Dates": "", "Location": "", "Tools": "", "Link": "", "Text": "Posters", "Points": [] }
                  ]
                }
              ],
              "Resumes": [
                {
                  "Id": "first", "Name": "My first resume", "JobPosting": "", "HiddenIds": ["phone"], "SectionOrder": ["skills", "summary"],
                  "ItemOrder": { "skills": ["s2", "s1"] }, "Headline": "Marketer", "SectionTitles": { "summary": "About me" },
                  "Wording": { "s1": "Email campaigns" },
                  "Look": { "Font": "Sans", "TextSize": 11, "LineSpacing": "Tight", "Margins": "Narrow", "HeadingColor": "Navy" }
                }
              ]
            }
            """);

        var data = Assert.IsType<LoadResult.Loaded>(_store.Load()).Data;
        var resume = Assert.Single(data.Resumes);
        var shown = ResumeContent.From(data, resume);

        Assert.Same(resume, data.LastUsedResume);
        Assert.Equal(("My first resume", null), (resume.Name, resume.ChangedAt));
        Assert.Equal(("Marketer", ""), (shown.Profile.Headline, shown.Profile.Phone));
        Assert.Equal(["Skills", "About me"], shown.Sections.Select(section => section.Title));
        Assert.Equal(["Posters", "Email campaigns"], shown.Sections[0].Entries.Select(entry => entry.Text));
        Assert.Equal(
            new ResumeLook
            {
                Font = ResumeFont.Sans,
                TextSize = 11,
                LineSpacing = LineSpacing.Tight,
                Margins = Margins.Narrow,
                HeadingColor = HeadingColor.Navy,
            },
            shown.Look);

        // Saving it in the new shape keeps it the same too.
        _store.Save(data);
        Assert.Equivalent(data with { Version = SavedData.CurrentVersion }, Assert.IsType<LoadResult.Loaded>(_store.Load()).Data, strict: true);
    }

    [Fact]
    public void Information_saved_by_0_4_opens_with_the_look_it_had()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_store.FilePath, """
            {
              "Version": 4,
              "Profile": { "Name": "Alex Sample", "Headline": "", "Location": "", "Phone": "", "Email": "", "Links": [] },
              "Sections": [],
              "Resumes": [
                {
                  "Id": "first", "Name": "Content writer", "JobPosting": "Writer wanted", "ChangedAt": "2026-12-28T10:00:00+08:00",
                  "HiddenIds": [], "SectionOrder": [], "ItemOrder": {}, "Headline": null, "SectionTitles": {}, "Wording": {},
                  "Look": { "Font": "Sans", "TextSize": 11, "LineSpacing": "Tight", "Margins": "Narrow", "HeadingColor": "Navy" }
                }
              ],
              "LastUsedResumeId": "first"
            }
            """);

        var data = Assert.IsType<LoadResult.Loaded>(_store.Load()).Data;

        Assert.Equal(("Content writer", "Writer wanted"), (data.LastUsedResume.Name, data.LastUsedResume.JobPosting));
        Assert.Equal(
            new ResumeLook
            {
                Font = ResumeFont.Sans,
                TextSize = 11,
                LineSpacing = LineSpacing.Tight,
                Margins = Margins.Narrow,
                HeadingColor = HeadingColor.Navy,
                PaperSize = PaperSize.A4,
                NamePosition = TextPosition.Centered,
                NameInCapitals = true,
                TitlePosition = TextPosition.Left,
                TitlesInCapitals = true,
                TitlesHaveLines = true,
                OrganizationFirst = false,
            },
            data.LastUsedResume.Look);
    }

    [Fact]
    public void Information_saved_by_0_5_opens_with_the_look_it_had()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_store.FilePath, """
            {
              "Version": 5,
              "Profile": { "Name": "Alex Sample", "Headline": "", "Location": "", "Phone": "", "Email": "", "Links": [] },
              "Sections": [],
              "Resumes": [
                {
                  "Id": "first", "Name": "Content writer", "JobPosting": "", "ChangedAt": "2026-12-29T10:00:00+08:00",
                  "HiddenIds": [], "SectionOrder": [], "ItemOrder": {}, "Headline": null, "SectionTitles": {}, "Wording": {},
                  "Look": {
                    "Font": "Sans", "TextSize": 11, "LineSpacing": "Tight", "Margins": "Narrow", "HeadingColor": "Navy", "PaperSize": "Letter",
                    "NamePosition": "Left", "NameInCapitals": false, "TitlePosition": "Centered", "TitlesInCapitals": false,
                    "TitlesHaveLines": false, "OrganizationFirst": true
                  }
                }
              ],
              "LastUsedResumeId": "first"
            }
            """);

        var resume = Assert.IsType<LoadResult.Loaded>(_store.Load()).Data.LastUsedResume;

        Assert.Equal(
            Looks.LeastLikeOriginal with
            {
                TextSize = 11,
                LineSpacing = LineSpacing.Tight,
                Margins = Margins.Narrow,
                HeadingColor = HeadingColor.Navy,
                NameInBold = true,
                NameIsLarge = false,
                DatesOnLeft = false,
            },
            resume.Look);
        Assert.Empty(resume.InSideColumn);
    }

    [Fact]
    public void The_columns_are_the_same_after_saving()
    {
        var resume = new Resume { Id = "first" }.PutInSideColumn("skills", false).PutInSideColumn("education", true);
        _store.Save(new SavedData { Resumes = [resume] });

        Assert.Equal(resume.InSideColumn, Assert.IsType<LoadResult.Loaded>(_store.Load()).Data.Resumes[0].InSideColumn);
    }

    [Fact]
    public void Every_look_is_the_same_after_saving()
    {
        var resumes = Looks.All.Select((look, row) => new Resume { Id = $"{row}", Look = look });
        _store.Save(new SavedData { Resumes = [.. resumes] });

        Assert.Equal(Looks.All, Assert.IsType<LoadResult.Loaded>(_store.Load()).Data.Resumes.Select(resume => resume.Look));
    }

    [Fact]
    public void The_file_says_which_version_saved_it()
    {
        _store.Save(new SavedData { Version = 0 });

        var json = JsonNode.Parse(File.ReadAllText(_store.FilePath))!;
        Assert.Equal(SavedData.CurrentVersion, (int)json["Version"]!);
    }
}
