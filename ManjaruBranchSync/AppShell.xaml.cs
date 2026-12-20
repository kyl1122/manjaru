using ManjaruBranchSync.Views;

namespace ManjaruBranchSync;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute("CreateTaskPage", typeof(CreateTaskPage));
        Routing.RegisterRoute("AllTasksPage", typeof(AllTasksPage));
        Routing.RegisterRoute("TaskDetailAdminPage", typeof(TaskDetailAdminPage));
        Routing.RegisterRoute("TaskDetailCoordinatorPage", typeof(TaskDetailCoordinatorPage));
        Routing.RegisterRoute("CalendarPage", typeof(CalendarPage));
        Routing.RegisterRoute("ReportsPage", typeof(ReportsPage));
        Routing.RegisterRoute("ManageUsersPage", typeof(ManageUsersPage));
        Routing.RegisterRoute("ManageBranchesPage", typeof(ManageBranchesPage));
        Routing.RegisterRoute("AdminNotificationsPage", typeof(AdminNotificationsPage));
        Routing.RegisterRoute("FeedbackInboxPage", typeof(FeedbackInboxPage));
        Routing.RegisterRoute("PerformanceEvalPage", typeof(PerformanceEvalPage));
        Routing.RegisterRoute("CoordinatorNotificationsPage", typeof(CoordinatorNotificationsPage));
        Routing.RegisterRoute("SendFeedbackPage", typeof(SendFeedbackPage));
        Routing.RegisterRoute("VoiceCallPage", typeof(VoiceCallPage));
        Routing.RegisterRoute("ForgotPasswordPage", typeof(ForgotPasswordPage));
        Routing.RegisterRoute("ManageEmployeesPage", typeof(ManageEmployeesPage));
        Routing.RegisterRoute("ManageAccountPage", typeof(ManageAccountPage));
        Routing.RegisterRoute("CallLogsPage", typeof(CallLogsPage));
        Routing.RegisterRoute("BranchDetailPage", typeof(BranchDetailPage));
    }
}