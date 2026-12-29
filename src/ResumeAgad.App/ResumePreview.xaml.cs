using System.Windows;
using System.Windows.Controls;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.App;

/// <summary>Shows the pages of a resume and says how many there are.</summary>
public partial class ResumePreview : UserControl
{
    public ResumePreview() => InitializeComponent();

    public event Action? ChooseChosen;

    /// <param name="title">What is shown, such as the resume's name, or null for a preview of everything the user saved.</param>
    public void Show(PageLayout layout, string? title)
    {
        var isResume = title is not null;
        Heading.Text = title ?? "Everything in the sections you use";
        ChooseButton.Visibility = isResume ? Visibility.Collapsed : Visibility.Visible;
        PageList.ItemsSource = layout.Pages;
        PageCount.Text = layout switch
        {
            { IsBlank: true } when isResume => "Nothing yet. Add your information, or tick something that is hidden.",
            { IsBlank: true } => "What you enter shows here as you type.",
            { Pages.Count: 1 } => "1 page",
            _ => $"{layout.Pages.Count} pages",
        };
    }

    public void ScrollToTop() => Side.ScrollToTop();

    private void Choose_Click(object sender, RoutedEventArgs e) => ChooseChosen?.Invoke();
}
