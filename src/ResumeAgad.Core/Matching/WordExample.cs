using DocumentFormat.OpenXml.Packaging;

namespace ResumeAgad.Core.Matching;

/// <summary>Reads the text of a Word file with its style, and works out about where Word shows it.</summary>
internal static class WordExample
{
    // Far more than any resume has. A small damaged file could otherwise grow until the memory is full.
    private const long MostCharacters = 10_000_000;

    public static ExampleResult Read(byte[] bytes)
    {
        Example example;
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var file = WordprocessingDocument.Open(
                stream, isEditable: false, new OpenSettings { MaxCharactersInPart = MostCharacters });
            if (file.MainDocumentPart is not { } document)
                return CannotOpen();

            example = WordLayout.Create(document);
        }
        catch (Exception)
        {
            // The library throws many kinds of exceptions for damaged files, and does not list them.
            return CannotOpen();
        }

        return ExampleFile.HasTooLittleText(example)
            ? new ExampleResult.NotRead(
                "This Word file has almost no text to read. Its text may be in a picture. Try another file.")
            : new ExampleResult.Read(example);
    }

    private static ExampleResult.NotRead CannotOpen() =>
        new("This Word file could not be opened. It may be damaged, or another kind of file.");
}
