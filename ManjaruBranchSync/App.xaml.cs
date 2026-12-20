using Microsoft.Extensions.DependencyInjection;

namespace ManjaruBranchSync;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        MainPage = new AppShell();
    }
}