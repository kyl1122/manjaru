using System;
using System.Collections.Generic;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Services;
using ManjaruBranchSync.Models;

namespace ManjaruBranchSync.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private string email = "";
        [ObservableProperty] private string password = "";
        [ObservableProperty] private string errorMessage = "";
        [ObservableProperty] private bool isLoading = false;

        // Password visibility toggle - Entry.IsPassword binds to the inverse of this.
        [ObservableProperty] private bool isPasswordVisible = false;

        // Flipped true right after a successful login. LoginPage's code-behind listens
        // for this via PropertyChanged and plays the branchsync logo reveal animation;
        // this VM just owns the timing (how long the brand moment holds) before navigating.
        [ObservableProperty] private bool isShowingSuccessAnimation = false;

        public LoginViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public void ToggleShowPassword()
        {
            IsPasswordVisible = !IsPasswordVisible;
        }

        [RelayCommand]
        public async Task GoToForgotPasswordAsync() =>
            await Shell.Current.GoToAsync("ForgotPasswordPage");

        [RelayCommand]
        public async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Please enter your email and password.";
                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";

                var user = await _firebase.LoginAsync(Email, Password);

                if (user == null)
                {
                    ErrorMessage = "Invalid email or password.";
                    return;
                }

                Preferences.Set("userId", user.UserId);
                Preferences.Set("userRole", user.Role);
                Preferences.Set("username", user.Username);
                Preferences.Set("branchId", user.BranchId);
                Preferences.Set("branchName", user.BranchName);

                // Clear the typed credentials from memory once used - this page's
                // ViewModel is Transient so a fresh instance is created next time
                // regardless, but clearing explicitly here is a deliberate safeguard.
                Email = "";
                Password = "";
                IsPasswordVisible = false;

                // Brand moment: LoginPage shows the branchsync logo full-screen for a
                // beat before we hand off to the dashboard. 1.6s covers the page's own
                // ~650ms pop-in animation plus a short hold.
                IsShowingSuccessAnimation = true;
                await Task.Delay(1600);

                if (user.Role == "Admin")
                    await Shell.Current.GoToAsync("//AdminDashboardPage");
                else if (user.Role == "Employee")
                    await Shell.Current.GoToAsync("//EmployeeDashboardPage");
                else
                    await Shell.Current.GoToAsync("//CoordinatorDashboardPage");

                IsShowingSuccessAnimation = false;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
