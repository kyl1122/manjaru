using ManjaruBranchSync.ViewModels;
using ManjaruBranchSync.Models;

namespace ManjaruBranchSync.Views;

public partial class AdminDashboardPage : ContentPage
{
    private readonly AdminDashboardViewModel _vm;

    public AdminDashboardPage(AdminDashboardViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadDataCommand.ExecuteAsync(null);
        _vm.StartListening();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.StopListening();
    }

    private async void OnRecentTaskTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not TaskModel task)
            return;

        if (string.IsNullOrWhiteSpace(task.TaskId))
            return;

        await Shell.Current.GoToAsync(
            $"TaskDetailAdminPage?taskId={task.TaskId}");
    }
}