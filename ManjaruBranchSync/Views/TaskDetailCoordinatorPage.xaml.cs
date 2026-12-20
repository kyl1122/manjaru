using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class TaskDetailCoordinatorPage : ContentPage
{
    private readonly TaskDetailCoordinatorViewModel _vm;
    public TaskDetailCoordinatorPage(TaskDetailCoordinatorViewModel vm)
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
}