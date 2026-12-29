using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using ResumeAgad.Core.Matching;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

public partial class MainWindow : Window
{
    private const double WidthForLogoAndName = 860;
    private const double WidthForTabsBesideTools = 720;
    private const double WidthForBothSides = 860;

    private static readonly GridLength Hidden = new(0);
    private static readonly GridLength Shared = new(1, GridUnitType.Star);

    private static readonly TimeSpan PauseBeforeSaving = TimeSpan.FromSeconds(0.5);
    private static readonly TimeSpan PauseBeforeRetrying = TimeSpan.FromSeconds(5);

    // A resume with no choices made shows everything that is saved. It is the preview beside My information.
    private static readonly Resume Everything = new() { Id = "" };

    private readonly DataStore _store;
    private readonly DispatcherTimer _saveTimer = new();

    // The user's own information, or null until they start. It stays here while they look at the example.
    private EditSession? _own;

    // What the window shows: the user's own information or the example.
    private EditSession _session;
    private PageLayout _layout;

    // Matching an example takes the place of the list of resumes until the user goes back.
    private bool _isMatching;

    /// <param name="saved">The user's saved information, or null if they have none yet.</param>
    public MainWindow(DataStore store, SavedData? saved)
    {
        InitializeComponent();

        _store = store;
        _saveTimer.Tick += (_, _) => SaveChanges();

        if (saved is not null)
            _own = new EditSession(store, saved);

        // Without saved information, the welcome screen covers the example until the user chooses.
        Open(_own ?? NewExample());
        ShowWelcome(_own is null);

        // People who are still entering their information go on with that.
        if (saved?.LastUsedResumeId is not null)
            EditorTab.IsSelected = true;
    }

    private bool ShowsExample => _session != _own;

    private bool ShowsEditor => EditorTab.IsSelected;

    private bool ShowsResumes => ResumesTab.IsSelected;

    private bool ShowsMatch => ShowsResumes && _isMatching;

    // The resume that is open in the editor.
    private Resume Resume => _session.Data.LastUsedResume;

    private static EditSession NewExample() => new(store: null, SampleData.Create());

    private void OpenOwn()
    {
        _own ??= new EditSession(_store, StartingData.Create());
        Open(_own);
        ShowWelcome(false);
        Information.FocusForm();
    }

    private void OpenExample()
    {
        if (_own?.HasUnsavedChanges == true)
            SaveChanges();

        Open(NewExample());
        ShowWelcome(false);
        Information.FocusForm();
    }

    private void Own_Click(object sender, RoutedEventArgs e) => OpenOwn();

    [MemberNotNull(nameof(_session), nameof(_layout))]
    private void Open(EditSession session)
    {
        if (_session is not null)
            _session.Changed -= Session_Changed;

        _session = session;
        _session.Changed += Session_Changed;

        Information.Open(session, ShowsExample);
        Editor.Open(session, Resume);
        Posting.Show(session, Resume);
        InformationTab.IsSelected = true;
        EditSideTab.IsSelected = PreviewTab.IsSelected = true;
        ForgetMatch();
        ShowScreen();
        SavedMessage.Text = session.HasUnsavedChanges ? "Not saved" : "";
    }

    private void ShowWelcome(bool show)
    {
        Welcome.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        ScreenMenu.Visibility = Tools.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        ExampleMessage.Visibility = ShowsExample && !show ? Visibility.Visible : Visibility.Collapsed;
        OwnButton.Content = _own is null ? "Start with my _own" : "Back to my _own";
        ShowScreen();
        ArrangeHeader();
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e) => ArrangeHeader();

    // In a narrow window, the tabs and tools need the room more than the logo and name, which the title bar also shows.
    private void ArrangeHeader()
    {
        LogoAndName.Visibility = ActualWidth >= WidthForLogoAndName || Welcome.Visibility == Visibility.Visible
            ? Visibility.Visible
            : Visibility.Collapsed;
        DockPanel.SetDock(ScreenMenu, ActualWidth >= WidthForTabsBesideTools ? Dock.Left : Dock.Top);
    }

    private void OpenEditor()
    {
        EditorTab.IsSelected = true;
        EditorTab.Focus();
    }

    private void OpenResume(string id)
    {
        _session.OpenResume(id);
        ShowOpenedResume();
    }

    private void MakeResume(string? copyOf)
    {
        var dialog = new NewResumeDialog(_session.Data.Resumes, copyOf) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        _session.AddResume(dialog.ResumeName, dialog.CopyOf);
        ShowOpenedResume();
    }

    private void OpenMatch()
    {
        _isMatching = true;
        ShowScreen();
        Match.FocusStart();
    }

    private void CloseMatch()
    {
        ForgetMatch();
        ShowScreen();
        Resumes.FocusMatch();
    }

    private void MakeMatchedResume(LayoutMatch match, string name, string? copyOf)
    {
        ForgetMatch();
        var before = _session.Data;
        _session.AddResume(match, name, copyOf);

        // It can add sections or turn them on, so the forms have to follow.
        Information.ShowChange(before, _session.Data);
        ShowOpenedResume();
    }

    private void ForgetMatch()
    {
        _isMatching = false;
        Match.Clear();
    }

    private void DeleteResume(string id)
    {
        var name = _session.Data.FindResume(id)!.Label;
        _session.DeleteResume(id);
        Resumes.ShowDeleted(name);
    }

    private void ShowOpenedResume()
    {
        EditSideTab.IsSelected = PreviewTab.IsSelected = true;
        Preview.ScrollToTop();
        OpenEditor();
    }

    private void ScreenMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // This also runs while the window is being created, before the screens exist.
        if (IsInitialized)
            ShowScreen();
    }

    [MemberNotNull(nameof(_layout))]
    private void ShowScreen()
    {
        var isWelcome = Welcome.Visibility == Visibility.Visible;
        Match.Visibility = ShowsMatch && !isWelcome ? Visibility.Visible : Visibility.Collapsed;
        Resumes.Visibility = ShowsResumes && !ShowsMatch && !isWelcome ? Visibility.Visible : Visibility.Collapsed;
        Work.Visibility = ShowsResumes || isWelcome ? Visibility.Collapsed : Visibility.Visible;
        Editor.Visibility = PdfButton.Visibility = ShowsEditor ? Visibility.Visible : Visibility.Collapsed;
        Information.Visibility = ShowsEditor ? Visibility.Collapsed : Visibility.Visible;

        // My information has no job posting.
        PostingSideTab.Visibility = ShowsEditor ? Visibility.Visible : Visibility.Collapsed;
        if (InformationTab.IsSelected && PostingSideTab.IsSelected)
            EditSideTab.IsSelected = true;

        ShowSides();
        ShowPreview();
        ShowUndoAndRedo();
    }

    private void Work_SizeChanged(object sender, SizeChangedEventArgs e) => ShowSides();

    private void SideMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized)
            return;

        // The menu beside the editor follows, so the same thing shows after the window is made wider.
        if (!EditSideTab.IsSelected)
            (PostingSideTab.IsSelected ? PostingTab : PreviewTab).IsSelected = true;
        ShowSides();
    }

    private void ReadMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized)
            return;

        if (!EditSideTab.IsSelected)
            (PostingTab.IsSelected ? PostingSideTab : PreviewSideTab).IsSelected = true;
        ShowSides();
    }

    private bool BothSidesFit => Work.ActualWidth >= WidthForBothSides;

    private void ShowSides()
    {
        var bothFit = BothSidesFit;
        var editChosen = EditSideTab.IsSelected;
        var showsPosting = ShowsEditor && PostingTab.IsSelected;

        SideMenu.Visibility = bothFit ? Visibility.Collapsed : Visibility.Visible;
        ReadMenu.Visibility = bothFit && ShowsEditor ? Visibility.Visible : Visibility.Collapsed;
        Posting.Visibility = showsPosting ? Visibility.Visible : Visibility.Collapsed;
        Preview.Visibility = showsPosting ? Visibility.Collapsed : Visibility.Visible;
        ShowSide(EditSide, EditColumn, bothFit || editChosen);
        ShowSide(ReadSide, ReadColumn, bothFit || !editChosen);
    }

    // A hidden side is also collapsed, so the keyboard skips it.
    private static void ShowSide(UIElement side, ColumnDefinition column, bool show)
    {
        side.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        column.Width = show ? Shared : Hidden;
    }

    private void Session_Changed()
    {
        Editor.ShowChoices(_session.Data, Resume);
        Posting.Show(_session, Resume);
        ShowPreview();
        ShowUndoAndRedo();

        if (ShowsExample)
            return;

        // Starting the timer again on every change means it saves once the user stops typing for a moment.
        SavedMessage.Text = "Saving…";
        StartSaveTimer(PauseBeforeSaving);
    }

    private void ShowUndoAndRedo()
    {
        // Corrections to an example are not saved, so undoing here would change something the user cannot see.
        UndoButton.IsEnabled = _session.CanUndo && !ShowsMatch;
        RedoButton.IsEnabled = _session.CanRedo && !ShowsMatch;
    }

    private void Undo_Click(object sender, RoutedEventArgs e) => Undo();

    private void Redo_Click(object sender, RoutedEventArgs e) => Step(_session.Redo, RedoButton, UndoButton);

    private void Undo() => Step(_session.Undo, UndoButton, RedoButton);

    private void Step(Action undoOrRedo, Button button, Button otherButton)
    {
        if (ShowsMatch)
            return;

        var buttonHadFocus = button.IsKeyboardFocused;
        var before = _session.Data;
        undoOrRedo();

        // The keys still work when there is nothing to undo or redo.
        if (_session.Data == before)
            return;

        ShowChange(before);

        // After the last step the button turns off, and a button that is off cannot keep the focus.
        if (buttonHadFocus && !button.IsEnabled)
            otherButton.Focus();
    }

    // Goes to the screen where something changed after undo, redo or a restore.
    private void ShowChange(SavedData before)
    {
        var now = _session.Data;
        var hadFocus = EditSide.IsKeyboardFocusWithin || Posting.IsKeyboardFocusWithin || Resumes.IsKeyboardFocusWithin;
        Information.ShowChange(before, now);

        // Making a resume from an example can also change the sections. A restore replaces the profile too.
        var isAboutResume = before.Profile == now.Profile && before.Resumes.Count != now.Resumes.Count;
        if (!isAboutResume && (before.Profile != now.Profile || before.Sections != now.Sections))
        {
            InformationTab.IsSelected = true;
        }
        else if (before.FindResume(Resume.Id) is { } old && before.Resumes.Count == now.Resumes.Count)
        {
            EditorTab.IsSelected = true;
            if (old.JobPosting != Resume.JobPosting)
            {
                ShowPosting();
            }
            else
            {
                // In a narrow window, the job posting covers the editor.
                if (PostingSideTab.IsSelected)
                    EditSideTab.IsSelected = true;
                Editor.Reveal(now, old, Resume);
            }
        }
        else
        {
            // A resume was added or taken away.
            if (_isMatching)
            {
                ForgetMatch();
                ShowScreen();
            }
            ResumesTab.IsSelected = true;
            if (now.Resumes.Find(resume => before.FindResume(resume.Id) is null) is { } added)
                Resumes.Reveal(added.Id);
        }

        // The screen that had the focus may be hidden now, or a menu may have moved to another tab.
        FrameworkElement side = ShowsResumes ? Resumes : EditSide.IsVisible ? EditSide : Posting;
        var focusStayed = side.IsKeyboardFocusWithin || Posting is { IsVisible: true, IsKeyboardFocusWithin: true };
        if (new[] { ScreenMenu, SideMenu, ReadMenu }.FirstOrDefault(menu => menu.IsKeyboardFocusWithin) is { } menu)
            ((UIElement)menu.SelectedItem).Focus();
        else if (hadFocus && !focusStayed)
            side.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private void ShowPosting()
    {
        PostingTab.IsSelected = true;
        if (!BothSidesFit)
            PostingSideTab.IsSelected = true;
    }

    [MemberNotNull(nameof(_layout))]
    private void ShowPreview()
    {
        if (ShowsMatch)
            Match.Show(_session.Data);
        else if (ShowsResumes)
            Resumes.Show(_session.Data);

        _layout = ResumeLayout.Create(ResumeContent.From(_session.Data, ShowsEditor ? Resume : Everything with { Look = Resume.Look }));
        Preview.Show(_layout, title: ShowsEditor ? Resume.Label : null);
    }

    private void StartSaveTimer(TimeSpan pause)
    {
        _saveTimer.Stop();
        _saveTimer.Interval = pause;
        _saveTimer.Start();
    }

    private bool SaveChanges()
    {
        _saveTimer.Stop();
        var saved = _own is null || _own.TrySave();

        // The example is not saved, so it must not look as if it were.
        if (!ShowsExample)
            SavedMessage.Text = saved ? "Saved" : "Not saved";

        if (saved)
        {
            NotSavedMessage.Visibility = Visibility.Collapsed;
        }
        else
        {
            StartSaveTimer(PauseBeforeRetrying);
            ShowNotSavedMessage();
        }

        return saved;
    }

    private void ShowNotSavedMessage()
    {
        if (NotSavedMessage.IsVisible)
            return;

        NotSavedMessage.Visibility = Visibility.Visible;

        // Makes screen readers read the message out.
        UIElementAutomationPeer.CreatePeerForElement(NotSavedText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void TryAgain_Click(object sender, RoutedEventArgs e) => SaveChanges();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (_own is not { HasUnsavedChanges: true } || SaveChanges())
            return;

        var answer = MessageBox.Show(
            this,
            "Your latest changes could not be saved. If you close ResumeAgad now, they will be lost.\n\nClose it anyway?",
            "Your changes are not saved",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        e.Cancel = answer != MessageBoxResult.Yes;
    }

    private void BackUp()
    {
        if (_own is not null && BackupDialogs.Save(this, _own.Data) is { } fileName)
            SavedMessage.Text = $"Saved {fileName}";
    }

    private void Restore()
    {
        if (BackupDialogs.Open(this, replacesInformation: _own is not null) is not { } backup)
            return;

        // On the welcome screen there is nothing to replace yet, so undoing the restore leads to an empty start.
        if (_own is null)
            OpenOwn();

        var before = _session.Data;
        _session.Restore(backup);
        ShowChange(before);
    }

    private void SaveAsPdf_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save as PDF",
            // With the extension added here, a period in a name such as "St. Luke's" is not taken for the start of one.
            FileName = ResumePdf.SuggestFileName(_session.Data.Profile.Name, Resume.Name) + ".pdf",
            Filter = "PDF file (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
        };
        if (dialog.ShowDialog(this) != true)
            return;

        SavedMessage.Text = "";
        var fileName = Path.GetFileName(dialog.FileName);
        var pdf = ResumePdf.Create(_layout, title: Path.GetFileNameWithoutExtension(fileName));

        try
        {
            File.WriteAllBytes(dialog.FileName, pdf);
            SavedMessage.Text = $"Saved {fileName}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                this,
                $"{fileName} was not saved.\n\nIf the file is open in another program, close it there and try again. You can also save it in another folder or with another name.",
                "The PDF was not saved",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
