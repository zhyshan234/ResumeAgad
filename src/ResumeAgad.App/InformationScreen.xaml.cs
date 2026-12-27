using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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

    public InformationScreen() => InitializeComponent();

    public void Open(EditSession session)
    {
        // The menu leaves out sections that are off, and follows them as they are turned on and off.
        PartMenu.ItemsSource = new ListCollectionView(new SectionsPart(session).AllParts)
        {
            Filter = part => ((InformationPart)part).IsInMenu,
            IsLiveFiltering = true,
            LiveFilteringProperties = { nameof(InformationPart.IsInMenu) },
        };
        PartMenu.SelectedIndex = 0;
    }

    public void ShowPreview(PageLayout layout)
    {
        PageList.ItemsSource = layout.Pages;
        PageCount.Text = layout.Pages.Count == 1 ? "1 page" : $"{layout.Pages.Count} pages";
    }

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
