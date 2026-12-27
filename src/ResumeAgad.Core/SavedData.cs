namespace ResumeAgad.Core;

/// <summary>Everything the app saves: the person's information and the resumes made from it.</summary>
public record SavedData
{
    /// <summary>Goes up when the saved shape changes, so older files can be recognized and converted.</summary>
    public const int CurrentVersion = 1;

    public int Version { get; init; } = CurrentVersion;
    public Profile Profile { get; init; } = new();
    public ImmutableList<Section> Sections { get; init; } = [];
    public ImmutableList<Resume> Resumes { get; init; } = [];
}
