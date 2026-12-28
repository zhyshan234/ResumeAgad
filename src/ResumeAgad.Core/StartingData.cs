namespace ResumeAgad.Core;

/// <summary>What someone has before they enter anything: the usual sections, all blank, and one resume.</summary>
public static class StartingData
{
    public static SavedData Create() => new()
    {
        Sections =
        [
            new Section { Id = "summary", Kind = SectionKind.Text, Title = "Summary" },
            new Section { Id = "education", Kind = SectionKind.Education, Title = "Education" },
            new Section { Id = "experience", Kind = SectionKind.Experience, Title = "Experience" },
            new Section { Id = "projects", Kind = SectionKind.Projects, Title = "Projects" },
            new Section { Id = "skills", Kind = SectionKind.Skills, Title = "Skills" },
            new Section { Id = "certs", Kind = SectionKind.Certificates, Title = "Achievements & Certifications" },
        ],

        // A resume with no choices made shows everything that is saved.
        Resumes = [new Resume { Id = "first", Name = "My first resume", ChangedAt = DateTimeOffset.Now }],
    };
}
