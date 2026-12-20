using ManjaruBranchSync.ViewModels;

namespace ManjaruBranchSync.Views;

public partial class CoordinatorNotificationsPage : ContentPage
{
    private readonly NotificationsViewModel _vm;

    public CoordinatorNotificationsPage(NotificationsViewModel vm)
    {
        InitializeComponent();

        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _vm.LoadNotificationsCommand.ExecuteAsync(null);
        _vm.StartListening();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _vm.StopListening();
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}