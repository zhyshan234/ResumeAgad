using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ResumeAgad.App;

/// <summary>The form for a person's name, contact details and links.</summary>
public partial class PersonalForm : UserControl
{
    public PersonalForm() => InitializeComponent();

    private PersonalPart Part => (PersonalPart)DataContext;

    private void AddLink_Click(object sender, RoutedEventArgs e)
    {
        Part.AddLink();

        // The new link's boxes do not exist until the list is laid out.
        LinkList.UpdateLayout();
        var newLink = (UIElement)LinkList.ItemContainerGenerator.ContainerFromIndex(Part.Links.Count - 1);
        newLink.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private void DeleteLink_Click(object sender, RoutedEventArgs e)
    {
        Part.DeleteLink((LinkForm)((FrameworkElement)sender).DataContext);

        // The button that had the focus is gone.
        AddLinkButton.Focus();
    }
}
