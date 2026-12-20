using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class PerformanceEvalPage : ContentPage
{
    private readonly PerformanceEvalViewModel _vm;
    public PerformanceEvalPage(PerformanceEvalViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadEvalCommand.ExecuteAsync(null);
    }
    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}