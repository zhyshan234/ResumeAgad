using System.Text;

namespace ResumeAgad.Core.Matching;

/// <summary>Reads the file that a user chose as an example. The file is not changed, copied or sent anywhere.</summary>
public static class ExampleFile
{
    public const int LargestSize = 20 * 1024 * 1024;

    // The first pages show the layout. Later ones only take time.
    internal const int MostPages = 4;

    // A scan can still have a few letters, such as a page number or the name of the scanning app.
    private const int FewestLetters = 80;

    // A PDF can have a few other bytes before this mark.
    private const int PdfMarkArea = 1024;

    // Older Office files start with this. So do newer ones with a password, which hold the locked file inside.
    private static ReadOnlySpan<byte> OldOfficeMark => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    /// <summary>Throws IOException or UnauthorizedAccessException when Windows cannot read the file.</summary>
    public static ExampleResult Read(string path)
    {
        // Sharing lets the file be read while it is open in another program.
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (file.Length > LargestSize)
            return new ExampleResult.NotRead("This file is over 20 MB. Try a smaller one.");

        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);

        if (bytes.AsSpan(0, Math.Min(bytes.Length, PdfMarkArea)).IndexOf("%PDF-"u8) >= 0)
            return PdfExample.Read(bytes);

        // A .docx file is a zip file.
        if (bytes.AsSpan().StartsWith("PK"u8))
            return WordExample.Read(bytes);

        if (bytes.AsSpan().StartsWith(OldOfficeMark))
        {
            if (HasPart(bytes, "EncryptedPackage"))
                return new ExampleResult.NotRead("This file has a password. Save a copy without one and try again.");
            if (HasPart(bytes, "WordDocument"))
                return new ExampleResult.NotRead("This is an older Word file. Open it in Word, save it as .docx and try again.");
        }

        return new ExampleResult.NotRead(
            "This is not a PDF or a Word .docx file, or it is damaged. Choose a PDF or a .docx file.");
    }

    internal static bool HasTooLittleText(Example example) =>
        example.Pages.SelectMany(page => page.Rows).SelectMany(row => row.Texts).Sum(text => text.Text.Length) < FewestLetters;

    private static bool HasPart(byte[] bytes, string name) =>
        bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(name)) >= 0;
}
