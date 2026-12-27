using System.IO;
using System.Windows;
using System.Windows.Controls;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

public partial class App : Application
{
    private static readonly char[] LineBreaks = ['\r', '\n'];

    // Lets the installer see that the app is open. The name must match AppMutex in installer/ResumeAgad.iss.
    private readonly Mutex _running;
    private readonly bool _isOnlyOne;

    private readonly DataStore _store = new(DataStore.DefaultFolder);

    public App() => _running = new Mutex(initiallyOwned: false, "ResumeAgad.Running", out _isOnlyOne);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        EventManager.RegisterClassHandler(typeof(TextBox), DataObject.PastingEvent, new DataObjectPastingEventHandler(JoinPastedLines));

        // Two open windows would each save over the other's changes.
        if (!_isOnlyOne)
        {
            MessageBox.Show(
                "ResumeAgad is already open. Use the window that is open, so your changes stay in one place.",
                "ResumeAgad is already open",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
        }
        else if (OpenSavedData() is { } data)
            new MainWindow(new EditSession(_store, data)).Show();
        else
            Shutdown();
    }

    // A box without line breaks would keep only the first line, and lose the rest of a sentence copied from a PDF.
    private static void JoinPastedLines(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(DataFormats.UnicodeText) is string text)
            e.DataObject = new DataObject(DataFormats.UnicodeText, string.Join(' ', text.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries)));
    }

    // Null means the app should close, and the message shown has said why.
    private SavedData? OpenSavedData()
    {
        try
        {
            return _store.Load() switch
            {
                LoadResult.Loaded loaded => loaded.Data,
                LoadResult.Damaged { NewestCopy: { } copy } => OfferCopy(copy),
                LoadResult.Damaged => OfferNewStart(),
                LoadResult.FromNewerVersion => ExplainNewerVersion(),
                _ => SampleData.Create(),
            };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"Windows did not let ResumeAgad use the file with your information:\n{_store.FilePath}\n\nIf the file is open in another program, close it there. Then open ResumeAgad again.",
                "Your information could not be opened",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return null;
        }
    }

    private SavedData? OfferCopy(SavedCopy copy)
    {
        var answer = MessageBox.Show(
            $"The file with your information is damaged or missing, but ResumeAgad kept a copy from {copy.SavedAt:f}.\n\nOpen that copy? Changes made after it will be missing. If you choose No, ResumeAgad closes and nothing is changed.",
            "Your information could not be opened",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes)
            return null;

        _store.SetAsideDamagedFile();
        _store.Save(copy.Data);
        return copy.Data;
    }

    private SavedData? OfferNewStart()
    {
        var answer = MessageBox.Show(
            $"The file with your information is damaged, and there is no copy that can be opened.\n\nStart again without it? The damaged file will be renamed and kept in this folder:\n{DataStore.DefaultFolder}\n\nIf you choose No, ResumeAgad closes and nothing is changed.",
            "Your information could not be opened",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes)
            return null;

        _store.SetAsideDamagedFile();
        return SampleData.Create();
    }

    private static SavedData? ExplainNewerVersion()
    {
        MessageBox.Show(
            "Your information was saved by a newer version of ResumeAgad, so this version cannot open it. The file has not been changed.\n\nInstall the newest version to use it:\ngithub.com/zhyshan234/ResumeAgad/releases",
            "Your information needs a newer version",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        return null;
    }
}
