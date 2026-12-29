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

/// <summary>Where the user chooses an example, then checks and corrects what the app found in it. Nothing is saved until they make a resume from it.</summary>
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
            choice.Picked += option => ChangeLook(option.Choose(_look));
        }

        Clear();
    }

    public event Action? BackChosen;

    /// <summary>Passes on the corrected layout, the name to give the resume, and the ID of the resume to start from, or null for everything.</summary>
    public event Action<LayoutMatch, string, string?>? MakeChosen;

    private IEnumerable<LookChoice> AllLook => _pageLook.Concat(_headingLook);

    private bool HasFound => _rows.Count > 0;

    private LayoutMatch Match => new([.. _rows.Select(row => row.Section)], _look);

    private string? CopyOf => (StartBox.SelectedItem as StartOption)?.ResumeId;

    /// <summary>Forgets the example and what was chosen for the resume.</summary>
    public void Clear()
    {
        ForgetExample();
        NameBox.Clear();
        StartBox.SelectedIndex = 0;
    }

    private void ForgetExample()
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

    private void ChangeLook(ResumeLook look)
    {
        var addsSide = _look.SideColumn == SideColumn.None && look.SideColumn != SideColumn.None;
        _look = look;

        // An example with one column does not say what goes in a second one.
        if (addsSide && _rows.All(row => !row.IsInSide))
        {
            foreach (var row in _rows)
            {
                row.IsInSide = _data.Sections.Find(section => section.Id == row.Section.SectionId) is { } saved
                    && Resume.IsUsuallyInSideColumn(saved.Kind);
            }
        }

        // Some lists only matter with a choice from another one.
        foreach (var choice in AllLook)
            choice.Show(look);
        ShowPreview();
    }

    /// <summary>Uses the information as it is now, which can change while an example is open.</summary>
    public void Show(SavedData data)
    {
        _data = data;
        if (!HasFound)
            return;

        foreach (var row in _rows)
            row.ShowOptions(data);
        ShowStartOptions();
        ShowPreview();
    }

    private async Task Read(string path)
    {
        ForgetExample();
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
        var headingAbove = "";
        _rows = [.. match.Sections.Select(section =>
        {
            if (!section.SharesHeading)
                headingAbove = section.Title;
            return new MatchRow(section, headingAbove, ShowPreview);
        })];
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
        List<string> parts = [$"This is what the app found in {fileName}. Correct anything that looks wrong, then choose Make resume at the end."];
        if (found.HasMorePages)
            parts.Add($"Only the first {ExampleFile.MostPages} pages were read.");
        if (layout.Look.SideColumn != SideColumn.None)
            parts.Add("The example has two columns, so your resume gets two. Some software that employers use mixes up the text of two columns. To be safe, choose One under Columns.");
        else if (layout is { HasTwoColumns: true, Look.ContactBesideName: false })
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

    // Resumes can be renamed while an example is open.
    private void ShowStartOptions()
    {
        // People without information yet have nothing to choose between.
        StartPart.Visibility = _data.HasContent ? Visibility.Visible : Visibility.Collapsed;

        var options = StartOption.ListFor(_data.Resumes);
        if (StartBox.ItemsSource is IEnumerable<StartOption> shown && shown.SequenceEqual(options))
            return;

        var copyOf = CopyOf;
        StartBox.ItemsSource = options;
        StartBox.SelectedItem = options.FirstOrDefault(option => option.ResumeId == copyOf) ?? options[0];
    }

    private void ShowPreview()
    {
        var match = Match;

        // An empty page would not show the layout, so people without information yet see it with a made-up person's.
        var hasOwn = _data.HasContent;
        var content = match.ContentFrom(hasOwn ? _data : SampleData.CreateFor(_data), hasOwn ? CopyOf : null);
        Preview.Show(
            ResumeLayout.Create(content),
            hasOwn ? "Your information in this layout" : "A made-up person, until you add your own information");

        foreach (var row in _rows)
            row.ShowSide(_look.SideColumn != SideColumn.None);
        foreach (var (index, row) in _rows.Index())
            row.ShowNote(NoteFor(match, index, content));

        var leftOut = match.LeftOut(_data).ConvertAll(section => string.IsNullOrWhiteSpace(section.Title) ? "New section" : section.Title.Trim());
        LeftOutText.Text = $"The example has no heading for these saved sections, so your resume leaves them out: {string.Join(", ", leftOut)}. To show one, pick it under Filled with, or tick it in the Editor later.";
        LeftOutText.Visibility = leftOut.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
    }

    private string NoteFor(LayoutMatch match, int index, ResumeContent content)
    {
        var section = match.Sections[index];
        if (!section.IsUsed)
            return "";
        if (match.IsRepeated(index))
            return "A heading above already uses this section, so this one is left out. Choose another section for one of them.";
        if (_data.Sections.Find(saved => saved.Id == section.SectionId) is not { } saved)
            return "This is a new section. Making the resume adds it to My information, where you can fill it in.";

        List<string> notes = [];
        if (section is { SharesHeading: true, Title: "" })
            notes.Add("This goes under the same heading. Type a heading here to give it its own.");
        if (!saved.IsOn)
            notes.Add("This section is off in My information. Making the resume turns it on, but your other resumes still leave it out.");
        if (!content.Sections.Exists(shown => shown.Id == saved.Id))
        {
            notes.Add(saved is { Text: "", Entries.IsEmpty: true }
                ? "Nothing is saved for this yet, so the preview leaves it out."
                : "The resume you start from hides everything in this, so the preview leaves it out.");
        }

        return string.Join(" ", notes);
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

    private void StartBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // The list has no choice for a moment while its options are replaced.
        if (HasFound && StartBox.SelectedItem is not null)
            ShowPreview();
    }

    private void Make_Click(object sender, RoutedEventArgs e) =>
        MakeChosen?.Invoke(Match, NameBox.Text, _data.HasContent ? CopyOf : null);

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
