using Microsoft.Maui.Controls;

namespace ManjaruBranchSync.Views;

// Fully self-contained: reads the signed-in role straight from Preferences and
// drives Shell navigation directly, so this can be dropped into any page's
// XAML with zero dependency on that page's own ViewModel. Every tab tap first
// returns to that role's home ShellContent (an absolute "//" route, which is
// the only kind of route this app registers as a real navigation root) and
// then pushes the target page on top of it - that keeps the back stack at
// most two pages deep no matter how many times you hop between tabs, instead
// of growing one page per tap forever.
public partial class BottomNavBar : ContentView
{
    public static readonly BindableProperty ActiveTabProperty =
        BindableProperty.Create(nameof(ActiveTab), typeof(string), typeof(BottomNavBar), "Tasks",
            propertyChanged: (bindable, oldValue, newValue) =>
            {
                if (bindable is BottomNavBar nav) nav.ApplyActiveHighlight();
            });

    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    private readonly string _role;

    private string HomeRoute =>
        _role == "Admin"
            ? "//AdminDashboardPage"
            : "//CoordinatorDashboardPage";

    public BottomNavBar()
    {
        InitializeComponent();

        _role = Preferences.Get("userRole", "");

        ApplyRoleVisibility();
        ApplyActiveHighlight();
    }

    private void ApplyRoleVisibility()
    {
        bool isAdmin = _role == "Admin";
        bool isEmployee = _role == "Employee";
        bool isCoordinator = !isAdmin && !isEmployee;

        AdminNav.IsVisible = isAdmin;
        CoordinatorNav.IsVisible = isCoordinator;
        EmployeeNav.IsVisible = isEmployee;

        AdminFab.IsVisible = isAdmin;
    }

    private static readonly Color ActiveColor =
        Color.FromArgb("#FF4444");

    private static readonly Color InactiveColor =
        Color.FromArgb("#9CA3AF");

    private void ApplyActiveHighlight()
    {
        var allLabels = new[]
        {
            AdminHomeLabel,
            AdminBranchesLabel,
            AdminReportsLabel,
            AdminProfileLabel,

            CoordTasksLabel,
            CoordTeamLabel,
            CoordReportsLabel,
            CoordProfileLabel,

            EmpTasksLabel,
            EmpTeamLabel,
            EmpProfileLabel
        };

        foreach (var l in allLabels)
        {
            l.TextColor = InactiveColor;
            l.FontAttributes = FontAttributes.None;
        }

        Label[] toHighlight = ActiveTab switch
        {
            "Home" => new[]
            {
                AdminHomeLabel
            },

            "Tasks" => new[]
            {
                CoordTasksLabel,
                EmpTasksLabel
            },

            "Branches" => new[]
            {
                AdminBranchesLabel
            },

            "Team" => new[]
            {
                CoordTeamLabel,
                EmpTeamLabel
            },

            "Reports" => new[]
            {
                AdminReportsLabel,
                CoordReportsLabel
            },

            "Profile" => new[]
            {
                AdminProfileLabel,
                CoordProfileLabel,
                EmpProfileLabel
            },

            _ => Array.Empty<Label>()
        };

        foreach (var l in toHighlight)
        {
            l.TextColor = ActiveColor;
            l.FontAttributes = FontAttributes.Bold;
        }
    }

    private async Task GoToTabAsync(string route)
    {
        await Shell.Current.GoToAsync(HomeRoute);

        if (!string.IsNullOrEmpty(route))
            await Shell.Current.GoToAsync(route);
    }

    // ADMIN HOME
    private async void OnHomeTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//AdminDashboardPage");
    }

    private async void OnTasksTapped(object sender, EventArgs e)
    {
        // Coordinator/Employee task tab behavior remains unchanged.
        if (_role == "Admin")
            await GoToTabAsync("AllTasksPage");
        else
            await GoToTabAsync("");
    }

    private async void OnBranchesTapped(object sender, EventArgs e) =>
        await GoToTabAsync("ManageBranchesPage");

    private async void OnTeamTapped(object sender, EventArgs e) =>
        await GoToTabAsync("ManageEmployeesPage");

    private async void OnReportsTapped(object sender, EventArgs e) =>
        await GoToTabAsync("ReportsPage");

    private async void OnProfileTapped(object sender, EventArgs e) =>
        await GoToTabAsync("ManageAccountPage");

    private async void OnCreateTaskFabTapped(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync("CreateTaskPage");

    private async void OnCallFabTapped(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync("VoiceCallPage");
}