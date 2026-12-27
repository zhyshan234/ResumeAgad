using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ResumeAgad.App;

/// <summary>The form for turning sections on or off, and for the user's own sections.</summary>
public partial class SectionsForm : UserControl
{
    public SectionsForm() => InitializeComponent();

    private SectionsPart Part => (SectionsPart)DataContext;

    private void AddSection_Click(object sender, RoutedEventArgs e)
    {
        Part.AddSection();

        // The new section's boxes do not exist until the list is laid out.
        OwnList.UpdateLayout();
        var newSection = (ContentPresenter)OwnList.ItemContainerGenerator.ContainerFromIndex(Part.OwnSections.Count - 1);
        var nameBox = (UIElement)newSection.ContentTemplate.FindName("NameBox", newSection);
        nameBox.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private void DeleteSection_Click(object sender, RoutedEventArgs e)
    {
        var section = (SectionPart)((FrameworkElement)sender).DataContext;
        if (section.DeleteQuestion is { } question && !ItemButtons.IsSure(this, question, "Delete section"))
            return;

        Part.DeleteSection(section);

        // The button that had the focus is gone.
        AddSectionButton.Focus();
    }
}
