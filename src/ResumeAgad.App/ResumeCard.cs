using ResumeAgad.Core;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.App;

/// <summary>What the list shows about one resume.</summary>
public record ResumeCard(string Id, string Name, string PageCount, string LastChanged, Page FirstPage, bool CanDelete)
{
    public static ResumeCard From(SavedData data, Resume resume)
    {
        var layout = ResumeLayout.Create(ResumeContent.From(data, resume));
        return new ResumeCard(
            resume.Id,
            resume.Label,
            layout switch
            {
                { IsBlank: true } => "Nothing on it yet",
                { Pages.Count: 1 } => "1 page",
                _ => $"{layout.Pages.Count} pages",
            },
            resume.ChangedAt is { } time
                ? $"Changed {time.LocalDateTime:MMM d, yyyy, h:mm tt}"
                : "Changed in an earlier version of the app",
            layout.Pages[0],
            CanDelete: data.Resumes.Count > 1);
    }
}
