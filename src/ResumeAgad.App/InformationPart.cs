using System.Collections.ObjectModel;
using System.ComponentModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>One choice in the list of parts, such as Personal or Experience.</summary>
public abstract class InformationPart : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public abstract string Title { get; }

    public virtual bool IsInMenu => true;

    /// <summary>The jobs, projects or other entries in this part, or null if it has none to list.</summary>
    public virtual ItemList? Entries => null;

    protected void Announce(string property) => PropertyChanged?.Invoke(this, new(property));
}

/// <summary>The person's name, contact details and links, which can be changed.</summary>
public class PersonalPart : InformationPart
{
    private static readonly IReadOnlyList<SavedText<Profile>> Texts =
    [
        new("Full name", profile => profile.Name, (profile, text) => profile with { Name = text }),
        new("Usual headline", profile => profile.Headline, (profile, text) => profile with { Headline = text }),
        new("Email", profile => profile.Email, (profile, text) => profile with { Email = text }),
        new("Phone", profile => profile.Phone, (profile, text) => profile with { Phone = text }),
        new("City and country", profile => profile.Location, (profile, text) => profile with { Location = text }),
    ];

    private readonly EditSession _session;

    public PersonalPart(EditSession session)
    {
        _session = session;
        var saved = session.Data.Profile;
        Fields = [.. Texts.Select(text => text.FieldFor("profile", saved, session.ChangeProfile))];
        Links = [.. saved.Links.Select(FormFor)];
    }

    public override string Title => "Personal";
    public IReadOnlyList<TextField> Fields { get; }
    public ObservableCollection<LinkForm> Links { get; }

    public void AddLink()
    {
        var link = new ProfileLink { Id = Guid.NewGuid().ToString() };
        _session.ChangeProfile(profile => profile.AddLink(link));
        Links.Add(FormFor(link));
    }

    public void DeleteLink(LinkForm link)
    {
        _session.ChangeProfile(profile => profile.DeleteLink(link.Id));
        Links.Remove(link);
    }

    /// <summary>Makes the form match the saved information after undo or redo.</summary>
    public void Show(Profile saved)
    {
        Fields.Show(Texts, saved);
        Links.Show(saved.Links, (form, link) => form.Id == link.Id, (form, link) => form.Show(link), FormFor);
    }

    private LinkForm FormFor(ProfileLink saved) => new(saved, (change, typingIn) =>
        _session.ChangeProfile(profile => profile.ChangeLink(saved.Id, change), typingIn));
}

/// <summary>One link, with its name and web address.</summary>
public class LinkForm(ProfileLink saved, ChangeSaved<ProfileLink> change)
{
    private static readonly IReadOnlyList<SavedText<ProfileLink>> Texts =
    [
        new("Link name", link => link.Label, (link, text) => link with { Label = text }) { IsOnResume = false },
        new("Web address", link => link.Url, (link, text) => link with { Url = text }),
    ];

    public string Id { get; } = saved.Id;
    public IReadOnlyList<TextField> Fields { get; } = [.. Texts.Select(text => text.FieldFor(saved.Id, saved, change))];

    public void Show(ProfileLink saved) => Fields.Show(Texts, saved);
}

/// <summary>Where the user saves a backup of their information, or restores one.</summary>
public class BackupPart : InformationPart
{
    public override string Title => "Backup";
}

/// <summary>A section that is one paragraph, such as a summary.</summary>
public class TextPart : SectionPart
{
    public TextPart(EditSession session, Section saved) : base(session, saved) =>
        Field = new(saved.Title, saved.Text, text => Change(section => section with { Text = text }, typingIn: Id))
        {
            IsLong = true,
            ShowsLabel = false,
        };

    public TextField Field { get; }

    public override void Show(Section saved)
    {
        base.Show(saved);
        Field.Show(saved.Text);
    }
}
