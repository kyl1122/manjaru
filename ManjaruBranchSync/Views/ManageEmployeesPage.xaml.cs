using ManjaruBranchSync.ViewModels;

namespace ManjaruBranchSync.Views;

public partial class ManageEmployeesPage : ContentPage
{
    private readonly ManageEmployeesViewModel _vm;

    public ManageEmployeesPage(ManageEmployeesViewModel vm)
    {
        InitializeComponent();

        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _vm.LoadDataCommand.ExecuteAsync(null);
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void OnAddStaffTapped(object sender, TappedEventArgs e)
    {
        // Only Admin can open the Add Staff form.
        if (!_vm.CanAddStaff)
            return;

        AddStaffForm.IsVisible = true;
    }

    private void OnCancelStaffTapped(object sender, EventArgs e)
    {
        AddStaffForm.IsVisible = false;
    }
}