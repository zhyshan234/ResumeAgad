using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Where the user picks what a resume shows. Nothing here changes their saved information.</summary>
public partial class ResumeScreen : UserControl
{
    // About as tall as the top of a choice. Scrolling to an open one in full could move its top out of view.
    private const double HeaderHeight = 60;

    private readonly ObservableCollection<Choice> _links = [];
    private readonly ObservableCollection<Choice> _sections = [];
    private EditSession? _session;
    private string _resumeId = "";

    public ResumeScreen()
    {
        InitializeComponent();
        LinkList.ItemsSource = _links;
        SectionList.ItemsSource = _sections;
    }

    public void Open(EditSession session, Resume resume)
    {
        _session = session;
        _resumeId = resume.Id;

        // Another person's choices should not stay open.
        _links.Clear();
        _sections.Clear();
        ShowChoices(session.Data, resume);
        Side.ScrollToTop();
    }

    /// <summary>Makes the tick boxes match the saved information and the resume.</summary>
    public void ShowChoices(SavedData data, Resume resume)
    {
        var all = ResumeContent.WithHidden(data, resume);
        _links.Show([.. all.Profile.Links.Select(Choosable.From)], resume, Choose);
        _sections.Show([.. all.Sections.Select(Choosable.From)], resume, Choose);

        LinksCard.Visibility = _links.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoSections.Visibility = _sections.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Scrolls to what undo or redo showed or hid.</summary>
    public void Reveal(Resume before, Resume now)
    {
        var changed = before.HiddenIds.SymmetricExcept(now.HiddenIds);
        var choice = _links.Concat(_sections).Select(item => item.Reveal(changed)).FirstOrDefault(item => item is not null);
        if (choice is null)
            return;

        // What was just opened does not exist on the screen until it is laid out.
        UpdateLayout();
        if (FindElementFor(this, choice) is { } row)
            row.BringIntoView(new Rect(0, 0, row.ActualWidth, Math.Min(row.ActualHeight, HeaderHeight)));
    }

    private void Choose(string id, bool show) =>
        _session?.ChangeResume(_resumeId, resume => show ? resume.Show(id) : resume.Hide(id));

    // Everything inside a choice's row shares its data, so the first element found is the whole row.
    private static FrameworkElement? FindElementFor(DependencyObject parent, Choice choice)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is FrameworkElement element && element.DataContext == choice)
                return element;
            if (FindElementFor(child, choice) is { } found)
                return found;
        }

        return null;
    }
}
