using System.Windows;

namespace ResumeAgad.App;

public partial class App : Application
{
    // Lets the installer see that the app is open. The name must match AppMutex in installer/ResumeAgad.iss.
    private readonly Mutex _running = new(initiallyOwned: false, "ResumeAgad.Running");
}
