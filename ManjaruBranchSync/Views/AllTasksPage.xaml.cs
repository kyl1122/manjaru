using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class AllTasksPage : ContentPage
{
    private readonly AllTasksViewModel _vm;
    public AllTasksPage(AllTasksViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadTasksCommand.ExecuteAsync(null);
    }
}