using System.Windows;
using ResumeAgad.Core;
using ResumeAgad.Core.Layout;

namespace ResumeAgad.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var data = SampleData.Create();
        var content = ResumeContent.From(data, data.Resumes[0]);
        PageList.ItemsSource = ResumeLayout.Create(content).Pages;
    }
}
