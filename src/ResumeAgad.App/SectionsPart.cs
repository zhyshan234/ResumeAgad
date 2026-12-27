using System.Collections.ObjectModel;
using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.App;

/// <summary>Where the user chooses which sections their resumes can use, and adds their own.</summary>
public class SectionsPart : InformationPart
{
    private readonly EditSession _session;
    private readonly PersonalPart _personal;
    private readonly IReadOnlyList<InformationPart> _partsAfter;

    /// <param name="partsAfter">The parts to list after this one.</param>
    public SectionsPart(EditSession session, params IReadOnlyList<InformationPart> partsAfter)
    {
        _session = session;
        _partsAfter = partsAfter;
        _personal = new PersonalPart(session);
        var sections = session.Data.Sections.Select(section => SectionPart.From(session, section)).ToList();
        UsualSections = [.. sections.Where(section => !section.IsOwn)];
        OwnSections = [.. sections.Where(section => section.IsOwn)];
        AllParts = [_personal, .. sections, this, .. partsAfter];
    }

    public override string Title => "Choose sections";

    public ObservableCollection<SectionPart> UsualSections { get; }
    public ObservableCollection<SectionPart> OwnSections { get; }

    /// <summary>Every part of the user's information in order, including sections that are off.</summary>
    public ObservableCollection<InformationPart> AllParts { get; }

    public void AddSection()
    {
        var section = new Section { Id = Guid.NewGuid().ToString(), Kind = SectionKind.Custom };
        _session.AddSection(section);

        var part = SectionPart.From(_session, section);
        OwnSections.Add(part);
        AllParts.Insert(AllParts.IndexOf(this), part);
    }

    public void DeleteSection(SectionPart section)
    {
        _session.DeleteSection(section.Id);
        OwnSections.Remove(section);
        AllParts.Remove(section);
    }

    /// <summary>Makes every form match the saved information after undo, redo or a restore.</summary>
    /// <returns>The part where something changed, or null if nothing did.</returns>
    public InformationPart? Show(SavedData before, SavedData now)
    {
        _personal.Show(now.Profile);
        ShowSections(UsualSections, now.Sections.RemoveAll(section => section.Kind == SectionKind.Custom));
        ShowSections(OwnSections, now.Sections.RemoveAll(section => section.Kind != SectionKind.Custom));
        AllParts.Show<InformationPart, InformationPart>(
            [_personal, .. UsualSections, .. OwnSections, this, .. _partsAfter], ReferenceEquals, (_, _) => { }, part => part);

        return FindChange(before, now);
    }

    private void ShowSections(ObservableCollection<SectionPart> parts, IReadOnlyList<Section> saved) => parts.Show(
        saved,
        (part, section) => part.Id == section.Id,
        (part, section) => part.Show(section),
        section => SectionPart.From(_session, section));

    private InformationPart? FindChange(SavedData before, SavedData now)
    {
        if (before.Profile != now.Profile)
            return _personal;

        // Sections are added, deleted, renamed and turned on or off here. Everything else is changed in the section's own form.
        if (!before.Sections.Select(NameAndUse).SequenceEqual(now.Sections.Select(NameAndUse)))
            return this;

        // A restore can also change sections that are off, which the menu does not list.
        var changed = now.Sections.Except(before.Sections).Select(section => section.Id).ToHashSet();
        return AllParts.OfType<SectionPart>().FirstOrDefault(part => part.IsInMenu && changed.Contains(part.Id));
    }

    private static (string, string, bool) NameAndUse(Section section) => (section.Id, section.Title, section.IsOn);
}
