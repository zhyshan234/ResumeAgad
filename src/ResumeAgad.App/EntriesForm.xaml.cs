using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ResumeAgad.App;

/// <summary>The form for a section made of entries, such as jobs, projects or skill groups.</summary>
public partial class EntriesForm : UserControl
{
    public EntriesForm() => InitializeComponent();

    private void AddEntry_Click(object sender, RoutedEventArgs e)
    {
        ((EntriesPart)DataContext).AddEntry();

        var newEntry = LastItemIn(EntryList);
        FocusFirstIn((UIElement)newEntry.ContentTemplate.FindName("FieldList", newEntry));
    }

    private void AddPoint_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        ((EntryForm)button.DataContext).AddPoint();
        FocusFirstIn(LastItemIn((ItemsControl)button.Tag));
    }

    private static ContentPresenter LastItemIn(ItemsControl list)
    {
        // The new item's boxes do not exist until the list is laid out.
        list.UpdateLayout();
        return (ContentPresenter)list.ItemContainerGenerator.ContainerFromIndex(list.Items.Count - 1);
    }

    private static void FocusFirstIn(UIElement element) =>
        element.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
}
