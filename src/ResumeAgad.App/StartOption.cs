using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>What a new resume can start from: the choices of another one, or everything if there is no ID.</summary>
public record StartOption(string Name, string? ResumeId)
{
    public static IReadOnlyList<StartOption> ListFor(IEnumerable<Resume> resumes) =>
    [
        new("Everything in My information", null),
        .. resumes.Select(resume => new StartOption($"A copy of {resume.Label}", resume.Id)),
    ];

    // Screen readers and typing a letter to jump to an option both use this.
    public override string ToString() => Name;
}
