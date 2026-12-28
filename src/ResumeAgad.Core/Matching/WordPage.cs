namespace ResumeAgad.Core.Matching;

/// <summary>What has been placed on one page of a Word file.</summary>
internal class WordPage(double width, double height)
{
    /// <summary>Stands for black or white, whichever can be read on what is behind the letter.</summary>
    public const string ReadableColor = "";

    public double Width => width;

    public double Height => height;

    /// <summary>Where the text starts, below the header.</summary>
    public double Top { get; set; }

    public double LowestText { get; set; }

    public List<PageLetter> Letters { get; } = [];

    public List<PageArea> Areas { get; } = [];

    public List<(PageBox Box, string Color)> Lines { get; } = [];

    /// <summary>Drawings that text has to go around.</summary>
    public List<PageBox> Obstacles { get; } = [];

    public ExamplePage Read()
    {
        var drawings = new PageDrawings(Areas, Lines, []);
        return drawings.ReadPage(Width, Height, Letters
            .Where(letter => letter.X >= 0 && letter.X <= Width && letter.Y >= 0 && letter.Y <= Height)
            .Select(letter => letter.Color == ReadableColor ? letter with { Color = ColorOn(BehindOf(letter)) } : letter));

        string BehindOf(PageLetter letter) => drawings.ColorAt(letter.X, letter.Y - letter.Size * 0.35);
    }

    private static string ColorOn(string background) => WordValues.IsDark(background) ? ExampleText.White : "#000000";
}
