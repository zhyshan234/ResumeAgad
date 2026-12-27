using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Shows the information one part at a time, beside a preview of all of it.</summary>
public partial class InformationScreen : UserControl
{
    private const double WidthForBothSides = 860;
    private const double WidthForMenuBesideForm = 560;

    private static readonly GridLength Hidden = new(0);
    private static readonly GridLength Shared = new(1, GridUnitType.Star);

    private SectionsPart? _sections;

    public InformationScreen() => InitializeComponent();

    public event Action? ExampleChosen;
    public event Action? BackUpChosen;
    public event Action? RestoreChosen;

    public void Open(EditSession session, bool isExample)
    {
        ExampleButton.Visibility = isExample ? Visibility.Collapsed : Visibility.Visible;
        SideMenu.SelectedIndex = 0;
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

    public void ShowPreview(PageLayout layout)
    {
        PageList.ItemsSource = layout.Pages;
        PageCount.Text = layout.IsBlank ? "What you enter shows here as you type."
            : layout.Pages.Count == 1 ? "1 page"
            : $"{layout.Pages.Count} pages";
    }

    private void BackUp_Click(object sender, RoutedEventArgs e) => BackUpChosen?.Invoke();

    private void Restore_Click(object sender, RoutedEventArgs e) => RestoreChosen?.Invoke();

    private void Example_Click(object sender, RoutedEventArgs e) => ExampleChosen?.Invoke();

    private void Screen_SizeChanged(object sender, SizeChangedEventArgs e) => ShowSides();

    private void SideMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // This also runs while the screen is being created, before the two sides exist.
        if (IsInitialized)
            ShowSides();
    }

    private void ShowSides()
    {
        var bothFit = ActualWidth >= WidthForBothSides;
        var previewChosen = SideMenu.SelectedIndex == 1;

        SideMenu.Visibility = bothFit ? Visibility.Collapsed : Visibility.Visible;
        ShowSide(FormSide, FormColumn, bothFit || !previewChosen);
        ShowSide(PreviewSide, PreviewColumn, bothFit || previewChosen);
    }

    // A hidden side is also collapsed, so the keyboard skips it.
    private static void ShowSide(UIElement side, ColumnDefinition column, bool show)
    {
        side.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        column.Width = show ? Shared : Hidden;
    }

    private void FormSide_SizeChanged(object sender, SizeChangedEventArgs e) =>
        DockPanel.SetDock(PartMenu, e.NewSize.Width >= WidthForMenuBesideForm ? Dock.Left : Dock.Top);
}
