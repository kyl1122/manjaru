using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class ManageBranchesPage : ContentPage
{
    private readonly ManageBranchesViewModel _vm;
    public ManageBranchesPage(ManageBranchesViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadBranchesCommand.ExecuteAsync(null);
    }

    private async void OnBackTapped(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync("..");

    // Pure UI toggle for the inline "Create Branch" form - no ViewModel state involved.
    private void OnAddBranchTapped(object sender, TappedEventArgs e)
    {
        AddBranchForm.IsVisible = true;
    }

    private void OnCancelBranchTapped(object sender, EventArgs e)
    {
        AddBranchForm.IsVisible = false;
    }
}
