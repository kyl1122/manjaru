using Microsoft.Extensions.Logging;
using ManjaruBranchSync.Services;
using ManjaruBranchSync.ViewModels;
using ManjaruBranchSync.Views;

namespace ManjaruBranchSync;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Services
        builder.Services.AddSingleton<FirebaseService>();

        // ViewModels
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<AdminDashboardViewModel>();
        builder.Services.AddTransient<CoordinatorDashboardViewModel>();
        builder.Services.AddTransient<CreateTaskViewModel>();
        builder.Services.AddTransient<AllTasksViewModel>();
        builder.Services.AddTransient<TaskDetailAdminViewModel>();
        builder.Services.AddTransient<TaskDetailCoordinatorViewModel>();
        builder.Services.AddTransient<ManageUsersViewModel>();
        builder.Services.AddTransient<ManageBranchesViewModel>();
        builder.Services.AddTransient<ReportsViewModel>();
        builder.Services.AddTransient<NotificationsViewModel>();
        builder.Services.AddTransient<FeedbackInboxViewModel>();
        builder.Services.AddTransient<SendFeedbackViewModel>();
        builder.Services.AddTransient<PerformanceEvalViewModel>();
        builder.Services.AddTransient<VoiceCallViewModel>();
        builder.Services.AddTransient<ForgotPasswordViewModel>();
        builder.Services.AddTransient<ManageEmployeesViewModel>();
        builder.Services.AddTransient<ManageAccountViewModel>();
        builder.Services.AddTransient<CalendarViewModel>();

#if ANDROID
        ManjaruBranchSync.Platforms.Android.VoiceCallWebViewSetup.Register();
#endif

        // Views
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<AdminDashboardPage>();
        builder.Services.AddTransient<CoordinatorDashboardPage>();
        builder.Services.AddTransient<EmployeeDashboardPage>();
        builder.Services.AddTransient<CreateTaskPage>();
        builder.Services.AddTransient<AllTasksPage>();
        builder.Services.AddTransient<TaskDetailAdminPage>();
        builder.Services.AddTransient<TaskDetailCoordinatorPage>();
        builder.Services.AddTransient<CalendarPage>();
        builder.Services.AddTransient<ReportsPage>();
        builder.Services.AddTransient<ManageUsersPage>();
        builder.Services.AddTransient<ManageBranchesPage>();
        builder.Services.AddTransient<AdminNotificationsPage>();
        builder.Services.AddTransient<FeedbackInboxPage>();
        builder.Services.AddTransient<PerformanceEvalPage>();
        builder.Services.AddTransient<CoordinatorNotificationsPage>();
        builder.Services.AddTransient<SendFeedbackPage>();
        builder.Services.AddTransient<VoiceCallPage>();
        builder.Services.AddTransient<ForgotPasswordPage>();
        builder.Services.AddTransient<ManageEmployeesPage>();
        builder.Services.AddTransient<ManageAccountPage>();
        builder.Services.AddTransient<CallLogsPage>();
        builder.Services.AddTransient<CallLogsViewModel>();
        builder.Services.AddTransient<BranchDetailViewModel>();
        builder.Services.AddTransient<BranchDetailPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}