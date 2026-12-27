namespace ResumeAgad.App;

/// <summary>An entry or point in a form, which can be moved and deleted.</summary>
public abstract class ListItem(string id) : Movable
{
    public string Id { get; } = id;

    /// <summary>Tells the user which item this is.</summary>
    public abstract string Name { get; }

    public abstract string DeleteText { get; }
}

/// <summary>The items shown in a form. Moving or deleting one here also changes the user's information.</summary>
public class ItemList : MovableList<ListItem>
{
    private readonly Action<string, int> _move;
    private readonly Action<string> _delete;

    public ItemList(IEnumerable<ListItem> items, Action<string, int> move, Action<string> delete) : base(items)
    {
        _move = move;
        _delete = delete;
        UpdateMoves();
    }

    public void Delete(ListItem item)
    {
        _delete(item.Id);
        Remove(item);
    }

    protected override void MoveBy(ListItem item, int places)
    {
        _move(item.Id, places);
        var index = IndexOf(item);
        Move(index, index + places);
    }
}
