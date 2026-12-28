using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Matching;

/// <summary>Works out what an example puts first in each job or degree, from the top of the first one in a section.</summary>
internal static partial class EntryOrder
{
    // A name and a title are on the first two rows. Text below them, or a longer one, describes the work.
    private const int Rows = 2;
    private const int LongestPart = 60;

    /// <summary>Whether the employer or school comes before the job title or degree, or null if the words do not show it.</summary>
    /// <param name="texts">The texts of one section, without its heading.</param>
    public static bool? IsOrganizationFirst(IEnumerable<PageText> texts)
    {
        var parts = texts
            .GroupBy(text => text.Place.Y)
            .Take(Rows)
            .SelectMany(row => row.OrderBy(text => text.Text.X))
            .Where(text => !text.Text.HasBullet)
            .SelectMany(text => Separator().Split(text.Text.Text))
            .Where(part => part.Length <= LongestPart && part.Any(char.IsLetter) && !PageText.IsDate(part))
            .ToList();

        // "University Registrar" is a job, so the words for titles count first.
        var title = parts.FindIndex(TitleWord().IsMatch);
        var organization = parts.FindIndex(part => OrganizationWord().IsMatch(part) && !TitleWord().IsMatch(part));

        // Most employers have a name without any of the words. It is still before the title if anything is.
        if (title >= 0)
            return title > 0;
        return organization >= 0 ? organization == 0 : null;
    }

    [GeneratedRegex(@"\s*[,|•·]\s*|\s+(?:at|[-–—])\s+", RegexOptions.IgnoreCase)]
    private static partial Regex Separator();

    // Job titles, then degrees.
    [GeneratedRegex(
        @"\b(engineer|developer|manager|assistant|associate|intern|trainee|analyst|specialist|designer|director|officer|lead|leader|clerk|cashier|nurse|aide|teacher|tutor|instructor|professor|lecturer|president|ceo|coordinator|consultant|administrator|supervisor|representative|agent|writer|editor|technician|programmer|inspector|accountant|bookkeeper|secretary|receptionist|registrar|librarian|researcher|scientist|architect|driver|cook|chef|barista|waiter|waitress|server|caregiver|electrician|mechanic|operator|crew|staff|head|founder|freelance|freelancer)\b"
            + @"|\b(bachelor|master|doctor|diploma|degree|ph\.?d|b\.?s\.?c?|b\.?a|m\.?s\.?c?|m\.?b\.?a|b\.?tech|major)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex TitleWord();

    [GeneratedRegex(
        @"\b(university|college|school|institute|academy|polytechnic|hospital|clinic|bank|hotel|restaurant|company|corporation|inc|corp|co|llc|ltd|group|agency|foundation|department|services|solutions|technologies)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex OrganizationWord();
}
