using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class CreateTaskPage : ContentPage
{
    private readonly CreateTaskViewModel _vm;
    public CreateTaskPage(CreateTaskViewModel vm)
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
    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}