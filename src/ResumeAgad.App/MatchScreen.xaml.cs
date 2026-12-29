using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using ResumeAgad.Core.Matching;

namespace ResumeAgad.App;

/// <summary>Where the user chooses an example, then checks and corrects what the app found in it. Nothing here is saved.</summary>
public partial class MatchScreen : UserControl
{
    private const double WidthForBothSides = 860;

    private readonly IReadOnlyList<LookChoice> _pageLook = LookChoice.CreateForPage();
    private readonly IReadOnlyList<LookChoice> _headingLook = LookChoice.CreateForHeadings();
    private SavedData _data = new();

    // What was found, or empty until an example is read.
    private IReadOnlyList<MatchRow> _rows = [];
    private ResumeLook _look = new();

    // Goes up with every file, so a slow one that finishes after another was chosen is not shown.
    private int _reading;

    public MatchScreen()
    {
        InitializeComponent();
        PageLookList.ItemsSource = _pageLook;
        HeadingLookList.ItemsSource = _headingLook;
        foreach (var choice in AllLook)
        {
            choice.Picked += option =>
            {
                _look = option.Choose(_look);
                ShowPreview();
            };
        }

        Clear();
    }

    public event Action? BackChosen;

    private IEnumerable<LookChoice> AllLook => _pageLook.Concat(_headingLook);

    private bool HasFound => _rows.Count > 0;

    /// <summary>Forgets the example.</summary>
    public void Clear()
    {
        _reading++;
        _rows = [];
        ChooseButton.Content = "_Choose a PDF or Word file";
        EditSide.ScrollToTop();
        Preview.ScrollToTop();
        StatusCard.Visibility = Visibility.Collapsed;
        ShowFound();
    }

    public void FocusStart()
    {
        // The button does not exist on the screen until it is laid out.
        UpdateLayout();
        ChooseButton.Focus();
    }

    /// <summary>Uses the information as it is now, which can change while an example is open.</summary>
    public void Show(SavedData data)
    {
        _data = data;
        if (!HasFound)
            return;

        foreach (var row in _rows)
            row.ShowOptions(data);
        ShowPreview();
    }

    private async Task Read(string path)
    {
        Clear();
        var reading = _reading;
        var fileName = Path.GetFileName(path);
        ShowStatus($"Reading {fileName}…");

        // A long file can take a few seconds, and the window should keep working.
        var (found, problem) = await Task.Run(() => Find(path));
        if (reading != _reading)
            return;

        if (found is null)
        {
            ShowStatus($"{fileName} could not be used. {problem}", isProblem: true);
            return;
        }

        var match = LayoutMatch.From(found.Layout, _data);
        _look = match.Look;
        _rows = [.. match.Sections.Select(section => new MatchRow(section, ShowPreview))];
        foreach (var choice in AllLook)
            choice.Show(_look);
        ChooseButton.Content = "_Choose another file";
        Show(_data);
        ShowFound();
        ShowStatus(Describe(fileName, found));
    }

    private static (FoundExample? Found, string Problem) Find(string path)
    {
        try
        {
            switch (ExampleFile.Read(path))
            {
                case ExampleResult.Read { Example: var example }:
                    return LayoutFinder.Find(example) switch
                    {
                        LayoutResult.Found found => (new FoundExample(found.Layout, example.HasMorePages), ""),
                        LayoutResult.NotFound notFound => (null, notFound.Message),
                        var other => throw new NotSupportedException($"{other}"),
                    };

                case ExampleResult.NotRead notRead:
                    return (null, notRead.Message);

                case var other:
                    throw new NotSupportedException($"{other}");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return (null, "Windows did not let ResumeAgad read it. If the file is open in another program, close it there and try again.");
        }
    }

    private static string Describe(string fileName, FoundExample found)
    {
        var layout = found.Layout;
        List<string> parts = [$"This is what the app found in {fileName}. Correct anything that looks wrong. Your saved information stays the same."];
        if (found.HasMorePages)
            parts.Add($"Only the first {ExampleFile.MostPages} pages were read.");
        if (layout.HasTwoColumns)
            parts.Add("The example has two columns. Your resume gets one, because software that employers use can mix up the text of two. The sections of the main column come first.");
        if (layout.TextSize < ResumeLook.TextSizes[0])
            parts.Add($"The example's text is very small, at {layout.TextSize} pt. Your resume gets {layout.Look.TextSize} pt, so it is easier to read.");
        return string.Join("\n\n", parts);
    }

    private void ShowStatus(string text, bool isProblem = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = (Brush)FindResource(isProblem ? "AlertBrush" : "InkBrush");
        StatusCard.Visibility = Visibility.Visible;

        // Makes screen readers read the message out.
        UIElementAutomationPeer.CreatePeerForElement(StatusText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void ShowPreview()
    {
        var match = new LayoutMatch([.. _rows.Select(row => row.Section)], _look);

        // An empty page would not show the layout, so people without information yet see it with a made-up person's.
        var hasOwn = _data.HasContent;
        var content = match.ContentFrom(hasOwn ? _data : SampleData.CreateFor(_data));
        Preview.Show(
            ResumeLayout.Create(content),
            hasOwn ? "Your information in this layout" : "A made-up person, until you add your own information");

        foreach (var (index, row) in _rows.Index())
            row.ShowNote(NoteFor(match, index, content));
    }

    private static string NoteFor(LayoutMatch match, int index, ResumeContent content)
    {
        var section = match.Sections[index];
        if (!section.IsUsed)
            return "";
        if (match.IsRepeated(index))
            return "A heading above already uses this section, so this one is left out. Choose another section for one of them.";
        return content.Sections.Exists(shown => shown.Id == section.SectionId)
            ? ""
            : "Nothing is saved for this yet, so the preview leaves it out.";
    }

    private void ShowFound()
    {
        SectionList.ItemsSource = _rows;
        FoundSide.Visibility = HasFound ? Visibility.Visible : Visibility.Collapsed;
        EditSideTab.IsSelected = true;
        ShowSides();
    }

    private void Screen_SizeChanged(object sender, SizeChangedEventArgs e) => ShowSides();

    private void SideMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // This also runs while the screen is being created, before its parts exist.
        if (IsInitialized)
            ShowSides();
    }

    private void ShowSides()
    {
        var bothFit = ActualWidth >= WidthForBothSides;
        var showsEdit = !HasFound || bothFit || EditSideTab.IsSelected;
        var showsPreview = HasFound && (bothFit || !EditSideTab.IsSelected);

        SideMenu.Visibility = HasFound && !bothFit ? Visibility.Visible : Visibility.Collapsed;
        ShowSide(EditSide, EditColumn, showsEdit);
        ShowSide(ReadSide, ReadColumn, showsPreview);
    }

    // A hidden side is also collapsed, so the keyboard skips it.
    private static void ShowSide(UIElement side, ColumnDefinition column, bool show)
    {
        side.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        column.Width = show ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
    }

    private async void Choose_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose an example",
            Filter = "PDF or Word file (*.pdf;*.docx)|*.pdf;*.docx|All files (*.*)|*.*",
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            await Read(dialog.FileName);
    }

    private void Back_Click(object sender, RoutedEventArgs e) => BackChosen?.Invoke();

    // The boxes for typing handle drags in their own way, so the screen looks at them first.
    private void Screen_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;

        e.Effects = DroppedFile(e) is null ? DragDropEffects.None : DragDropEffects.Copy;
        e.Handled = true;
    }

    private async void Screen_Drop(object sender, DragEventArgs e)
    {
        if (DroppedFile(e) is not { } path)
            return;

        e.Handled = true;
        Window.GetWindow(this)?.Activate();
        await Read(path);
    }

    // Null when something else is dropped, or more than one file.
    private static string? DroppedFile(DragEventArgs e) => e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths ? paths[0] : null;

    private record FoundExample(ExampleLayout Layout, bool HasMorePages);
}
