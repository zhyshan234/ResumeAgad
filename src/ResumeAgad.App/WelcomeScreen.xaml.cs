using System.Windows;
using System.Windows.Controls;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.App;

/// <summary>What people see until they have information of their own. They can start entering it, or look at an example.</summary>
public partial class WelcomeScreen : UserControl
{
    private const double WidthForExample = 860;

    public WelcomeScreen()
    {
        InitializeComponent();

        var example = SampleData.Create();
        ExamplePage.Page = ResumeLayout.Create(ResumeContent.From(example, example.Resumes[0])).Pages[0];
        Loaded += (_, _) => StartButton.Focus();
    }

    public event Action? StartChosen;
    public event Action? ExampleChosen;

    private void Start_Click(object sender, RoutedEventArgs e) => StartChosen?.Invoke();

    private void Example_Click(object sender, RoutedEventArgs e) => ExampleChosen?.Invoke();

    private void Screen_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var fits = e.NewSize.Width >= WidthForExample;
        ExampleSide.Visibility = fits ? Visibility.Visible : Visibility.Collapsed;
        ExampleColumn.Width = fits ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
    }
}
