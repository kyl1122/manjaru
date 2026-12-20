using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class CallLogsPage : ContentPage
{
    private readonly CallLogsViewModel _vm;

    public CallLogsPage(CallLogsViewModel vm)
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

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.StopListening();
    }

    private async void OnBackTapped(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync("..");
}
