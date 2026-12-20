using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class BranchDetailPage : ContentPage
{
    private readonly BranchDetailViewModel _vm;

    public BranchDetailPage(BranchDetailViewModel vm)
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

    private async void OnBackTapped(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync("..");
}
