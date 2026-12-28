namespace ResumeAgad.Core.Matching;

/// <summary>Reads the file that a user chose as an example. The file is not changed, copied or sent anywhere.</summary>
public static class ExampleFile
{
    public const int LargestSize = 20 * 1024 * 1024;

    // A PDF can have a few other bytes before this mark.
    private const int PdfMarkArea = 1024;

    /// <summary>Throws IOException or UnauthorizedAccessException when Windows cannot read the file.</summary>
    public static ExampleResult Read(string path)
    {
        // Sharing lets the file be read while it is open in another program.
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length > LargestSize)
            return new ExampleResult.NotRead("This file is over 20 MB. Try a smaller one.");

        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);

        return bytes.AsSpan(0, Math.Min(bytes.Length, PdfMarkArea)).IndexOf("%PDF-"u8) >= 0
            ? PdfExample.Read(bytes)
            : new ExampleResult.NotRead("This is not a PDF, or it is damaged. Choose a PDF file.");
    }
}
