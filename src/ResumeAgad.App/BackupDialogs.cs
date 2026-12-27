using System.IO;
using System.Windows;
using Microsoft.Win32;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Asks where to save a backup or which one to restore, and explains when that does not work.</summary>
public static class BackupDialogs
{
    private const string Filter = "ResumeAgad backup (*.json)|*.json";

    /// <returns>The name of the saved file, or null if none was saved.</returns>
    public static string? Save(Window owner, SavedData data)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save a backup",
            FileName = Backup.SuggestFileName(DateTime.Today),
            Filter = Filter,
            DefaultExt = ".json",
        };
        if (dialog.ShowDialog(owner) != true)
            return null;

        var fileName = Path.GetFileName(dialog.FileName);
        try
        {
            Backup.Save(dialog.FileName, data);
            return fileName;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Warn(
                owner,
                "The backup was not saved",
                $"{fileName} was not saved.\n\nCheck that the disk is connected and not full, or save the backup in another folder.");
            return null;
        }
    }

    /// <param name="replacesInformation">Whether the user has information that a restore would replace. If so, they are asked first.</param>
    /// <returns>What is in the backup, or null if it should not be restored.</returns>
    public static SavedData? Open(Window owner, bool replacesInformation)
    {
        var dialog = new OpenFileDialog { Title = "Restore a backup", Filter = Filter };
        if (dialog.ShowDialog(owner) != true)
            return null;

        var fileName = Path.GetFileName(dialog.FileName);
        if (Read(owner, dialog.FileName, fileName) is not { } backup)
            return null;

        return !replacesInformation || AgreesToReplace(owner, fileName) ? backup : null;
    }

    private static SavedData? Read(Window owner, string path, string fileName)
    {
        try
        {
            switch (Backup.Load(path))
            {
                case LoadResult.Loaded loaded:
                    return loaded.Data;

                case LoadResult.FromNewerVersion:
                    Warn(
                        owner,
                        "The backup needs a newer version",
                        $"{fileName} was saved by a newer version of ResumeAgad, so this version cannot restore it. Your information has not been changed.\n\nInstall the newest version to use it:\ngithub.com/zhyshan234/ResumeAgad/releases");
                    return null;

                default:
                    Warn(
                        owner,
                        "This is not a ResumeAgad backup",
                        $"{fileName} is not a ResumeAgad backup, or it is damaged. Your information has not been changed.\n\nChoose a file that you saved with “Save a backup”.");
                    return null;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Warn(
                owner,
                "The backup could not be opened",
                $"Windows did not let ResumeAgad read {fileName}. Your information has not been changed.\n\nIf the file is open in another program, close it there and try again.");
            return null;
        }
    }

    private static bool AgreesToReplace(Window owner, string fileName) =>
        MessageBox.Show(
            owner,
            $"Replace all the information you have here with what is in {fileName}?\n\nYou can undo this until you close ResumeAgad.",
            "Restore this backup?",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;

    private static void Warn(Window owner, string title, string message) =>
        MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
}
