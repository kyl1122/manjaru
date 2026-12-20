using System;
using System.Collections.Generic;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Services;

namespace ManjaruBranchSync.ViewModels
{
    // "Manage Account" - available from every role's dashboard. Lets whoever is
    // currently signed in change their own password; nothing here lets you
    // manage anyone else's account.
    public partial class ManageAccountViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;


        [ObservableProperty] private string email = "";
        [ObservableProperty] private string currentPassword = "";
        [ObservableProperty] private string newPassword = "";
        [ObservableProperty] private string confirmPassword = "";
        [ObservableProperty] private string errorMessage = "";
        [ObservableProperty] private bool isLoading = false;

        // BRANCH EVALUATION - COORDINATOR ONLY
        [ObservableProperty] private string lastRatingStars = "No rating yet";
        [ObservableProperty] private string lastRemarks = "No remarks yet.";
        [ObservableProperty] private string lastEvaluatedAt = "Not evaluated yet";

        // Purely presentational - the Profile screen opens as a menu, and this
        // just expands/collapses the change-password form below it.
        [ObservableProperty] private bool isChangePasswordExpanded = false;

        private string _username = Preferences.Get("username", "");

        public string Username
        {
            get => _username;
            private set => SetProperty(ref _username, value);
        }

        public string RoleLabel => Preferences.Get("userRole", "") switch
        {
            "Admin" => "Administrator",
            "Coordinator" => "Branch Coordinator",
            _ => "Employee"
        };

        public string BranchName => Preferences.Get("branchName", "");
        public bool HasBranch => !string.IsNullOrWhiteSpace(BranchName);

        // Audit Logs only appears on the Admin profile in your mockup -
        // Coordinator/Employee's version doesn't have it.
        public bool IsAdmin => Preferences.Get("userRole", "") == "Admin";

        // Branch Evaluation only appears on the Coordinator profile.
        public bool IsCoordinator =>
            string.Equals(
                Preferences.Get("userRole", ""),
                "Coordinator",
                StringComparison.OrdinalIgnoreCase);

        public ManageAccountViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public void ToggleChangePassword() =>
            IsChangePasswordExpanded = !IsChangePasswordExpanded;

        [RelayCommand]
        public async Task GoToCallLogsAsync() =>
            await Shell.Current.GoToAsync("CallLogsPage");

        // Identical pattern to LogoutAsync on AdminDashboardViewModel /
        // CoordinatorDashboardViewModel - repeated here so Profile can log out
        // on its own instead of only from the dashboard header.
        [RelayCommand]
        public async Task LogoutAsync()
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Logout",
                "Are you sure?",
                "Yes",
                "No");

            if (confirm)
            {
                Preferences.Clear();
                await Shell.Current.GoToAsync("//LoginPage");
            }
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            var userId = Preferences.Get("userId", "");
            var users = await _firebase.GetAllUsersAsync();
            var me = users.FirstOrDefault(u => u.UserId == userId);

            Username = me?.Username ?? Preferences.Get("username", "");
            Email = me?.Email ?? "";

            OnPropertyChanged(nameof(IsCoordinator));

            // Load branch evaluation only for Coordinator.
            if (IsCoordinator)
            {
                var branchId = Preferences.Get("branchId", "");

                if (!string.IsNullOrWhiteSpace(branchId))
                {
                    var evaluations =
                        await _firebase.GetEvaluationsByBranchAsync(branchId);

                    var latest =
                        evaluations.FirstOrDefault();

                    if (latest != null)
                    {
                        LastRatingStars =
                            new string('★', latest.Rating) +
                            new string('☆', Math.Max(0, 5 - latest.Rating));

                        LastRemarks =
                            string.IsNullOrWhiteSpace(latest.Remarks)
                                ? "No remarks."
                                : latest.Remarks;

                        LastEvaluatedAt =
                            string.IsNullOrWhiteSpace(latest.CreatedAt)
                                ? "Not available"
                                : latest.CreatedAt;
                    }
                    else
                    {
                        LastRatingStars = "No rating yet";
                        LastRemarks = "No remarks yet.";
                        LastEvaluatedAt = "Not evaluated yet";
                    }
                }
            }
        }

        [RelayCommand]
        public async Task ChangePasswordAsync()
        {
            if (string.IsNullOrWhiteSpace(CurrentPassword) ||
                string.IsNullOrWhiteSpace(NewPassword))
            {
                ErrorMessage = "Fill in your current and new password.";
                return;
            }

            if (NewPassword != ConfirmPassword)
            {
                ErrorMessage = "New passwords don't match.";
                return;
            }

            if (!FirebaseService.IsPasswordValid(NewPassword))
            {
                ErrorMessage = FirebaseService.PasswordRequirements;
                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";

                var userId = Preferences.Get("userId", "");
                var users = await _firebase.GetAllUsersAsync();
                var me = users.FirstOrDefault(u => u.UserId == userId);

                if (me == null)
                {
                    ErrorMessage = "Account could not be found.";
                    return;
                }

                // LoginAsync correctly verifies plaintext against the stored PBKDF2 hash.
                var verifiedUser = await _firebase.LoginAsync(
                    me.Email,
                    CurrentPassword);

                if (verifiedUser == null || verifiedUser.UserId != userId)
                {
                    ErrorMessage = "Current password is incorrect.";
                    return;
                }

                verifiedUser.Password = NewPassword;

                // UpdateUserAsync validates and hashes the new password before saving.
                bool saved = await _firebase.UpdateUserAsync(verifiedUser);

                if (!saved)
                {
                    ErrorMessage =
                        "Couldn't save. Check your internet connection and try again.";
                    return;
                }

                CurrentPassword = "";
                NewPassword = "";
                ConfirmPassword = "";

                await Shell.Current.DisplayAlert(
                    "Success",
                    "Password updated.",
                    "OK");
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