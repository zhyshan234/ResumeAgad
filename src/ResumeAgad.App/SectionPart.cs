using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>A section of the resume, which can be turned off. The user can also rename and delete sections they added.</summary>
public abstract class SectionPart : InformationPart
{
    private readonly EditSession _session;
    private bool _isOn;

    protected SectionPart(EditSession session, Section saved)
    {
        _session = session;
        _isOn = saved.IsOn;
        Id = saved.Id;
        IsOwn = saved.Kind == SectionKind.Custom;
        NameField = new("Section name", saved.Title, text => Change(section => section with { Title = text }, typingIn: $"{Id} name"));
        NameField.PropertyChanged += (_, _) => Announce(nameof(Title));
    }

    public string Id { get; }

    /// <summary>Whether the user added this section.</summary>
    public bool IsOwn { get; }

    public TextField NameField { get; }

    public override string Title => string.IsNullOrWhiteSpace(NameField.Text) ? "New section" : NameField.Text;

    public override bool IsInMenu => IsOn;

    public bool IsOn
    {
        get => _isOn;
        set
        {
            _isOn = value;
            Change(section => section with { IsOn = value });
            AnnounceIsOn();
        }
    }

    /// <summary>Makes the form match the saved information after undo or redo.</summary>
    public virtual void Show(Section saved)
    {
        NameField.Show(saved.Title);
        _isOn = saved.IsOn;
        AnnounceIsOn();
    }

    public static SectionPart From(EditSession session, Section saved) =>
        saved.Kind == SectionKind.Text ? new TextPart(session, saved) : new EntriesPart(session, saved);

    protected void Change(Func<Section, Section> change, string? typingIn = null) =>
        _session.ChangeSection(Id, change, typingIn);

    private void AnnounceIsOn()
    {
        Announce(nameof(IsOn));
        Announce(nameof(IsInMenu));
    }
}
