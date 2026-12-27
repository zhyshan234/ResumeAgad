using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ResumeAgad.App;

/// <summary>An entry or point in a form, which can be moved and deleted.</summary>
public abstract class ListItem(string id) : INotifyPropertyChanged
{
    private bool _canMoveUp;
    private bool _canMoveDown;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; } = id;

    /// <summary>Tells the user which item this is.</summary>
    public abstract string Name { get; }

    public abstract string DeleteText { get; }

    /// <summary>What to ask before deleting, or null to delete right away.</summary>
    public virtual string? DeleteQuestion => null;

    public bool CanMoveUp
    {
        get => _canMoveUp;
        set
        {
            _canMoveUp = value;
            Announce(nameof(CanMoveUp));
        }
    }

    public bool CanMoveDown
    {
        get => _canMoveDown;
        set
        {
            _canMoveDown = value;
            Announce(nameof(CanMoveDown));
        }
    }

    protected void Announce(string property) => PropertyChanged?.Invoke(this, new(property));
}

/// <summary>The items shown in a form. Moving or deleting one here also changes the user's information.</summary>
public class ItemList : ObservableCollection<ListItem>
{
    private readonly Action<string, int> _move;
    private readonly Action<string> _delete;

    public ItemList(IEnumerable<ListItem> items, Action<string, int> move, Action<string> delete) : base(items)
    {
        _move = move;
        _delete = delete;
        UpdateMoves();
    }

    public void MoveBy(ListItem item, int places)
    {
        _move(item.Id, places);
        var index = IndexOf(item);
        Move(index, index + places);
    }

    public void Delete(ListItem item)
    {
        _delete(item.Id);
        Remove(item);
    }

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnCollectionChanged(e);
        UpdateMoves();
    }

    private void UpdateMoves()
    {
        for (var index = 0; index < Count; index++)
        {
            this[index].CanMoveUp = index > 0;
            this[index].CanMoveDown = index < Count - 1;
        }
    }
}
