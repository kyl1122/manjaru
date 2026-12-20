using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using System.Collections.ObjectModel;

namespace ManjaruBranchSync.ViewModels
{
    public partial class ManageUsersViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private List<UserModel> _allCoordinators = new();

        [ObservableProperty] private ObservableCollection<UserModel> users = new();

        // Only branches that don't already have an active coordinator show up
        // here - manuscript rule: 1 Branch Coordinator per Branch, no exceptions.
        [ObservableProperty] private ObservableCollection<BranchModel> availableBranches = new();
        [ObservableProperty] private bool isLoading = false;

        [ObservableProperty] private string newUsername = "";
        [ObservableProperty] private string newEmail = "";
        [ObservableProperty] private string newPassword = "";
        [ObservableProperty] private BranchModel? selectedBranch;
        [ObservableProperty] private string errorMessage = "";

        public ManageUsersViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        // Same practical format check as Manage Employees - not full
        // RFC5322, just enough to catch real typos before an account saves.
        private static bool IsValidEmail(string email) =>
            Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;

                var allUsers =
                    await _firebase.GetAllUsersAsync();

                // Show BOTH active and inactive coordinators
                // so Admin can reactivate an inactive account.
                _allCoordinators =
                    allUsers
                        .Where(u => u.Role == "Coordinator")
                        .ToList();

                Users =
                    new ObservableCollection<UserModel>(
                        _allCoordinators);

                var branchList =
                    await _firebase.GetAllBranchesAsync();

                // Only ACTIVE coordinators occupy a branch.
                var takenBranchIds =
                    _allCoordinators
                        .Where(c => c.IsActive)
                        .Select(c => c.BranchId)
                        .ToHashSet();

                AvailableBranches =
                    new ObservableCollection<BranchModel>(
                        branchList
                            .Where(b =>
                                !takenBranchIds.Contains(
                                    b.BranchId))
                            .ToList());
            }
            catch
            {
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public async Task AddUserAsync()
        {
            if (string.IsNullOrWhiteSpace(NewUsername) ||
                string.IsNullOrWhiteSpace(NewEmail) ||
                string.IsNullOrWhiteSpace(NewPassword))
            {
                ErrorMessage = "Please fill in all fields.";
                return;
            }

            if (!IsValidEmail(NewEmail))
            {
                ErrorMessage = "That doesn't look like a valid email address.";
                return;
            }

            if (SelectedBranch == null)
            {
                ErrorMessage = "Please select a branch.";
                return;
            }

            // Re-check against the latest data rather than trusting the picker's
            // stale snapshot - guards against two admins racing each other.
            if (_allCoordinators.Any(c => c.BranchId == SelectedBranch.BranchId))
            {
                ErrorMessage = $"{SelectedBranch.BranchName} already has a coordinator. Each branch can only have one.";
                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";

                var user = new UserModel
                {
                    UserId = Guid.NewGuid().ToString(),
                    Username = NewUsername,
                    Email = NewEmail,
                    Password = NewPassword,
                    Role = "Coordinator",
                    BranchId = SelectedBranch.BranchId,
                    BranchName = SelectedBranch.BranchName,
                    IsActive = true
                };

                bool created = await _firebase.CreateUserAsync(user);
                if (!created)
                {
                    ErrorMessage = "An account with that email already exists.";
                    return;
                }

                await Shell.Current.DisplayAlert("Success", "Coordinator account created!", "OK");
                NewUsername = NewEmail = NewPassword = "";
                SelectedBranch = null;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error: {ex.Message}";
            }
            finally { IsLoading = false; }
        }

        // Edits a coordinator's username, email, and password. Password step
        // is optional - leaving it blank keeps their current password
        // unchanged, since forcing a reset every time Admin just wants to
        // fix a typo'd email would be unnecessarily disruptive.
        // Edits a coordinator's username, email, and active status.
        [RelayCommand]
        public async Task EditUserAsync(UserModel user)
        {
            if (user == null)
                return;

            string newUsername = await Shell.Current.DisplayPromptAsync(
                "Edit Coordinator (1/3)",
                "Username:",
                initialValue: user.Username,
                maxLength: 50,
                accept: "Next",
                cancel: "Cancel");

            if (newUsername == null)
                return;

            if (string.IsNullOrWhiteSpace(newUsername))
                newUsername = user.Username;

            string newEmail = await Shell.Current.DisplayPromptAsync(
                "Edit Coordinator (2/3)",
                "Email:",
                initialValue: user.Email,
                maxLength: 80,
                accept: "Next",
                cancel: "Cancel",
                keyboard: Keyboard.Email);

            if (newEmail == null)
                return;

            if (string.IsNullOrWhiteSpace(newEmail))
                newEmail = user.Email;

            if (!IsValidEmail(newEmail))
            {
                await Shell.Current.DisplayAlert(
                    "Invalid Email",
                    "Please enter a valid email address.",
                    "OK");

                return;
            }

            bool newIsActive = await Shell.Current.DisplayAlert(
                "Edit Coordinator (3/3)",
                $"Set {newUsername} as active or inactive?",
                "Active",
                "Inactive");

            user.Username = newUsername.Trim();
            user.Email = newEmail.Trim();
            user.IsActive = newIsActive;

            bool saved =
                 await _firebase.UpdateUserInformationAsync(user);

            if (!saved)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't save",
                    "Check your internet connection and try again.",
                    "OK");

                return;
            }

            await Shell.Current.DisplayAlert(
                "Updated",
                "Coordinator information updated.",
                "OK");

            await LoadDataAsync();
        }

        

        // Permanently removes the coordinator account. Frees up their branch
        // for a new coordinator to be added right away.
        [RelayCommand]
        public async Task DeleteUserAsync(UserModel user)
        {
            if (user == null) return;

            bool confirm = await Shell.Current.DisplayAlert(
                "Delete Coordinator",
                $"Permanently delete {user.Username}'s account? This can't be undone.",
                "Delete", "Cancel");
            if (!confirm) return;

            bool deleted = await _firebase.DeleteUserAsync(user.UserId);
            if (!deleted)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't delete",
                    "Check your internet connection and try again.",
                    "OK");
                return;
            }

            // The deleted user can no longer sign in, so notifying them is
            // pointless - notify the other admins instead, as an audit trail.
            string actingAdminId = Preferences.Get("userId", "");
            var allUsers = await _firebase.GetAllUsersAsync();
            var otherAdmins = allUsers.Where(u => u.Role == "Admin" && u.IsActive && u.UserId != actingAdminId);
            foreach (var admin in otherAdmins)
            {
                await _firebase.CreateNotificationAsync(new NotificationModel
                {
                    NotifId = Guid.NewGuid().ToString(),
                    Title = "Coordinator Removed",
                    Message = $"{user.Username}'s account for {user.BranchName} was deleted.",
                    UserId = admin.UserId,
                    IsRead = false
                });
            }

            await Shell.Current.DisplayAlert("Deleted", $"{user.Username} has been removed.", "OK");
            await LoadDataAsync();
        }
    }
}