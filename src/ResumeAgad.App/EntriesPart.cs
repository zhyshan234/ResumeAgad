using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>A section made of entries, such as jobs, projects or skill groups.</summary>
public class EntriesPart : SectionPart
{
    public EntriesPart(EditSession session, Section saved) : base(session, saved)
    {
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

    public override void Show(Section saved)
    {
        base.Show(saved);
        Entries.Show(saved.Entries, (form, entry) => form.Id == entry.Id, (form, entry) => ((EntryForm)form).Show(entry), FormFor);
    }

    private EntryForm FormFor(Entry saved) =>
        new(Kind, saved, (change, typingIn) => Change(section => section.ChangeEntry(saved.Id, change), typingIn));
}

/// <summary>One job, project or other entry, with its points.</summary>
public class EntryForm : ListItem
{
    private readonly ChangeSaved<Entry> _change;
    private bool _isOpen;

    public EntryForm(EntryKind kind, Entry saved, ChangeSaved<Entry> change) : base(saved.Id)
    {
        _change = change;
        Kind = kind;
        Fields = [.. kind.Texts.Select(text => text.FieldFor(saved.Id, saved, change))];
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

    public void AddPoint()
    {
        var point = new Point { Id = Guid.NewGuid().ToString() };
        _change(entry => entry.AddPoint(point));
        Points.Add(FormFor(point));
    }

    /// <summary>Makes the form match the saved information after undo or redo.</summary>
    public void Show(Entry saved)
    {
        Fields.Show(Kind.Texts, saved);
        Points.Show(saved.Points, (form, point) => form.Id == point.Id, (form, point) => ((PointForm)form).Field.Show(point.Text), FormFor);
    }

    private PointForm FormFor(Point saved) => new(saved.Id, new TextField(
        Kind.PointsTitle ?? "",
        saved.Text,
        text => _change(entry => entry.ChangePoint(saved.Id, point => point with { Text = text }), typingIn: saved.Id))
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
