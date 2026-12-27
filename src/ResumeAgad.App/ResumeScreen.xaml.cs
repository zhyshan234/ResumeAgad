using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Where the user picks what a resume shows, in what order and in what words. Nothing here changes their saved information.</summary>
public partial class ResumeScreen : UserControl
{
    // About as tall as the top of a choice. Scrolling to an open one in full could move its top out of view.
    private const double HeaderHeight = 60;

    private readonly ChoiceList _top;
    private readonly ChoiceList _sections;
    private EditSession? _session;
    private string _resumeId = "";

    public ResumeScreen()
    {
        InitializeComponent();
        _top = new ChoiceList(Change, move: null);
        _sections = new ChoiceList(Change, Move);
        TopList.ItemsSource = _top;
        SectionList.ItemsSource = _sections;
    }

    public void Open(EditSession session, Resume resume)
    {
        _session = session;
        _resumeId = resume.Id;

        // Another person's choices should not stay open.
        _top.Clear();
        _sections.Clear();
        ShowChoices(session.Data, resume);
        Side.ScrollToTop();
    }

    /// <summary>Makes the choices match the saved information and the resume.</summary>
    public void ShowChoices(SavedData data, Resume resume)
    {
        var all = ResumeContent.WithHidden(data, resume.WithSavedWording());
        _top.Show(Choosable.From(all.Profile, resume), resume);
        _sections.Show([.. all.Sections.Select(section => Choosable.From(section, resume))], resume);

        TopCard.Visibility = _top.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoSections.Visibility = _sections.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Scrolls to what undo or redo showed, hid, moved or reworded.</summary>
    public void Reveal(SavedData data, Resume before, Resume now)
    {
        var moved = IdsInOrder(data, before).Zip(IdsInOrder(data, now)).Where(ids => ids.First != ids.Second).Select(ids => ids.Second);
        var changed = before.HiddenIds.SymmetricExcept(now.HiddenIds).Union(moved).Union(Reworded(before, now));
        var choice = _top.Concat(_sections).Select(item => item.Reveal(changed)).FirstOrDefault(item => item is not null);
        if (choice is null)
            return;

        // What was just opened does not exist on the screen until it is laid out.
        UpdateLayout();
        if (FindElementFor(this, choice) is { } row)
            row.BringIntoView(new Rect(0, 0, row.ActualWidth, Math.Min(row.ActualHeight, HeaderHeight)));
    }

    private void Reword_Click(object sender, RoutedEventArgs e)
    {
        var button = (ToggleButton)sender;
        if (button.IsChecked != true)
            return;

        // The box does not exist until it is laid out.
        UpdateLayout();
        if (FindVisible<TextBox>(FindElementFor(this, (Choice)button.DataContext)!) is not { } box)
            return;

        box.Focus();
        box.CaretIndex = box.Text.Length;
    }

    private void UseSaved_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var choice = (Choice)button.Tag;
        ((Wording)button.DataContext).UseSaved();

        // The button goes away, so the focus moves to the pencil of the same choice.
        UpdateLayout();
        FindVisible<ToggleButton>(FindElementFor(this, choice)!, found => (string)found.Tag == "Pencil")?.Focus();
    }

    private void Change(Func<Resume, Resume> change, string? typingIn = null) =>
        _session?.ChangeResume(_resumeId, change, typingIn);

    private void Move(string id, string otherId) =>
        _session?.ChangeResume(_resumeId, resume => resume.MoveTo(id, otherId, _session.Data));

    private static IEnumerable<string> Reworded(Resume before, Resume now)
    {
        var texts = Changed(before.Wording, now.Wording).Concat(Changed(before.SectionTitles, now.SectionTitles));
        return before.Headline == now.Headline ? texts : texts.Append(ProfileDetail.Headline);

        static IEnumerable<string> Changed(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> now) =>
            before.Except(now).Concat(now.Except(before)).Select(text => text.Key);
    }

    // Every section, entry and point from top to bottom, including hidden ones.
    private static IEnumerable<string> IdsInOrder(SavedData data, Resume resume) =>
        ResumeContent.WithHidden(data, resume).Sections.SelectMany(section => section.Entries
            .SelectMany(entry => entry.Points.Select(point => point.Id).Prepend(entry.Id))
            .Prepend(section.Id));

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

    // A choice's template holds two copies of its controls, and one of them is hidden.
    private static T? FindVisible<T>(DependencyObject parent, Func<T, bool>? matches = null) where T : UIElement
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T { IsVisible: true } element && matches?.Invoke(element) != false)
                return element;
            if (FindVisible(child, matches) is { } found)
                return found;
        }

        return null;
    }
}
