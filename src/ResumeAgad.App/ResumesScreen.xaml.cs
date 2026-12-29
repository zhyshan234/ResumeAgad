using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>Lists every resume, so the user can open, copy or delete one, or make another.</summary>
public partial class ResumesScreen : UserControl
{
    private int _deletedIndex;

    public ResumesScreen() => InitializeComponent();

    /// <summary>Passes on the ID of the resume to copy, or null for one that starts with everything.</summary>
    public event Action<string?>? NewChosen;

    /// <summary>Asks to follow the layout of an example.</summary>
    public event Action? MatchChosen;

    /// <summary>Passes on the ID of the resume to open.</summary>
    public event Action<string>? OpenChosen;

    /// <summary>Passes on the ID of the resume to delete.</summary>
    public event Action<string>? DeleteChosen;

    /// <summary>Asks to bring back the resume that was just deleted.</summary>
    public event Action? UndoChosen;

    public void Show(SavedData data)
    {
        CardList.ItemsSource = data.Resumes.Select(resume => ResumeCard.From(data, resume)).ToList();

        // After any other change, undo would no longer bring back the deleted resume.
        DeletedMessage.Visibility = Visibility.Collapsed;
    }

    /// <summary>Says which resume was just deleted, beside a button to undo it.</summary>
    public void ShowDeleted(string name)
    {
        DeletedText.Text = $"Deleted “{name}”. My information stays the same.";
        DeletedMessage.Visibility = Visibility.Visible;

        // Makes screen readers read the message out.
        UIElementAutomationPeer.CreatePeerForElement(DeletedText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    /// <summary>Scrolls to a resume, such as one that redo brought back.</summary>
    public void Reveal(string id)
    {
        // The cards do not exist on the screen until they are laid out.
        UpdateLayout();
        var card = CardList.Items.Cast<ResumeCard>().First(card => card.Id == id);
        ((FrameworkElement)CardList.ItemContainerGenerator.ContainerFromItem(card)).BringIntoView();
    }

    /// <summary>Puts the focus back where the user left to match an example.</summary>
    public void FocusMatch() => MatchButton.Focus();

    private void New_Click(object sender, RoutedEventArgs e) => NewChosen?.Invoke(null);

    private void Match_Click(object sender, RoutedEventArgs e) => MatchChosen?.Invoke();

    private void Copy_Click(object sender, RoutedEventArgs e) => NewChosen?.Invoke(CardOf(sender).Id);

    private void Open_Click(object sender, RoutedEventArgs e) => Open(sender);

    private void Page_Click(object sender, MouseButtonEventArgs e) => Open(sender);

    private void Open(object sender) => OpenChosen?.Invoke(CardOf(sender).Id);

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var card = CardOf(sender);
        _deletedIndex = CardList.Items.IndexOf(card);
        DeleteChosen?.Invoke(card.Id);

        // The focus goes to the resume that took this one's place, or the last one.
        FocusCard(Math.Min(_deletedIndex, CardList.Items.Count - 1));
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        UndoChosen?.Invoke();
        FocusCard(_deletedIndex);
    }

    private void FocusCard(int index)
    {
        // The cards do not exist on the screen until they are laid out.
        UpdateLayout();
        ((UIElement)CardList.ItemContainerGenerator.ContainerFromIndex(index))
            .MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private static ResumeCard CardOf(object sender) => (ResumeCard)((FrameworkElement)sender).DataContext;
}
