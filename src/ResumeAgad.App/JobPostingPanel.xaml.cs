using System.Windows;
using System.Windows.Controls;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Where the user pastes the job posting a resume is for, and reads it while they edit.</summary>
public partial class JobPostingPanel : UserControl
{
    private EditSession? _session;
    private string _resumeId = "";

    public JobPostingPanel() => InitializeComponent();

    /// <summary>Shows the job posting of the resume that is open in the editor.</summary>
    public void Show(EditSession session, Resume resume)
    {
        var isSame = session == _session && resume.Id == _resumeId;

        // These come first, so that filling the box does not change another resume.
        _session = session;
        _resumeId = resume.Id;

        Heading.Text = $"Job posting for {resume.Label}";
        if (Box.Text != resume.JobPosting)
        {
            // Undo and redo should not take the user back to the start.
            var caret = isSame ? Math.Min(Box.CaretIndex, resume.JobPosting.Length) : 0;
            Box.Text = resume.JobPosting;
            Box.CaretIndex = caret;
        }

        if (!isSame)
            Side.ScrollToTop();
    }

    private void Box_TextChanged(object sender, TextChangedEventArgs e)
    {
        EmptyText.Visibility = Box.Text == "" ? Visibility.Visible : Visibility.Collapsed;

        // The text is already the same when it was filled in from the resume.
        if (_session?.Data.FindResume(_resumeId) is { } resume && resume.JobPosting != Box.Text)
            _session.ChangeJobPosting(_resumeId, Box.Text);
    }
}
