using System.IO;
using System.Windows;
using Microsoft.Win32;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.App;

public partial class MainWindow : Window
{
    private readonly PageLayout _layout;
    private readonly string _suggestedFileName;

    public MainWindow(SavedData data)
    {
        InitializeComponent();

        // A resume with no choices made shows everything.
        var resume = data.Resumes.FirstOrDefault() ?? new Resume { Id = "" };
        _layout = ResumeLayout.Create(ResumeContent.From(data, resume));
        _suggestedFileName = ResumePdf.SuggestFileName(data.Profile.Name, resume.Name);
        PageList.ItemsSource = _layout.Pages;
    }

    private void SaveAsPdf_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save as PDF",
            FileName = _suggestedFileName,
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
