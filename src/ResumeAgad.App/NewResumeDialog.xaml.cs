using System.Windows;
using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>Asks what to call a new resume, and whether it starts as a copy of another.</summary>
public partial class NewResumeDialog : Window
{
    /// <param name="resumes">The resumes that can be copied.</param>
    /// <param name="copyOf">The ID of the resume to suggest copying, or null to suggest starting with everything.</param>
    public NewResumeDialog(IEnumerable<Resume> resumes, string? copyOf)
    {
        InitializeComponent();

        StartOption[] options =
        [
            new("Everything in My information", null),
            .. resumes.Select(resume => new StartOption($"A copy of {resume.Label}", resume.Id)),
        ];
        StartBox.ItemsSource = options;
        StartBox.SelectedItem = options.First(option => option.ResumeId == copyOf);
    }

    /// <summary>What the user typed, which can be blank.</summary>
    public string ResumeName => NameBox.Text;

    /// <summary>The ID of the resume to copy, or null to start with everything.</summary>
    public string? CopyOf => ((StartOption)StartBox.SelectedItem).ResumeId;

    private void Make_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private record StartOption(string Name, string? ResumeId)
    {
        // Screen readers and typing a letter to jump to an option both use this.
        public override string ToString() => Name;
    }
}
