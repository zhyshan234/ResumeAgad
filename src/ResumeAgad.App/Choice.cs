using System.Collections.ObjectModel;
using System.ComponentModel;
using ResumeAgad.Core;

namespace ResumeAgad.App;

public enum ChoiceLevel { Section, Item, Point }

/// <summary>A profile detail, link, section, entry or point that the resume can show or hide.</summary>
/// <param name="Level">How far in it is. Details, links and entries are items.</param>
/// <param name="Detail">Tells apart choices with the same name, such as two jobs with one title.</param>
/// <param name="Parts">What is inside it, such as the points of a job.</param>
public record Choosable(string Id, ChoiceLevel Level, string Name, string Detail, IReadOnlyList<Choosable> Parts)
{
    /// <summary>The texts in it that the resume can reword.</summary>
    public IReadOnlyList<Rewordable> Texts { get; init; } = [];

    /// <summary>The details and links under the name, in the order the resume shows them.</summary>
    /// <param name="profile">The saved profile, before the resume's own wording.</param>
    public static IReadOnlyList<Choosable> From(Profile profile, Resume resume)
    {
        var headline = RewordableText.HeadlineOf(profile);
        Choosable[] details =
        [
            new(ProfileDetail.Headline, ChoiceLevel.Item, "Headline", headline.In(resume), []) { Texts = [new("Headline", headline)] },
            new(ProfileDetail.Location, ChoiceLevel.Item, "Location", profile.Location, []),
            new(ProfileDetail.Phone, ChoiceLevel.Item, "Phone", profile.Phone, []),
            new(ProfileDetail.Email, ChoiceLevel.Item, "Email", profile.Email, []),
        ];

        // The resume leaves out details that are still blank, so there is nothing to choose.
        // A headline that is blank only in this resume stays, so its saved wording can be brought back.
        return
        [
            .. details.Where(detail => !string.IsNullOrWhiteSpace(detail.Detail) || detail.Texts.Any(text => text.Text.IsRewordedIn(resume))),
            .. profile.Links.Select(From),
        ];
    }

    private static Choosable From(ProfileLink link) =>
        new(
            link.Id,
            ChoiceLevel.Item,
            FirstNotBlank(link.Label, link.Url, "New link"),
            string.IsNullOrWhiteSpace(link.Label) ? "" : link.Url,
            []);

    /// <param name="section">The saved section, before the resume's own wording.</param>
    public static Choosable From(Section section, Resume resume)
    {
        var title = new Rewordable("Section title", RewordableText.TitleOf(section));
        var text = new Rewordable("Text", RewordableText.TextOf(section)) { IsLong = true };
        var hasText = HasWording(text.Text, resume);
        var isEmpty = section.Entries.IsEmpty && !hasText;

        return new(
            section.Id,
            ChoiceLevel.Section,
            FirstNotBlank(title.Text.In(resume), section.Title, "New section"),
            isEmpty ? "Nothing here yet. Add it in My information." : text.Text.In(resume),
            [.. section.Entries.Select(entry => From(entry, section.Kind, resume))])
        {
            Texts = hasText ? [title, text] : [title],
        };
    }

    private static Choosable From(Entry entry, SectionKind kind, Resume resume)
    {
        var skills = RewordableText.SkillsOf(entry);
        return new(
            entry.Id,
            ChoiceLevel.Item,
            FirstNotBlank(entry.Title, $"New {EntryKind.For(kind).Name}"),
            kind switch
            {
                SectionKind.Skills => skills.In(resume),
                SectionKind.Projects => entry.Tools,
                _ => entry.Organization,
            },
            [.. entry.Points
                .Where(point => HasWording(RewordableText.TextOf(point), resume))
                .Select(point => From(point, resume))])
        {
            Texts = kind == SectionKind.Skills && HasWording(skills, resume) ? [new("Skills", skills) { IsLong = true }] : [],
        };
    }

    private static Choosable From(Point point, Resume resume)
    {
        var text = RewordableText.TextOf(point);
        return new(point.Id, ChoiceLevel.Point, FirstNotBlank(text.In(resume), point.Text, "Point"), "", [])
        {
            Texts = [new("Point", text) { IsLong = true }],
        };
    }

    // The resume leaves out texts that are still blank, so there is nothing to choose or reword.
    // One that is blank only in this resume stays, so its saved wording can be brought back.
    private static bool HasWording(RewordableText text, Resume resume) =>
        !string.IsNullOrWhiteSpace(text.Saved) || text.IsRewordedIn(resume);

    private static string FirstNotBlank(params IEnumerable<string> texts) => texts.First(text => !string.IsNullOrWhiteSpace(text));
}

/// <summary>A text that the resume can reword, and what it is called.</summary>
public record Rewordable(string Label, RewordableText Text)
{
    /// <summary>True for a sentence or more, which gets a taller box.</summary>
    public bool IsLong { get; init; }
}

/// <summary>The box for rewording one text, which also says whether this resume has its own wording.</summary>
public class Wording : INotifyPropertyChanged
{
    private readonly ChangeSaved<Resume> _change;
    private RewordableText _text;

    /// <param name="id">The ID of what the text is part of, such as a point.</param>
    public Wording(string id, Rewordable saved, bool showsLabel, Resume resume, ChangeSaved<Resume> change)
    {
        _change = change;
        _text = saved.Text;
        IsReworded = _text.IsRewordedIn(resume);
        Field = new(
            saved.Label,
            _text.In(resume),
            text => change(own => _text.Reword(own, text), typingIn: $"{resume.Id} {id} {saved.Label}"))
        {
            IsLong = saved.IsLong,
            ShowsLabel = showsLabel,
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TextField Field { get; }
    public bool IsReworded { get; private set; }

    /// <summary>Marks a text that this resume words in its own way.</summary>
    public string Mark => string.IsNullOrWhiteSpace(Field.Text) ? $"{Field.Label} left blank" : $"{Field.Label} reworded";

    public void UseSaved() => _change(_text.UseSaved);

    public void Show(Rewordable saved, Resume resume)
    {
        _text = saved.Text;
        IsReworded = _text.IsRewordedIn(resume);
        Field.Show(_text.In(resume));
        PropertyChanged?.Invoke(this, new(""));
    }
}

/// <summary>The tick box for something the resume can show, with the choices inside it.</summary>
public class Choice : Movable
{
    private readonly ChangeSaved<Resume> _change;
    private Choosable _saved;
    private bool _isShown;
    private bool _isOpen;
    private bool _isRewording;

    /// <param name="change">Changes the resume.</param>
    /// <param name="move">Moves something to the place of another one in the resume, by their IDs. Null if these cannot be moved.</param>
    public Choice(Choosable saved, Resume resume, ChangeSaved<Resume> change, Action<string, string>? move)
    {
        _saved = saved;
        _change = change;
        Parts = new ChoiceList(change, move);
        Show(saved, resume);
    }

    public string Id => _saved.Id;
    public ChoiceLevel Level => _saved.Level;
    public string Name => _saved.Name;
    public string Detail => _saved.Detail;
    public ChoiceList Parts { get; }
    public ObservableCollection<Wording> Texts { get; } = [];

    public bool IsShown
    {
        get => _isShown;
        set
        {
            _isShown = value;
            _change(resume => value ? resume.Show(Id) : resume.Hide(Id));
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

    /// <summary>Whether the boxes for rewording this can be seen.</summary>
    public bool IsRewording
    {
        get => _isRewording;
        set
        {
            _isRewording = value;
            Announce(nameof(IsRewording));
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
        Texts.Show(
            saved.Texts,
            (wording, text) => wording.Field.Label == text.Label,
            (wording, text) => wording.Show(text, resume),
            // Only a section has more than one box, so the others are clear without a label.
            text => new Wording(Id, text, showsLabel: Level == ChoiceLevel.Section, resume, _change));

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
public class ChoiceList(ChangeSaved<Resume> change, Action<string, string>? move) : MovableList<Choice>([])
{
    protected override bool AllowsMoves => move is not null;

    /// <summary>Makes the choices match what is saved.</summary>
    public void Show(IReadOnlyList<Choosable> saved, Resume resume) => this.Show(
        saved,
        (choice, item) => choice.Id == item.Id,
        (choice, item) => choice.Show(item, resume),
        item => new Choice(item, resume, change, move));

    // The resume changes first, which then shows the choices in their new order.
    protected override void MoveBy(Choice choice, int places) => move?.Invoke(choice.Id, this[IndexOf(choice) + places].Id);
}
