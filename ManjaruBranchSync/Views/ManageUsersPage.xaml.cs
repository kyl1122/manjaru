using ManjaruBranchSync.ViewModels;

namespace ManjaruBranchSync.Views;

public partial class ManageUsersPage : ContentPage
{
    private readonly ManageUsersViewModel _vm;

    public ManageUsersPage(ManageUsersViewModel vm)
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

    private async void OnBackTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void OnAddTapped(object sender, EventArgs e)
    {
        AddUserOverlay.IsVisible = true;
    }

    private void OnCancelUserTapped(object sender, EventArgs e)
    {
        AddUserOverlay.IsVisible = false;
    }

    private void OnCancelUserClicked(object sender, EventArgs e)
    {
        AddUserOverlay.IsVisible = false;
    }

    private void OnPopupTapped(object sender, EventArgs e)
    {
        // Keep empty so tapping inside the popup
        // does not close the popup.
    }
}