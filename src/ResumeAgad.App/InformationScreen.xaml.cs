using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Shows the information one part at a time.</summary>
public partial class InformationScreen : UserControl
{
    private const double WidthForMenuBesideForm = 560;

    private SectionsPart? _sections;

    public InformationScreen() => InitializeComponent();

    public event Action? ExampleChosen;
    public event Action? BackUpChosen;
    public event Action? RestoreChosen;

    public void Open(EditSession session, bool isExample)
    {
        ExampleButton.Visibility = isExample ? Visibility.Collapsed : Visibility.Visible;
        FormSide.ScrollToTop();

        // The example is not kept, so there is nothing to back up, and a restore into it would be lost.
        _sections = isExample ? new SectionsPart(session) : new SectionsPart(session, new BackupPart());

        // The menu leaves out sections that are off, and follows them as they are turned on and off.
        PartMenu.ItemsSource = new ListCollectionView(_sections.AllParts)
        {
            Filter = part => ((InformationPart)part).IsInMenu,
            IsLiveFiltering = true,
            LiveFilteringProperties = { nameof(InformationPart.IsInMenu) },
        };
        PartMenu.SelectedIndex = 0;
    }

    /// <summary>Puts the cursor in the first box of the form.</summary>
    public void FocusForm()
    {
        // The boxes do not exist until the form is laid out.
        UpdateLayout();
        PartForm.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    /// <summary>Shows the information after undo, redo or a restore, and opens the part where something changed.</summary>
    public void ShowChange(SavedData before, SavedData now)
    {
        var hadFocus = FormSide.IsKeyboardFocusWithin;

        if (_sections?.Show(before, now) is { } changed)
            PartMenu.SelectedItem = changed;

        // The box or button that had the focus may be gone, or the menu may have moved to another part.
        UpdateLayout();
        if (PartMenu.IsKeyboardFocusWithin)
            (PartMenu.ItemContainerGenerator.ContainerFromItem(PartMenu.SelectedItem) as UIElement)?.Focus();
        else if (hadFocus && !FormSide.IsKeyboardFocusWithin)
            FormSide.Focus();

        // New text puts the cursor at the start, but people go on typing at the end.
        if (Keyboard.FocusedElement is TextBox box)
            box.CaretIndex = box.Text.Length;
    }

    private void BackUp_Click(object sender, RoutedEventArgs e) => BackUpChosen?.Invoke();

    private void Restore_Click(object sender, RoutedEventArgs e) => RestoreChosen?.Invoke();

    private void Example_Click(object sender, RoutedEventArgs e) => ExampleChosen?.Invoke();

    private void FormSide_SizeChanged(object sender, SizeChangedEventArgs e) =>
        DockPanel.SetDock(PartMenu, e.NewSize.Width >= WidthForMenuBesideForm ? Dock.Left : Dock.Top);
}
