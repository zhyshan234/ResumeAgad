using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Matching;

/// <summary>A text of an example with where it is in the file.</summary>
internal partial record PageText(ExampleText Text, ExampleRow Row, int Page, double PageWidth)
{
    /// <summary>Compares places from top to bottom, over all pages.</summary>
    public (int Page, double Y, double X) Place => (Page, Text.Y, Text.X);

    public bool HasDate => IsDate(Text.Text);

    // Two years, as in 2018 - 2022, look like a phone number.
    public bool HasContactDetail => Address().IsMatch(Text.Text) || (PhoneNumber().IsMatch(Text.Text) && !HasDate);

    public static bool IsDate(string text) => Date().IsMatch(text);

    public static ImmutableList<PageText> AllIn(Example example) =>
        [.. example.Pages.SelectMany((page, number) => page.Rows.SelectMany(
            row => row.Texts.Select(text => new PageText(text, row, number, page.Width))))];

    /// <summary>The value that most letters have, such as the size of ordinary text.</summary>
    public static T MostCommon<T>(IEnumerable<PageText> texts, Func<ExampleText, T> valueOf) where T : notnull =>
        texts.GroupBy(text => valueOf(text.Text)).MaxBy(group => group.Sum(text => text.Text.Text.Length))!.Key;

    [GeneratedRegex(@"\b(19|20)\d\d\b|\bpresent\b|\b\d{1,2}/(\d\d)?\d\d\b", RegexOptions.IgnoreCase)]
    private static partial Regex Date();

    // An email or web address.
    [GeneratedRegex(@"@|https?:|www\.")]
    private static partial Regex Address();

    [GeneratedRegex(@"\+?\(?\d[\d ()-]{7,}")]
    private static partial Regex PhoneNumber();
}
