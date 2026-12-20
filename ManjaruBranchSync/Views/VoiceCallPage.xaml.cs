using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class VoiceCallPage : ContentPage
{
    private readonly VoiceCallViewModel _vm;

    public VoiceCallPage(VoiceCallViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.Microphone>();
        }

        await _vm.LoadBranchesCommand.ExecuteAsync(null);
    }
    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}