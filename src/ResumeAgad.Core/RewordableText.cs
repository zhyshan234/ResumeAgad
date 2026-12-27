namespace ResumeAgad.Core;

/// <summary>
/// A saved text that each resume can word in its own way. Facts such as job titles, employers, dates and degrees have
/// none of these, so they stay the same in every resume.
/// </summary>
public class RewordableText
{
    private readonly Func<Resume, string?> _read;
    private readonly Func<Resume, string?, Resume> _change;

    private RewordableText(string saved, Func<Resume, string?> read, Func<Resume, string?, Resume> change)
    {
        Saved = saved;
        _read = read;
        _change = change;
    }

    public string Saved { get; }

    public static RewordableText HeadlineOf(Profile profile) =>
        new(profile.Headline, resume => resume.Headline, (resume, text) => resume with { Headline = text });

    public static RewordableText TitleOf(Section section) => new(
        section.Title,
        resume => resume.SectionTitles.GetValueOrDefault(section.Id),
        (resume, text) => resume with
        {
            SectionTitles = text is null
                ? resume.SectionTitles.Remove(section.Id)
                : resume.SectionTitles.SetItem(section.Id, text),
        });

    /// <summary>The paragraph in a text section, such as a summary.</summary>
    public static RewordableText TextOf(Section section) => For(section.Id, section.Text);

    public static RewordableText SkillsOf(Entry skillGroup) => For(skillGroup.Id, skillGroup.Text);

    public static RewordableText TextOf(Point point) => For(point.Id, point.Text);

    private static RewordableText For(string id, string saved) => new(
        saved,
        resume => resume.Wording.GetValueOrDefault(id),
        (resume, text) => text is null ? resume.UseSavedWording(id) : resume.Reword(id, text));

    public bool IsRewordedIn(Resume resume) => _read(resume) is not null;

    public string In(Resume resume) => _read(resume) ?? Saved;

    /// <summary>Gives the resume its own wording. Typing the saved wording again is the same as going back to it.</summary>
    public Resume Reword(Resume resume, string text) => _change(resume, text == Saved ? null : text);

    public Resume UseSaved(Resume resume) => _change(resume, null);
}
