using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

public partial class MainWindow : Window
{
    private const double WidthForLogoAndName = 580;

    private static readonly TimeSpan PauseBeforeSaving = TimeSpan.FromSeconds(0.5);
    private static readonly TimeSpan PauseBeforeRetrying = TimeSpan.FromSeconds(5);

    // A resume with no choices made shows everything that is saved.
    private static readonly Resume Everything = new() { Id = "" };

    private readonly DataStore _store;
    private readonly DispatcherTimer _saveTimer = new();

    // The user's own information, or null until they start. It stays here while they look at the example.
    private EditSession? _own;

    // What the window shows: the user's own information or the example.
    private EditSession _session;
    private PageLayout _layout;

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
    }

    private bool ShowsExample => _session != _own;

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
        ShowPreview();
        ShowUndoAndRedo();
        SavedMessage.Text = session.HasUnsavedChanges ? "Not saved" : "";
    }

    private void ShowWelcome(bool show)
    {
        Welcome.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        Information.Visibility = Tools.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        ExampleMessage.Visibility = ShowsExample && !show ? Visibility.Visible : Visibility.Collapsed;
        OwnButton.Content = _own is null ? "Start with my _own" : "Back to my _own";
        ShowLogoAndName();
    }

    // In a narrow window, the saved message needs the room more than the logo and name, which the title bar also shows.
    private void Window_SizeChanged(object sender, SizeChangedEventArgs e) => ShowLogoAndName();

    private void ShowLogoAndName() =>
        LogoAndName.Visibility = ActualWidth >= WidthForLogoAndName || Welcome.Visibility == Visibility.Visible
            ? Visibility.Visible
            : Visibility.Collapsed;

    private void Session_Changed()
    {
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
        UndoButton.IsEnabled = _session.CanUndo;
        RedoButton.IsEnabled = _session.CanRedo;
    }

    private void Undo_Click(object sender, RoutedEventArgs e) => Step(_session.Undo, UndoButton, RedoButton);

    private void Redo_Click(object sender, RoutedEventArgs e) => Step(_session.Redo, RedoButton, UndoButton);

    private void Step(Action undoOrRedo, Button button, Button otherButton)
    {
        var buttonHadFocus = button.IsKeyboardFocused;
        var before = _session.Data;
        undoOrRedo();
        Information.ShowChange(before, _session.Data);

        // After the last step the button turns off, and a button that is off cannot keep the focus.
        if (buttonHadFocus && !button.IsEnabled)
            otherButton.Focus();
    }

    [MemberNotNull(nameof(_layout))]
    private void ShowPreview()
    {
        _layout = ResumeLayout.Create(ResumeContent.From(_session.Data, Everything));
        Information.ShowPreview(_layout);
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
        Information.ShowChange(before, _session.Data);
    }

    private void SaveAsPdf_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save as PDF",
            FileName = ResumePdf.SuggestFileName(_session.Data.Profile.Name, Everything.Name),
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
