using System;
using System.Collections.Generic;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Services;

namespace ManjaruBranchSync.ViewModels
{
    public partial class ForgotPasswordViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty]
        private string email = "";

        [ObservableProperty]
        private string otp = "";

        [ObservableProperty]
        private string newPassword = "";

        [ObservableProperty]
        private string confirmPassword = "";

        [ObservableProperty]
        private string errorMessage = "";

        [ObservableProperty]
        private string infoMessage = "";

        [ObservableProperty]
        private bool isLoading = false;

        // Controls whether New Password is visible.
        [ObservableProperty]
        private bool isNewPasswordVisible = false;

        // Controls whether Confirm Password is visible.
        [ObservableProperty]
        private bool isConfirmPasswordVisible = false;

        // Step 1 = enter email and request a code.
        // Step 2 = enter the code + new password.
        [ObservableProperty]
        private bool otpRequested = false;

        public ForgotPasswordViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        // ============================================================
        // SHOW / HIDE NEW PASSWORD
        // ============================================================

        [RelayCommand]
        private void ToggleNewPasswordVisibility()
        {
            IsNewPasswordVisible = !IsNewPasswordVisible;
        }

        // ============================================================
        // SHOW / HIDE CONFIRM PASSWORD
        // ============================================================

        [RelayCommand]
        private void ToggleConfirmPasswordVisibility()
        {
            IsConfirmPasswordVisible = !IsConfirmPasswordVisible;
        }

        // ============================================================
        // REQUEST OTP
        // ============================================================

        [RelayCommand]
        public async Task RequestOtpAsync()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                ErrorMessage =
                    "Enter the email on your account first.";

                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";
                InfoMessage = "";

                var (userFound, _, emailSent) =
                    await _firebase
                        .RequestPasswordResetOtpAsync(Email);

                if (!userFound)
                {
                    ErrorMessage =
                        "No active account uses that email.";

                    return;
                }

                if (!emailSent)
                {
                    OtpRequested = false;

                    ErrorMessage =
                        "The verification code could not be emailed. " +
                        "Check your internet connection and EmailJS setup, then try again.";

                    return;
                }

                OtpRequested = true;

                InfoMessage =
                    "A 6-digit code was emailed to you. " +
                    "It expires in 15 minutes.";
            }
            catch (Exception ex)
            {
                ErrorMessage =
                    $"Error: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // RESET PASSWORD
        // ============================================================

        [RelayCommand]
        public async Task ResetPasswordAsync()
        {
            if (string.IsNullOrWhiteSpace(Otp) ||
                string.IsNullOrWhiteSpace(NewPassword))
            {
                ErrorMessage =
                    "Enter the code and a new password.";

                return;
            }

            if (NewPassword != ConfirmPassword)
            {
                ErrorMessage =
                    "Passwords don't match.";

                return;
            }

            if (!FirebaseService.IsPasswordValid(NewPassword))
            {
                ErrorMessage =
                    FirebaseService.PasswordRequirements;

                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";

                bool success =
                    await _firebase
                        .VerifyOtpAndResetPasswordAsync(
                            Email,
                            Otp,
                            NewPassword);

                if (!success)
                {
                    ErrorMessage =
                        "That code is invalid or has expired. " +
                        "Request a new one.";

                    return;
                }

                await Shell.Current.DisplayAlert(
                    "Success",
                    "Password reset. Sign in with your new password.",
                    "OK");

                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                ErrorMessage =
                    $"Error: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // BACK TO LOGIN
        // ============================================================

        [RelayCommand]
        public async Task BackToLoginAsync()
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}