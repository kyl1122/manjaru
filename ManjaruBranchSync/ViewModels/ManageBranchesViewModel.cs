using System;
using System.Collections.Generic;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using System.Collections.ObjectModel;

namespace ManjaruBranchSync.ViewModels
{
    // One branch card on the Manage Branches list. Wraps the raw BranchModel
    // with the coordinator/staff/task numbers the card displays - kept as a
    // separate object (not extra fields on BranchModel itself) so none of
    // these computed counts ever get written back to Firebase when
    // AddBranchAsync/DeleteBranchAsync save the underlying Branch.
    public partial class BranchCardItem : ObservableObject
    {
        public BranchModel Branch { get; set; } = new();
        public string BranchId => Branch.BranchId;
        public string BranchName => Branch.BranchName;
        public string Location => Branch.Location;
        public bool IsActive => Branch.IsActive;

        [ObservableProperty] private int totalTasks;
        [ObservableProperty] private int pendingTasks;
        [ObservableProperty] private int ongoingTasks;
        [ObservableProperty] private int doneTasks;

        [ObservableProperty] private string coordinatorName = "";
        [ObservableProperty] private bool hasCoordinator;
        [ObservableProperty] private int employeeCount;
    }

    public partial class ManageBranchesViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private ObservableCollection<BranchCardItem> branches = new();
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private string newBranchName = "";
        [ObservableProperty] private string newLocation = "";
        [ObservableProperty] private string errorMessage = "";

        public ManageBranchesViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadBranchesAsync()
        {
            try
            {
                IsLoading = true;

                var branchList = await _firebase.GetAllBranchesAsync();
                var allTasks = await _firebase.GetAllTasksAsync();
                var allUsers = await _firebase.GetAllUsersAsync();

                var cards = branchList.Select(b =>
                {
                    var branchTasks = allTasks.Where(t => t.BranchId == b.BranchId).ToList();
                    var coordinator = allUsers.FirstOrDefault(u =>
                        u.Role == "Coordinator" && u.IsActive && u.BranchId == b.BranchId);

                    return new BranchCardItem
                    {
                        Branch = b,
                        TotalTasks = branchTasks.Count,
                        PendingTasks = branchTasks.Count(t => t.Status == "To Do"),
                        OngoingTasks = branchTasks.Count(t => t.Status == "Ongoing"),
                        DoneTasks = branchTasks.Count(t => t.Status == "Done"),
                        CoordinatorName = coordinator?.Username ?? "No coordinator assigned",
                        HasCoordinator = coordinator != null,
                        EmployeeCount = allUsers.Count(u =>
                            u.Role == "Employee" && u.IsActive && u.BranchId == b.BranchId)
                    };
                }).ToList();

                Branches = new ObservableCollection<BranchCardItem>(cards);
            }
            catch { }
            finally { IsLoading = false; }
        }

        // Tapping the card body opens the branch's own page - overview,
        // coordinator, staff count, and every task assigned there.
        [RelayCommand]
        public async Task GoToBranchDetailAsync(BranchCardItem item)
        {
            if (item == null) return;
            string id = Uri.EscapeDataString(item.BranchId);
            string name = Uri.EscapeDataString(item.BranchName);
            await Shell.Current.GoToAsync($"BranchDetailPage?branchId={id}&branchName={name}");
        }

        // Edits every editable field on a branch - name, location, and active
        // status. Sequential prompts, same low-risk pattern already proven
        // for feedback replies, but now covers all three fields BranchModel
        // actually has (previously missed Active status entirely).
        [RelayCommand]
        public async Task EditBranchAsync(BranchCardItem item)
        {
            if (item == null) return;

            string newName = await Shell.Current.DisplayPromptAsync(
                "Edit Branch (1/3)", "Branch name:", initialValue: item.BranchName,
                maxLength: 60, accept: "Next", cancel: "Cancel");
            if (newName == null) return; // user cancelled
            if (string.IsNullOrWhiteSpace(newName)) newName = item.BranchName;

            string newLocation = await Shell.Current.DisplayPromptAsync(
                "Edit Branch (2/3)", "Location:", initialValue: item.Location,
                maxLength: 100, accept: "Next", cancel: "Cancel");
            if (newLocation == null) return;
            if (string.IsNullOrWhiteSpace(newLocation)) newLocation = item.Location;

            bool newIsActive = await Shell.Current.DisplayAlert(
                "Edit Branch (3/3)",
                $"Is {newName} active?\n\nAn inactive branch stays in the system but is flagged as no longer operating.",
                "Active", "Inactive");

            item.Branch.BranchName = newName;
            item.Branch.Location = newLocation;
            item.Branch.IsActive = newIsActive;

            bool saved = await _firebase.UpdateBranchAsync(item.Branch);
            if (!saved)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't save", "Check your internet connection and try again.", "OK");
                return;
            }

            await LoadBranchesAsync();
        }

        [RelayCommand]
        public async Task AddBranchAsync()
        {
            if (string.IsNullOrWhiteSpace(NewBranchName) ||
                string.IsNullOrWhiteSpace(NewLocation))
            {
                ErrorMessage = "Please fill in all fields.";
                return;
            }

            var branch = new BranchModel
            {
                BranchId = Guid.NewGuid().ToString(),
                BranchName = NewBranchName,
                Location = NewLocation,
                IsActive = true
            };

            bool saved = await _firebase.CreateBranchAsync(branch);
            if (!saved)
            {
                ErrorMessage = "Couldn't save the branch. Check your internet connection and try again.";
                return;
            }

            await Shell.Current.DisplayAlert("Success", "Branch added!", "OK");
            NewBranchName = NewLocation = ErrorMessage = "";
            await LoadBranchesAsync();
        }

        [RelayCommand]
        public async Task DeleteBranchAsync(BranchModel branch)
        {
            if (branch == null) return;

            var allUsers = await _firebase.GetAllUsersAsync();
            var coordinator = allUsers.FirstOrDefault(u =>
                u.Role == "Coordinator" && u.IsActive && u.BranchId == branch.BranchId);

            if (coordinator != null)
            {
                await Shell.Current.DisplayAlert(
                    "Can't delete yet",
                    $"{branch.BranchName} still has a coordinator ({coordinator.Username}). " +
                    "Remove that account first from Manage Users, then delete the branch.",
                    "OK");
                return;
            }

            bool confirm = await Shell.Current.DisplayAlert(
                "Delete Branch",
                $"Permanently delete {branch.BranchName}? This can't be undone.",
                "Delete", "Cancel");
            if (!confirm) return;

            bool deleted = await _firebase.DeleteBranchAsync(branch.BranchId);
            if (!deleted)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't delete",
                    "Check your internet connection and try again.",
                    "OK");
                return;
            }

            string actingAdminId = Preferences.Get("userId", "");
            var otherAdmins = allUsers.Where(u => u.Role == "Admin" && u.IsActive && u.UserId != actingAdminId);
            foreach (var admin in otherAdmins)
            {
                await _firebase.CreateNotificationAsync(new NotificationModel
                {
                    NotifId = Guid.NewGuid().ToString(),
                    Title = "Branch Deleted",
                    Message = $"{branch.BranchName} was deleted.",
                    UserId = admin.UserId,
                    IsRead = false
                });
            }

            await Shell.Current.DisplayAlert("Deleted", $"{branch.BranchName} has been removed.", "OK");
            await LoadBranchesAsync();
        }
    }
}
