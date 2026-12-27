using System.Text.Json.Serialization;

namespace ResumeAgad.Core;

/// <summary>Everything the app saves: the person's information and the resumes made from it.</summary>
public record SavedData
{
    /// <summary>Goes up when the saved shape changes, so older files can be recognized and converted.</summary>
    // Version 2 added Section.IsOn. Files from version 1 need no converting, because sections start turned on.
    // Version 3 added Resume.Look. Files from version 2 need no converting, because resumes start with the original look.
    public const int CurrentVersion = 3;

    public int Version { get; init; } = CurrentVersion;

    // A file that lacks any of these was not saved by the app, so it must not be opened as if it were empty.
    [JsonRequired] public Profile Profile { get; init; } = new();
    [JsonRequired] public ImmutableList<Section> Sections { get; init; } = [];
    [JsonRequired] public ImmutableList<Resume> Resumes { get; init; } = [];

    public SavedData AddSection(Section section) => this with { Sections = Sections.Add(section) };

    public SavedData ChangeSection(string id, Func<Section, Section> change) =>
        this with { Sections = [.. Sections.Select(section => section.Id == id ? change(section) : section)] };

    public SavedData DeleteSection(string id) => this with { Sections = Sections.RemoveAll(section => section.Id == id) };

    public SavedData ChangeResume(string id, Func<Resume, Resume> change) =>
        this with { Resumes = [.. Resumes.Select(resume => resume.Id == id ? change(resume) : resume)] };
}
