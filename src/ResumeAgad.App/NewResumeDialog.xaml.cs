using System.Windows;

namespace ResumeAgad.App;

/// <summary>Asks what to call a new resume.</summary>
public partial class NewResumeDialog : Window
{
    public NewResumeDialog() => InitializeComponent();

    /// <summary>What the user typed, which can be blank.</summary>
    public string ResumeName => NameBox.Text;

    private void Make_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
