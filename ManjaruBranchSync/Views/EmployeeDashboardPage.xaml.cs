using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class EmployeeDashboardPage : ContentPage
{
    private readonly CoordinatorDashboardViewModel _vm;
    public EmployeeDashboardPage(CoordinatorDashboardViewModel vm)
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
}
