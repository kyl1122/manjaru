using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class ManageAccountPage : ContentPage
{
    private readonly ManageAccountViewModel _vm;

    public ManageAccountPage(ManageAccountViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
    private void OnCurrentPasswordEyeTapped(object sender, TappedEventArgs e)
    {
        CurrentPasswordEntry.IsPassword =
            !CurrentPasswordEntry.IsPassword;
    }

    private void OnNewPasswordEyeTapped(object sender, TappedEventArgs e)
    {
        NewPasswordEntry.IsPassword =
            !NewPasswordEntry.IsPassword;
    }

    private void OnConfirmPasswordEyeTapped(object sender, TappedEventArgs e)
    {
        ConfirmPasswordEntry.IsPassword =
            !ConfirmPasswordEntry.IsPassword;
    }
}
