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
    // Branch-Coordinator-only screen: unlike Manage Users (Admin-side, one
    // Coordinator per branch), a Coordinator can add as many Employees to
    // their own branch as they need.
    //
    // Also reachable by Admin, tapping into a specific branch from Manage
    // Branches - branchId/branchName arrive as query params in that case.
    // With no query params (the Coordinator's own "Team" tab), it falls back
    // to the signed-in user's own branch exactly as before.
    [QueryProperty(nameof(BranchIdParam), "branchId")]
    [QueryProperty(nameof(BranchNameParam), "branchName")]
    public partial class ManageEmployeesViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty]
        private ObservableCollection<UserModel> employees = new();

        [ObservableProperty]
        private bool isLoading = false;

        // Team roster info shown above the employee list - who runs this branch,
        // so the page reads as "the whole team", not just a CRUD list.
        [ObservableProperty]
        private string adminName = "No admin found";

        [ObservableProperty]
        private string coordinatorName = "No coordinator assigned";

        [ObservableProperty]
        private bool coordinatorIsMe = false;

        // Same "raise the computed property's change manually" pattern used by
        // HasUnreadNotifs elsewhere in this codebase - CoordinatorDisplayName
        // depends on two other observable properties, so both need to poke it.
        partial void OnCoordinatorNameChanged(string value) =>
            OnPropertyChanged(nameof(CoordinatorDisplayName));

        partial void OnCoordinatorIsMeChanged(bool value) =>
            OnPropertyChanged(nameof(CoordinatorDisplayName));

        public string CoordinatorDisplayName =>
            CoordinatorIsMe
                ? $"{CoordinatorName} (Me)"
                : CoordinatorName;

        [ObservableProperty]
        private string newUsername = "";

        [ObservableProperty]
        private string newEmail = "";

        [ObservableProperty]
        private string newPassword = "";

        [ObservableProperty]
        private string newRole = "Employee";

        [ObservableProperty]
        private string errorMessage = "";

        // Tapping an employee row opens this inline "Employee Information" panel
        // instead of a separate page - same pattern as the Add Staff form below,
        // keeps everything on one screen like the mockup shows.
        [ObservableProperty]
        private UserModel? selectedEmployee;

        partial void OnSelectedEmployeeChanged(UserModel? value) =>
            OnPropertyChanged(nameof(HasSelectedEmployee));

        public bool HasSelectedEmployee =>
            SelectedEmployee != null;

        [ObservableProperty]
        private string branchIdParam = "";

        [ObservableProperty]
        private string branchNameParam = "";

        public string BranchId =>
            string.IsNullOrWhiteSpace(BranchIdParam)
                ? Preferences.Get("branchId", "")
                : BranchIdParam;

        public string BranchName =>
            string.IsNullOrWhiteSpace(BranchNameParam)
                ? Preferences.Get("branchName", "")
                : BranchNameParam;

        // Coordinators manage staff (add/remove); Employees only ever get a
        // read-only roster - your mockup draws these as two different screens
        // (Admin/Coordinator get Add Staff + Remove, Employee gets neither),
        // and this page was letting an Employee account do both, which isn't
        // just a visual mismatch - it's a real role-permission gap.
        public bool IsEmployee =>
            Preferences.Get("userRole", "") == "Employee";

        public bool CanManageStaff =>
            !IsEmployee;

        // Only Admin can add new employees.
        public bool CanAddStaff =>
            Preferences.Get("userRole", "") == "Admin";

        public ManageEmployeesViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        // Practical format check, not full RFC5322 - catches the typos that
        // actually happen (missing @, missing domain) without being so strict
        // it rejects real addresses. Static since it doesn't touch any state.
        private static bool IsValidEmail(string email) =>
            Regex.IsMatch(
                email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;

                var allUsers =
                    await _firebase.GetAllUsersAsync();

                Employees =
                    new ObservableCollection<UserModel>(
                        allUsers
                            .Where(u =>
                                u.Role == "Employee" &&
                                u.IsActive &&
                                u.BranchId == BranchId)
                            .OrderBy(u => u.Username)
                            .ToList());

                var admin =
                    allUsers.FirstOrDefault(
                        u =>
                            u.Role == "Admin" &&
                            u.IsActive);

                AdminName =
                    admin?.Username ??
                    "No admin found";

                var coordinator =
                    allUsers.FirstOrDefault(u =>
                        u.Role == "Coordinator" &&
                        u.IsActive &&
                        u.BranchId == BranchId);

                CoordinatorName =
                    coordinator?.Username ??
                    "No coordinator assigned";

                string myUserId =
                    Preferences.Get(
                        "userId",
                        "");

                CoordinatorIsMe =
                    coordinator != null &&
                    coordinator.UserId == myUserId;
            }
            catch
            {
            }
            finally
            {
                IsLoading = false;
            }
        }

        // Reuses the same branch voice channel as everywhere else in the app -
        // this isn't a call to that one specific person, it opens the shared
        // line for this branch, same as the dashboard's Call button. Passing
        // branchId lets Admin skip re-picking it from the dropdown; it's a
        // no-op for Coordinators/Employees, who auto-join their own branch anyway.
        [RelayCommand]
        public async Task GoToVoiceCallAsync() =>
            await Shell.Current.GoToAsync(
                $"VoiceCallPage?branchId={Uri.EscapeDataString(BranchId)}");

        [RelayCommand]
        public void SelectEmployee(UserModel employee)
        {
            if (IsEmployee)
                return;

            SelectedEmployee =
                (SelectedEmployee?.UserId ==
                 employee?.UserId)
                    ? null
                    : employee;
        }

        // Edits an existing employee's username, email, and active status.
        [RelayCommand]
        public async Task EditEmployeeAsync(UserModel employee)
        {
            if (employee == null || IsEmployee)
                return;

            string newUsername =
                await Shell.Current.DisplayPromptAsync(
                    "Edit Employee (1/3)",
                    "Username:",
                    initialValue: employee.Username,
                    maxLength: 50,
                    accept: "Next",
                    cancel: "Cancel");

            if (newUsername == null)
                return;

            if (string.IsNullOrWhiteSpace(newUsername))
                newUsername = employee.Username;

            string newEmail =
                await Shell.Current.DisplayPromptAsync(
                    "Edit Employee (2/3)",
                    "Email:",
                    initialValue: employee.Email,
                    maxLength: 80,
                    accept: "Next",
                    cancel: "Cancel",
                    keyboard: Keyboard.Email);

            if (newEmail == null)
                return;

            if (string.IsNullOrWhiteSpace(newEmail))
                newEmail = employee.Email;

            if (!IsValidEmail(newEmail))
            {
                await Shell.Current.DisplayAlert(
                    "Invalid Email",
                    "Please enter a valid email address.",
                    "OK");

                return;
            }

            bool newIsActive =
                await Shell.Current.DisplayAlert(
                    "Edit Employee (3/3)",
                    $"Set {newUsername} as active or inactive?",
                    "Active",
                    "Inactive");

            string previousUsername =
                employee.Username;

            string previousEmail =
                employee.Email;

            bool previousIsActive =
                employee.IsActive;

            employee.Username =
                newUsername.Trim();

            employee.Email =
                newEmail.Trim();

            employee.IsActive =
                newIsActive;

            bool saved =
                await _firebase.UpdateUserInformationAsync(
                    employee);

            if (!saved)
            {
                // Restore the previous values if Firebase update fails.
                employee.Username =
                    previousUsername;

                employee.Email =
                    previousEmail;

                employee.IsActive =
                    previousIsActive;

                await Shell.Current.DisplayAlert(
                    "Couldn't save",
                    "Check your internet connection and try again.",
                    "OK");

                return;
            }

            await Shell.Current.DisplayAlert(
                "Updated",
                "Employee information updated.",
                "OK");

            SelectedEmployee = null;

            await LoadDataAsync();
        }

        [RelayCommand]
        public async Task ToggleActiveAsync()
        {
            if (IsEmployee ||
                SelectedEmployee == null)
                return;

            bool goingActive =
                !SelectedEmployee.IsActive;

            string action =
                goingActive
                    ? "Activate"
                    : "Deactivate";

            bool confirm =
                await Shell.Current.DisplayAlert(
                    action,
                    $"{action} {SelectedEmployee.Username}'s account?",
                    action,
                    "Cancel");

            if (!confirm)
                return;

            SelectedEmployee.IsActive =
                goingActive;

            bool saved =
                await _firebase.UpdateUserInformationAsync(
                    SelectedEmployee);

            if (!saved)
            {
                SelectedEmployee.IsActive =
                    !goingActive;

                await Shell.Current.DisplayAlert(
                    "Couldn't update",
                    "Check your internet connection and try again.",
                    "OK");

                return;
            }

            SelectedEmployee = null;

            await LoadDataAsync();
        }

        [RelayCommand]
        public async Task AddEmployeeAsync()
        {
            // Only Admin can add staff.
            if (!CanAddStaff)
            {
                await Shell.Current.DisplayAlert(
                    "Access Denied",
                    "Only Admin can add employees.",
                    "OK");

                return;
            }

            if (string.IsNullOrWhiteSpace(NewUsername) ||
                string.IsNullOrWhiteSpace(NewEmail) ||
                string.IsNullOrWhiteSpace(NewPassword))
            {
                ErrorMessage =
                    "Please fill in all fields.";

                return;
            }

            if (!IsValidEmail(NewEmail))
            {
                ErrorMessage =
                    "That doesn't look like a valid email address.";

                return;
            }

            if (!FirebaseService.IsPasswordValid(NewPassword))
            {
                ErrorMessage =
                    FirebaseService.PasswordRequirements;

                return;
            }

            // A branch only ever has one Coordinator - this is the same rule
            // Manage Users enforces by only listing coordinator-less branches;
            // here the branch is already fixed, so it's checked directly instead.
            if (NewRole == "Coordinator" &&
                CoordinatorName != "No coordinator assigned")
            {
                ErrorMessage =
                    $"{BranchName} already has a coordinator ({CoordinatorName}). Remove them first, or pick Employee instead.";

                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";

                var user =
                    new UserModel
                    {
                        UserId =
                            Guid.NewGuid().ToString(),

                        Username =
                            NewUsername,

                        Email =
                            NewEmail,

                        Password =
                            NewPassword,

                        Role =
                            NewRole,

                        BranchId =
                            BranchId,

                        BranchName =
                            BranchName,

                        IsActive =
                            true
                    };

                bool created =
                    await _firebase.CreateUserAsync(
                        user);

                if (!created)
                {
                    ErrorMessage =
                        "An account with that email already exists.";

                    return;
                }

                await Shell.Current.DisplayAlert(
                    "Success",
                    $"{NewUsername} added to {BranchName} as {NewRole}.",
                    "OK");

                NewUsername =
                    NewEmail =
                    NewPassword =
                    "";

                NewRole =
                    "Employee";

                await LoadDataAsync();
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

        [RelayCommand]
        public async Task DeleteEmployeeAsync(
            UserModel employee)
        {
            if (IsEmployee)
                return;

            if (employee == null)
                return;

            bool confirm =
                await Shell.Current.DisplayAlert(
                    "Remove Employee",
                    $"Permanently remove {employee.Username} from {BranchName}?",
                    "Remove",
                    "Cancel");

            if (!confirm)
                return;

            bool deleted =
                await _firebase.DeleteUserAsync(
                    employee.UserId);

            if (!deleted)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't remove",
                    "Check your internet connection and try again.",
                    "OK");

                return;
            }

            // The coordinator is the one acting here, so let the admins know -
            // they're the oversight role and always have a reachable inbox.
            var allUsers =
                await _firebase.GetAllUsersAsync();

            var admins =
                allUsers.Where(
                    u =>
                        u.Role == "Admin" &&
                        u.IsActive);

            foreach (var admin in admins)
            {
                await _firebase.CreateNotificationAsync(
                    new NotificationModel
                    {
                        NotifId =
                            Guid.NewGuid().ToString(),

                        Title =
                            "Employee Removed",

                        Message =
                            $"{employee.Username} was removed from {BranchName}.",

                        UserId =
                            admin.UserId,

                        IsRead =
                            false
                    });
            }

            await Shell.Current.DisplayAlert(
                "Removed",
                $"{employee.Username} has been removed.",
                "OK");

            await LoadDataAsync();
        }
    }
}