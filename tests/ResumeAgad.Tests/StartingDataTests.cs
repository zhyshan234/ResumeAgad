using ResumeAgad.Core;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.Tests;

public class StartingDataTests
{
    private static readonly SavedData Data = StartingData.Create();

    [Fact]
    public void The_usual_sections_are_there_and_turned_on()
    {
        Assert.Equal(
            ["Summary", "Education", "Experience", "Projects", "Skills", "Achievements & Certifications"],
            Data.Sections.Select(section => section.Title));
        Assert.All(Data.Sections, section => Assert.True(section.IsOn));
    }

    [Fact]
    public void Nothing_is_filled_in()
    {
        Assert.Equivalent(new Profile(), Data.Profile, strict: true);
        Assert.All(Data.Sections, section => Assert.True(section.Text == "" && section.Entries.IsEmpty));
        Assert.True(ResumeLayout.Create(ResumeContent.From(Data, Data.Resumes[0])).IsBlank);
    }

    [Fact]
    public void Its_one_resume_shows_everything_that_is_entered()
    {
        var link = new ProfileLink { Id = "link", Url = "sam.example.com" };
        var point = new Point { Id = "point", Text = "Served 40 tables a day." };
        var data = Data with { Profile = new Profile { Name = "Sam Sample", Links = [link] } };
        foreach (var section in Data.Sections)
        {
            var entry = new Entry { Id = section.Id + " entry", Title = "Waiter", Points = [point] };
            data = data.ChangeSection(section.Id, saved => saved.Kind == SectionKind.Text
                ? saved with { Text = "Friendly waiter." }
                : saved.AddEntry(entry));
        }

        var content = ResumeContent.From(data, Assert.Single(data.Resumes));

        Assert.Equivalent(data.Profile, content.Profile, strict: true);
        Assert.Equivalent(data.Sections, content.Sections, strict: true);
        Assert.False(ResumeLayout.Create(content).IsBlank);
    }
}
