using System.ComponentModel;
using ManjaruBranchSync.ViewModels;
namespace ManjaruBranchSync.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        vm.PropertyChanged += OnViewModelPropertyChanged;
    }

    // LoginViewModel flips IsShowingSuccessAnimation to true right after a successful
    // login, holds it for a bit, then navigates to the role dashboard. This page owns
    // how that moment actually looks - a full-screen branchsync logo pop-in over the
    // login form - while the VM only owns the timing.
    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LoginViewModel.IsShowingSuccessAnimation))
            return;

        if (sender is not LoginViewModel vm || !vm.IsShowingSuccessAnimation)
            return;

        try
        {
            await PlayBrandRevealAsync();
        }
        catch
        {
            // Purely cosmetic. Never let an animation hiccup get in the way of
            // the navigation that's about to happen right after this.
        }
    }

    private async Task PlayBrandRevealAsync()
    {
        PostLoginLogo.Opacity = 0;
        PostLoginLogo.Scale = 0.75;
        PostLoginOverlay.Opacity = 0;
        PostLoginOverlay.IsVisible = true;

        await PostLoginOverlay.FadeTo(1, 200, Easing.CubicOut);

        await Task.WhenAll(
            PostLoginLogo.FadeTo(1, 350, Easing.CubicOut),
            PostLoginLogo.ScaleTo(1, 450, Easing.SpringOut)
        );
    }
}