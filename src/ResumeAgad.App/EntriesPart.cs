using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>A section made of entries, such as jobs, projects or skill groups.</summary>
public class EntriesPart : InformationPart
{
    private readonly EditSession _session;
    private readonly string _id;

    public EntriesPart(EditSession session, Section saved) : base(saved.Title)
    {
        _session = session;
        _id = saved.Id;
        Kind = EntryKind.For(saved.Kind);
        Entries = new ItemList(
            saved.Entries.Select(FormFor),
            (id, places) => Change(section => section.MoveEntry(id, places)),
            id => Change(section => section.DeleteEntry(id)));

        // With several entries, a list of names is easier to look through.
        if (Entries is [EntryForm only])
            only.IsOpen = true;
    }

    public EntryKind Kind { get; }
    public override ItemList Entries { get; }

    public void AddEntry()
    {
        var entry = new Entry { Id = Guid.NewGuid().ToString() };
        Change(section => section.AddEntry(entry));

        var form = FormFor(entry);
        form.IsOpen = true;
        Entries.Add(form);
    }

    private EntryForm FormFor(Entry saved) =>
        new(Kind, saved, change => Change(section => section.ChangeEntry(saved.Id, change)));

    private void Change(Func<Section, Section> change) => _session.ChangeSection(_id, change);
}

/// <summary>One job, project or other entry, with its points.</summary>
public class EntryForm : ListItem
{
    private readonly Action<Func<Entry, Entry>> _change;
    private bool _isOpen;

    public EntryForm(EntryKind kind, Entry saved, Action<Func<Entry, Entry>> change) : base(saved.Id)
    {
        _change = change;
        Kind = kind;
        Fields = [.. kind.Texts.Select(part =>
            new TextField(part.Label, part.Read(saved), text => change(entry => part.Change(entry, text))) { IsLong = part.IsLong })];
        Points = new ItemList(
            saved.Points.Select(FormFor),
            (id, places) => change(entry => entry.MovePoint(id, places)),
            id => change(entry => entry.DeletePoint(id)));

        Fields[0].PropertyChanged += (_, _) => Announce(nameof(Name));
    }

    public EntryKind Kind { get; }
    public IReadOnlyList<TextField> Fields { get; }
    public ItemList Points { get; }

    /// <summary>Whether the form shows everything in this entry, or only its name.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            _isOpen = value;
            Announce(nameof(IsOpen));
        }
    }

    public override string Name => string.IsNullOrWhiteSpace(Fields[0].Text) ? $"New {Kind.Name}" : Fields[0].Text;

    public override string DeleteText => $"Delete {Kind.Name}";

    public override string? DeleteQuestion
    {
        get
        {
            var texts = Fields.Select(part => part.Text).Concat(Points.Select(point => point.Name));
            if (texts.All(string.IsNullOrWhiteSpace))
                return null;

            return Points.Count > 0
                ? $"Delete “{Name}” and its points? You cannot undo this."
                : $"Delete “{Name}”? You cannot undo this.";
        }
    }

    public void AddPoint()
    {
        var point = new Point { Id = Guid.NewGuid().ToString() };
        _change(entry => entry.AddPoint(point));
        Points.Add(FormFor(point));
    }

    private PointForm FormFor(Point saved) => new(saved.Id, new TextField(
        Kind.PointsTitle ?? "", saved.Text, text => _change(entry => entry.ChangePoint(saved.Id, point => point with { Text = text })))
    {
        IsLong = true,
        ShowsLabel = false,
    });
}

/// <summary>One point under an entry, such as something the person did in a job.</summary>
public class PointForm(string id, TextField text) : ListItem(id)
{
    public TextField Field { get; } = text;
    public override string Name => Field.Text;
    public override string DeleteText => "Delete point";
}
