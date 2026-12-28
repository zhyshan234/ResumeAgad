using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>Lists every resume, so the user can open one or make another.</summary>
public partial class ResumesScreen : UserControl
{
    public ResumesScreen() => InitializeComponent();

    public event Action? NewChosen;

    /// <summary>Passes on the ID of the resume to open.</summary>
    public event Action<string>? OpenChosen;

    public void Show(SavedData data) =>
        CardList.ItemsSource = data.Resumes.Select(resume => ResumeCard.From(data, resume)).ToList();

    /// <summary>Scrolls to a resume, such as one that redo brought back.</summary>
    public void Reveal(string id)
    {
        // The cards do not exist on the screen until they are laid out.
        UpdateLayout();
        var card = CardList.Items.Cast<ResumeCard>().First(card => card.Id == id);
        ((FrameworkElement)CardList.ItemContainerGenerator.ContainerFromItem(card)).BringIntoView();
    }

    private void New_Click(object sender, RoutedEventArgs e) => NewChosen?.Invoke();

    private void Open_Click(object sender, RoutedEventArgs e) => Open(sender);

    private void Page_Click(object sender, MouseButtonEventArgs e) => Open(sender);

    private void Open(object sender) => OpenChosen?.Invoke(((ResumeCard)((FrameworkElement)sender).DataContext).Id);
}
