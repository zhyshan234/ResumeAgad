using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ResumeAgad.App;

/// <summary>Something in a list that the user can put in another order.</summary>
public abstract class Movable : INotifyPropertyChanged
{
    private bool _canMoveUp;
    private bool _canMoveDown;

    public event PropertyChangedEventHandler? PropertyChanged;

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

/// <summary>A list that MoveButtons can change the order of.</summary>
public interface IMovableList
{
    /// <summary>Moves an item down by a number of places, or up if it is negative.</summary>
    void MoveBy(Movable item, int places);
}

/// <summary>Keeps track of which way each item can move.</summary>
public abstract class MovableList<T>(IEnumerable<T> items) : ObservableCollection<T>(items), IMovableList where T : Movable
{
    void IMovableList.MoveBy(Movable item, int places) => MoveBy((T)item, places);

    protected virtual bool AllowsMoves => true;

    protected abstract void MoveBy(T item, int places);

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnCollectionChanged(e);
        UpdateMoves();
    }

    protected void UpdateMoves()
    {
        for (var index = 0; index < Count; index++)
        {
            this[index].CanMoveUp = AllowsMoves && index > 0;
            this[index].CanMoveDown = AllowsMoves && index < Count - 1;
        }
    }
}
