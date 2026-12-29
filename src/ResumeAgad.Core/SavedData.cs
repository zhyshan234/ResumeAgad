using System.Text.Json.Serialization;

namespace ResumeAgad.Core;

/// <summary>Everything the app saves: the person's information and the resumes made from it.</summary>
public record SavedData
{
    /// <summary>Goes up when the saved shape changes, so older files can be recognized and converted.</summary>
    // Version 2 added Section.IsOn. Files from version 1 need no converting, because sections start turned on.
    // Version 3 added Resume.Look. Files from version 2 need no converting, because resumes start with the original look.
    // Version 4 added Resume.ChangedAt and LastUsedResumeId. Files from version 3 need no converting, because both can be unknown.
    // Version 5 added more choices to ResumeLook. Files from version 4 need no converting, because each one starts as it looked before.
    // Version 6 added designs to ResumeLook, and Resume.InSideColumn. Files from version 5 need no converting, for the same reason.
    public const int CurrentVersion = 6;

    public int Version { get; init; } = CurrentVersion;

    // A file that lacks any of these was not saved by the app, so it must not be opened as if it were empty.
    [JsonRequired] public Profile Profile { get; init; } = new();
    [JsonRequired] public ImmutableList<Section> Sections { get; init; } = [];
    [JsonRequired] public ImmutableList<Resume> Resumes { get; init; } = [];

    /// <summary>The resume that was opened or changed last, or null if none was yet. It may be deleted since.</summary>
    public string? LastUsedResumeId { get; init; }

    /// <summary>The resume to open. It is the first one until another is used.</summary>
    [JsonIgnore] public Resume LastUsedResume => FindResume(LastUsedResumeId) ?? Resumes[0];

    /// <summary>Whether anything is saved in the sections. Someone who has just started may have only their name.</summary>
    [JsonIgnore] public bool HasContent => Sections.Exists(section => !string.IsNullOrWhiteSpace(section.Text) || !section.Entries.IsEmpty);

    public Resume? FindResume(string? id) => Resumes.Find(resume => resume.Id == id);

    public SavedData AddSection(Section section) => this with { Sections = Sections.Add(section) };

    public SavedData ChangeSection(string id, Func<Section, Section> change) =>
        this with { Sections = [.. Sections.Select(section => section.Id == id ? change(section) : section)] };

    public SavedData DeleteSection(string id) => this with { Sections = Sections.RemoveAll(section => section.Id == id) };

    /// <summary>Adds a resume, either with no choices made, so it shows everything that is saved, or with the choices of another.</summary>
    /// <param name="name">What to call it. If this is blank, it gets a numbered name.</param>
    /// <param name="copyOf">The ID of the resume to copy, or null to start with everything.</param>
    public SavedData AddResume(string id, string name, DateTimeOffset now, string? copyOf = null)
    {
        name = string.IsNullOrWhiteSpace(name) ? NextNumberedName() : name.Trim();

        // A copy is for another job, so it does not keep the job posting.
        var start = FindResume(copyOf) ?? new Resume { Id = id };
        return this with { Resumes = Resumes.Add(start with { Id = id, Name = name, JobPosting = "", ChangedAt = now }) };
    }

    public SavedData DeleteResume(string id) => this with { Resumes = Resumes.RemoveAll(resume => resume.Id == id) };

    // Each of these numbers could be taken by one resume at most, so one of them is free.
    private string NextNumberedName() =>
        Enumerable.Range(Resumes.Count + 1, Resumes.Count + 1)
            .Select(number => $"Resume {number}")
            .First(name => Resumes.All(resume => resume.Label != name));

    public SavedData ChangeResume(string id, Func<Resume, Resume> change) =>
        this with { Resumes = [.. Resumes.Select(resume => resume.Id == id ? change(resume) : resume)] };
}
