using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

public enum ChoiceLevel { Section, Item, Point }

/// <summary>A profile detail, link, section, entry or point that the resume can show or hide.</summary>
/// <param name="Level">How far in it is. Details, links and entries are items.</param>
/// <param name="Detail">Tells apart choices with the same name, such as two jobs with one title.</param>
/// <param name="Parts">What is inside it, such as the points of a job.</param>
public record Choosable(string Id, ChoiceLevel Level, string Name, string Detail, IReadOnlyList<Choosable> Parts)
{
    /// <summary>The details and links under the name, in the order the resume shows them.</summary>
    public static IReadOnlyList<Choosable> From(Profile profile)
    {
        Choosable[] details =
        [
            new(ProfileDetail.Headline, ChoiceLevel.Item, "Headline", profile.Headline, []),
            new(ProfileDetail.Location, ChoiceLevel.Item, "Location", profile.Location, []),
            new(ProfileDetail.Phone, ChoiceLevel.Item, "Phone", profile.Phone, []),
            new(ProfileDetail.Email, ChoiceLevel.Item, "Email", profile.Email, []),
        ];

        // The resume leaves out details that are still blank, so there is nothing to choose.
        return [.. details.Where(detail => !string.IsNullOrWhiteSpace(detail.Detail)), .. profile.Links.Select(From)];
    }

    private static Choosable From(ProfileLink link) =>
        new(
            link.Id,
            ChoiceLevel.Item,
            FirstNotBlank(link.Label, link.Url, "New link"),
            string.IsNullOrWhiteSpace(link.Label) ? "" : link.Url,
            []);

    public static Choosable From(Section section)
    {
        var isEmpty = section.Entries.IsEmpty && string.IsNullOrWhiteSpace(section.Text);
        return new(
            section.Id,
            ChoiceLevel.Section,
            FirstNotBlank(section.Title, "New section"),
            isEmpty ? "Nothing here yet. Add it in My information." : section.Text,
            [.. section.Entries.Select(entry => From(entry, section.Kind))]);
    }

    private static Choosable From(Entry entry, SectionKind kind) => new(
        entry.Id,
        ChoiceLevel.Item,
        FirstNotBlank(entry.Title, $"New {EntryKind.For(kind).Name}"),
        kind switch
        {
            SectionKind.Skills => entry.Text,
            SectionKind.Projects => entry.Tools,
            _ => entry.Organization,
        },
        // The resume leaves out points that are still blank, so there is nothing to choose.
        [.. entry.Points
            .Where(point => !string.IsNullOrWhiteSpace(point.Text))
            .Select(point => new Choosable(point.Id, ChoiceLevel.Point, point.Text, "", []))]);

    private static string FirstNotBlank(params IEnumerable<string> texts) => texts.First(text => !string.IsNullOrWhiteSpace(text));
}

/// <summary>The tick box for something the resume can show, with the choices inside it.</summary>
public class Choice : Movable
{
    private readonly Action<string, bool> _choose;
    private Choosable _saved;
    private bool _isShown;
    private bool _isOpen;

    /// <param name="choose">Shows or hides something in the resume, by its ID.</param>
    /// <param name="move">Moves something to the place of another one in the resume, by their IDs. Null if these cannot be moved.</param>
    public Choice(Choosable saved, Resume resume, Action<string, bool> choose, Action<string, string>? move)
    {
        _saved = saved;
        _choose = choose;
        Parts = new ChoiceList(choose, move);
        Show(saved, resume);
    }

    public string Id => _saved.Id;
    public ChoiceLevel Level => _saved.Level;
    public string Name => _saved.Name;
    public string Detail => _saved.Detail;
    public ChoiceList Parts { get; }

    public bool IsShown
    {
        get => _isShown;
        set
        {
            _isShown = value;
            _choose(Id, value);
        }
    }

    /// <summary>Whether the choices inside this one can be seen.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            _isOpen = value;
            Announce(nameof(IsOpen));
        }
    }

    /// <summary>Says how much of this the resume shows.</summary>
    public string Status => IsShown ? $"{Parts.Count(part => part.IsShown)} of {Parts.Count}" : "Hidden";

    /// <summary>Makes this match the saved information and the resume. What is open stays open.</summary>
    public void Show(Choosable saved, Resume resume)
    {
        _saved = saved;
        _isShown = !resume.HiddenIds.Contains(saved.Id);
        Parts.Show(saved.Parts, resume);

        // An empty name means that all of the properties may have changed.
        Announce("");
    }

    /// <summary>Finds the choice with one of these IDs, and opens everything it is inside.</summary>
    public Choice? Reveal(IReadOnlySet<string> ids)
    {
        if (ids.Contains(Id))
            return this;

        var found = Parts.Select(part => part.Reveal(ids)).FirstOrDefault(part => part is not null);
        if (found is not null)
            IsOpen = true;
        return found;
    }
}

/// <summary>The choices in one list, such as the points of a job, in the order the resume has them.</summary>
public class ChoiceList(Action<string, bool> choose, Action<string, string>? move) : MovableList<Choice>([])
{
    protected override bool AllowsMoves => move is not null;

    /// <summary>Makes the choices match what is saved.</summary>
    public void Show(IReadOnlyList<Choosable> saved, Resume resume) => this.Show(
        saved,
        (choice, item) => choice.Id == item.Id,
        (choice, item) => choice.Show(item, resume),
        item => new Choice(item, resume, choose, move));

    // The resume changes first, which then shows the choices in their new order.
    protected override void MoveBy(Choice choice, int places) => move?.Invoke(choice.Id, this[IndexOf(choice) + places].Id);
}
