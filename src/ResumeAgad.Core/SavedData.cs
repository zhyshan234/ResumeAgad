using System.Text.Json.Serialization;

namespace ResumeAgad.Core;

/// <summary>Everything the app saves: the person's information and the resumes made from it.</summary>
public record SavedData
{
    /// <summary>Goes up when the saved shape changes, so older files can be recognized and converted.</summary>
    // Version 2 added Section.IsOn. Files from version 1 need no converting, because sections start turned on.
    // Version 3 added Resume.Look. Files from version 2 need no converting, because resumes start with the original look.
    // Version 4 added Resume.ChangedAt and LastUsedResumeId. Files from version 3 need no converting, because both can be unknown.
    public const int CurrentVersion = 4;

    public int Version { get; init; } = CurrentVersion;

    // A file that lacks any of these was not saved by the app, so it must not be opened as if it were empty.
    [JsonRequired] public Profile Profile { get; init; } = new();
    [JsonRequired] public ImmutableList<Section> Sections { get; init; } = [];
    [JsonRequired] public ImmutableList<Resume> Resumes { get; init; } = [];

    /// <summary>The resume that was opened or changed last, or null if none was yet.</summary>
    public string? LastUsedResumeId { get; init; }

    /// <summary>The resume to open. It is the first one until another is used.</summary>
    [JsonIgnore] public Resume LastUsedResume => FindResume(LastUsedResumeId) ?? Resumes[0];

    public Resume? FindResume(string? id) => Resumes.Find(resume => resume.Id == id);

    public SavedData AddSection(Section section) => this with { Sections = Sections.Add(section) };

    public SavedData ChangeSection(string id, Func<Section, Section> change) =>
        this with { Sections = [.. Sections.Select(section => section.Id == id ? change(section) : section)] };

    public SavedData DeleteSection(string id) => this with { Sections = Sections.RemoveAll(section => section.Id == id) };

    /// <summary>Adds a resume with no choices made, so it shows everything that is saved.</summary>
    /// <param name="name">What to call it. If this is blank, it gets a numbered name.</param>
    public SavedData AddResume(string id, string name, DateTimeOffset now)
    {
        name = string.IsNullOrWhiteSpace(name) ? NextNumberedName() : name.Trim();
        return this with { Resumes = Resumes.Add(new Resume { Id = id, Name = name, ChangedAt = now }) };
    }

    // Each of these numbers could be taken by one resume at most, so one of them is free.
    private string NextNumberedName() =>
        Enumerable.Range(Resumes.Count + 1, Resumes.Count + 1)
            .Select(number => $"Resume {number}")
            .First(name => Resumes.All(resume => resume.Label != name));

    public SavedData ChangeResume(string id, Func<Resume, Resume> change) =>
        this with { Resumes = [.. Resumes.Select(resume => resume.Id == id ? change(resume) : resume)] };
}
