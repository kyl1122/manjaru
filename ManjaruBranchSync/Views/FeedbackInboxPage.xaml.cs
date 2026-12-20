using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class FeedbackInboxPage : ContentPage
{
    private readonly FeedbackInboxViewModel _vm;
    public FeedbackInboxPage(FeedbackInboxViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadFeedbackCommand.ExecuteAsync(null);
    }
    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}