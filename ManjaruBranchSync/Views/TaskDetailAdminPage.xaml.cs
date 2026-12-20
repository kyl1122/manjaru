using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class TaskDetailAdminPage : ContentPage
{
    private readonly TaskDetailAdminViewModel _vm;
    public TaskDetailAdminPage(TaskDetailAdminViewModel vm)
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