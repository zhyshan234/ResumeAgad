using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ResumeAgad.App;

/// <summary>The buttons that move an item up and down. They work in the template of an IMovableList's items.</summary>
public partial class MoveButtons : UserControl
{
    public MoveButtons() => InitializeComponent();

    private void MoveUp_Click(object sender, RoutedEventArgs e) => Move(-1);

    private void MoveDown_Click(object sender, RoutedEventArgs e) => Move(1);

    private void Move(int places)
    {
        var item = (Movable)DataContext;
        var list = FindList();
        ((IMovableList)list.ItemsSource).MoveBy(item, places);

        // Moving an item draws it again, so the focus goes to its new button. At either end, only the other button works.
        list.UpdateLayout();
        var buttons = FindButtonsFor(item, list.ItemContainerGenerator.ContainerFromItem(item))!;
        var useUp = places < 0 ? item.CanMoveUp : !item.CanMoveDown;
        (useUp ? buttons.UpButton : buttons.DownButton).Focus();
    }

    private ItemsControl FindList()
    {
        DependencyObject element = this;
        while (element is not ItemsControl { ItemsSource: IMovableList })
            element = VisualTreeHelper.GetParent(element);
        return (ItemsControl)element;
    }

    // The items inside this one, such as the points of a job, have buttons of their own. A template can also hold a hidden copy.
    private static MoveButtons? FindButtonsFor(Movable item, DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is MoveButtons { IsVisible: true } buttons && buttons.DataContext == item)
                return buttons;
            if (FindButtonsFor(item, child) is { } found)
                return found;
        }

        return null;
    }
}
