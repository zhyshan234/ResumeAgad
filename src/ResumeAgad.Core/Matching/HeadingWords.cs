using System.Text.RegularExpressions;

namespace ResumeAgad.Core.Matching;

/// <summary>Knows the words that resumes use in headings, and which section each belongs to.</summary>
internal static partial class HeadingWords
{
    private const int FewestSpacedLetters = 4;

    // When a heading has words of more than one topic, the topic that is higher here wins: Volunteer Experience is about
    // volunteering, and Language Skills about languages.
    private static readonly ImmutableList<(ExampleTopic Topic, ImmutableHashSet<string> Words)> Topics =
    [
        Topic(ExampleTopic.Volunteering, "volunteer volunteering volunteerism community outreach"),
        Topic(ExampleTopic.Skills, "programming coding"),
        Topic(ExampleTopic.Languages, "language languages"),
        Topic(ExampleTopic.Publications, "publication publications papers presentations talks conferences"),
        Topic(ExampleTopic.Projects, "project projects portfolio"),
        Topic(ExampleTopic.Skills, "skill skills competencies competences competency expertise technology technologies tools software proficiency proficiencies strengths abilities"),
        Topic(ExampleTopic.Certificates, "certification certifications certificate certificates award awards grants scholarship scholarships achievement achievements accomplishment accomplishments honor honors honour honours recognition recognitions license licenses licensure eligibility training trainings seminar seminars workshop workshops"),
        Topic(ExampleTopic.References, "reference references referee referees"),
        Topic(ExampleTopic.Interests, "interest interests hobby hobbies"),
        Topic(ExampleTopic.Organizations, "organization organizations organisation organisations affiliation affiliations membership memberships leadership extracurricular extracurriculars curricular activities involvement involvements"),
        Topic(ExampleTopic.Courses, "course courses coursework"),
        Topic(ExampleTopic.Summary, "summary profile objective objectives about overview introduction bio biography statement goal goals highlights"),
        Topic(ExampleTopic.Education, "education educational academics schooling qualification qualifications attainment"),
        Topic(ExampleTopic.Experience, "experience experiences employment internship internships ojt work working job jobs history"),
        Topic(ExampleTopic.Publications, "research"),
        Topic(ExampleTopic.Contact, "contact contacts address links website websites"),
    ];

    // These only name a topic together with another word, as in Academic Background or Personal Information.
    private static readonly ImmutableList<(ExampleTopic Topic, ImmutableHashSet<string> Words)> WeakTopics =
    [
        Topic(ExampleTopic.Education, "academic"),
        Topic(ExampleTopic.Certificates, "development"),
        Topic(ExampleTopic.Experience, "professional career"),
        Topic(ExampleTopic.Skills, "technical knowledge"),
        Topic(ExampleTopic.Contact, "personal"),
    ];

    // Words that can be in a heading of any topic.
    private static readonly ImmutableHashSet<string> OtherWords = Split(
        "a and or of the my me in on for & additional other key core main major relevant related selected notable recent current past previous general special specialized specific areas area field background information info details data section received attended taken completed won clinical teaching industry independent side open source soft hard computer digital transferable character formal co extra non");

    private static readonly ImmutableList<string> LongestFirst =
        [.. Topics.Concat(WeakTopics).SelectMany(topic => topic.Words).Union(OtherWords).OrderByDescending(word => word.Length)];

    /// <summary>The topic of a heading, or null when it has a word that is not known or no word that names a topic.</summary>
    public static ExampleTopic? TopicOf(string title)
    {
        // A heading such as Skills & Languages is about the first of the two.
        var parts = PartsOf(title);
        var all = parts.SelectMany(words => words).ToList();

        if (string.Join(' ', all).StartsWith("on the job", StringComparison.Ordinal))
            return ExampleTopic.Experience;
        if (!all.All(LongestFirst.Contains))
            return null;

        return parts.Select(words => FirstIn(Topics, words)).FirstOrDefault(topic => topic is not null)
            ?? (all.Count > 1 ? FirstIn(WeakTopics, all) : null);
    }

    /// <summary>The other topics of a heading that joins more than one, such as Certificates in Education and Certifications.</summary>
    public static ImmutableList<ExampleTopic> OtherTopicsOf(string title) => TopicOf(title) is { } first
        ? [.. PartsOf(title).Select(words => FirstIn(Topics, words)).OfType<ExampleTopic>().Distinct()
            .Where(topic => topic != first && topic != ExampleTopic.Contact)]
        : [];

    private static List<List<string>> PartsOf(string title) =>
        [.. Separator().Split(title.ToLowerInvariant())
            .Select(part => Word().Matches(part).Select(word => word.Value).ToList())
            .Where(words => words.Count > 0)];

    /// <summary>
    /// The heading without what is around its words, such as a number or a colon. Letters typed with spaces between them, as in
    /// S K I L L S, become words again.
    /// </summary>
    public static string Clean(string text)
    {
        var title = Continued().Replace(Number().Replace(text, ""), "");
        title = Edges().Replace(title, "");
        return title.Count(char.IsLetter) >= FewestSpacedLetters && title.Split(' ').All(part => part.Length == 1)
            ? JoinLetters(title.Replace(" ", ""))
            : title;
    }

    private static string JoinLetters(string letters) => WordsIn(letters) is { } words ? string.Join(' ', words) : letters;

    // Null when the letters are not all words that are known.
    private static ImmutableList<string>? WordsIn(string letters)
    {
        if (letters == "")
            return [];

        foreach (var word in LongestFirst.Where(word => letters.StartsWith(word, StringComparison.OrdinalIgnoreCase)))
        {
            if (WordsIn(letters[word.Length..]) is { } rest)
                return rest.Insert(0, letters[..word.Length]);
        }

        return null;
    }

    private static ExampleTopic? FirstIn(
        ImmutableList<(ExampleTopic Topic, ImmutableHashSet<string> Words)> topics, List<string> words) =>
        topics.Where(topic => words.Any(topic.Words.Contains)).Select(topic => (ExampleTopic?)topic.Topic).FirstOrDefault();

    private static (ExampleTopic, ImmutableHashSet<string>) Topic(ExampleTopic topic, string words) => (topic, Split(words));

    private static ImmutableHashSet<string> Split(string words) => [.. words.Split(' ')];

    [GeneratedRegex(@"\band\b|[&/,|+]")]
    private static partial Regex Separator();

    [GeneratedRegex(@"[\p{L}\d]+")]
    private static partial Regex Word();

    // Such as "2." or "IV."
    [GeneratedRegex(@"^\s*(\d{1,2}|[IVX]+|[A-Z])[.)]\s+")]
    private static partial Regex Number();

    [GeneratedRegex(@"[\s(–—-]*\b(continued|cont['’]?d?\.?)\)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Continued();

    [GeneratedRegex(@"^[^\p{L}\d(]+|[^\p{L}\d)]+$")]
    private static partial Regex Edges();
}
