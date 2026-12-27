using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ResumeAgad.App;

/// <summary>The buttons that move and delete an item. They must be named "Buttons" in the template of an ItemList's items.</summary>
public partial class ItemButtons : UserControl
{
    public ItemButtons() => InitializeComponent();

    private ListItem Item => (ListItem)DataContext;

    private void MoveUp_Click(object sender, RoutedEventArgs e) => Move(-1);

    private void MoveDown_Click(object sender, RoutedEventArgs e) => Move(1);

    private void Move(int places)
    {
        var item = Item;
        var list = FindList();
        ((ItemList)list.ItemsSource).MoveBy(item, places);

        // Moving an item draws it again, so the focus goes to its new button. At either end, only the other button works.
        list.UpdateLayout();
        var moved = (ContentPresenter)list.ItemContainerGenerator.ContainerFromItem(item);
        var buttons = (ItemButtons)moved.ContentTemplate.FindName("Buttons", moved);
        var useUp = places < 0 ? item.CanMoveUp : !item.CanMoveDown;
        (useUp ? buttons.UpButton : buttons.DownButton).Focus();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Item.DeleteQuestion is { } question && !IsSure(this, question, Item.DeleteText))
            return;

        var list = FindList();
        var items = (ItemList)list.ItemsSource;
        var index = items.IndexOf(Item);
        items.Delete(Item);

        // The focus goes to the item that took this one's place, or the last one. With none left, it goes to what follows the list.
        list.UpdateLayout();
        if (items.Count > 0)
        {
            var next = (UIElement)list.ItemContainerGenerator.ContainerFromIndex(Math.Min(index, items.Count - 1));
            next.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
        else
        {
            list.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }
    }

    /// <summary>Asks before deleting something. No is the choice that Enter picks.</summary>
    public static bool IsSure(DependencyObject askedFrom, string question, string title) => MessageBox.Show(
        Window.GetWindow(askedFrom)!,
        question,
        title,
        MessageBoxButton.YesNo,
        MessageBoxImage.Warning,
        MessageBoxResult.No) == MessageBoxResult.Yes;

    private ItemsControl FindList()
    {
        DependencyObject element = this;
        while (element is not ItemsControl { ItemsSource: ItemList })
            element = VisualTreeHelper.GetParent(element);
        return (ItemsControl)element;
    }
}
