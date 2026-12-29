using System.ComponentModel;
using ResumeAgad.Core;

namespace ResumeAgad.App;

/// <summary>The tick box for putting a section in the side column of a resume.</summary>
public class SideChoice(string id, Action<string, bool> put) : INotifyPropertyChanged
{
    private bool _isInSide;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; } = id;

    /// <summary>What the resume calls the section.</summary>
    public string Name { get; private set; } = "";

    public bool IsInSide
    {
        get => _isInSide;
        set
        {
            _isInSide = value;
            put(Id, value);
        }
    }

    public void Show(string name, bool isInSide)
    {
        Name = name;
        _isInSide = isInSide;

        // An empty name means that all of the properties may have changed.
        PropertyChanged?.Invoke(this, new(""));
    }
}
