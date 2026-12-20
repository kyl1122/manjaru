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
    // Wraps a coordinator with a checkbox state for the multi-select list -
    // replaces the old flow of picking one coordinator from a Picker and then
    // separately picking their branch again from a second, redundant Picker.
    public partial class SelectableCoordinator : ObservableObject
    {
        public UserModel Coordinator { get; }
        [ObservableProperty] private bool isChecked;

        public string Username => Coordinator.Username;
        public string BranchName => Coordinator.BranchName;

        public SelectableCoordinator(UserModel coordinator)
        {
            Coordinator = coordinator;
        }
    }

    public partial class CreateTaskViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private string title = "";
        [ObservableProperty] private string description = "";
        [ObservableProperty] private string selectedPriority = "Normal";
        [ObservableProperty] private DateTime deadline = DateTime.Today.AddDays(1);
        [ObservableProperty] private TimeSpan deadlineTime = DateTime.Now.TimeOfDay;
        [ObservableProperty] private string errorMessage = "";
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private ObservableCollection<SelectableCoordinator> coordinators = new();

        // Floor for the deadline DatePicker - today only, never a day in the past.
        // Read-only and evaluated once when the page is constructed, which is fine
        // since a task creation session never spans midnight.
        public DateTime MinDeadline => DateTime.Today;

        // Admin assigns across branch coordinators; a Coordinator assigns within
        // their own branch's employees instead. Both cases reuse the exact same
        // SelectableCoordinator wrapper and Coordinators collection below - it
        // only cares about Username/BranchName, not the wrapped user's role.
        public bool IsAdmin => Preferences.Get("userRole", "") == "Admin";

        public string AssignSectionLabel => IsAdmin
            ? "Assign to (check one or more branch coordinators)"
            : "Assign to (check one or more employees)";

        public CreateTaskViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            var users = await _firebase.GetAllUsersAsync();

            if (IsAdmin)
            {
                Coordinators = new ObservableCollection<SelectableCoordinator>(
                    users.Where(u => u.Role == "Coordinator" && u.IsActive)
                         .OrderBy(u => u.BranchName)
                         .Select(u => new SelectableCoordinator(u)));
            }
            else
            {
                var myBranchId = Preferences.Get("branchId", "");

                Coordinators = new ObservableCollection<SelectableCoordinator>(
                    users.Where(u => u.Role == "Employee" && u.IsActive && u.BranchId == myBranchId)
                         .OrderBy(u => u.Username)
                         .Select(u => new SelectableCoordinator(u)));
            }
        }

        // Bound to each priority chip's tap gesture.
        [RelayCommand]
        public void SelectPriority(string priority)
        {
            SelectedPriority = priority;
        }

        [RelayCommand]
        public void ToggleCoordinator(SelectableCoordinator item)
        {
            if (item != null)
                item.IsChecked = !item.IsChecked;
        }

        // Convenience action above the list - checks everyone if not everyone
        // is already checked, otherwise clears all. Still just flips the same
        // checkboxes; there's no separate "assign to all" code path anymore.
        [RelayCommand]
        public void SelectAllCoordinators()
        {
            bool allAlreadyChecked =
                Coordinators.Count > 0 &&
                Coordinators.All(c => c.IsChecked);

            foreach (var c in Coordinators)
                c.IsChecked = !allAlreadyChecked;
        }

        [RelayCommand]
        public async Task CreateTaskAsync()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                ErrorMessage = "Please enter a task title.";
                return;
            }

            var targets = Coordinators.Where(c => c.IsChecked).ToList();

            if (targets.Count == 0)
            {
                ErrorMessage = "Check at least one branch coordinator to assign this to.";
                return;
            }

            try
            {
                IsLoading = true;
                ErrorMessage = "";

                int successCount = 0;
                int failCount = 0;
                string batchId = Guid.NewGuid().ToString();

                DateTime completeDeadline =
                    Deadline.Date.Add(DeadlineTime);

                foreach (var item in targets)
                {
                    var coordinator = item.Coordinator;

                    var task = new TaskModel
                    {
                        TaskId = Guid.NewGuid().ToString(),
                        BatchId = batchId,
                        Title = Title,
                        Description = Description,
                        Priority = SelectedPriority,
                        Status = "To Do",
                        AssignedTo = coordinator.UserId,
                        AssignedToName = coordinator.Username,
                        BranchId = coordinator.BranchId,
                        BranchName = coordinator.BranchName,

                        Deadline = completeDeadline.ToString("yyyy-MM-dd hh:mm tt"),

                        CreatedBy = Preferences.Get("userId", "")
                    };

                    bool taskSaved = await _firebase.CreateTaskAsync(task);

                    if (!taskSaved)
                    {
                        failCount++;
                        continue;
                    }

                    var notif = new NotificationModel
                    {
                        NotifId = Guid.NewGuid().ToString(),
                        Title = "New Task Assigned",
                        Message = $"You have a new task: {Title}",
                        UserId = coordinator.UserId,
                        IsRead = false
                    };

                    await _firebase.CreateNotificationAsync(notif);

                    successCount++;
                }

                if (successCount == 0)
                {
                    ErrorMessage =
                        "Couldn't save the task. Check your internet connection and try again.";
                    return;
                }

                string message = targets.Count > 1
                    ? $"Task assigned to {successCount} {(IsAdmin ? "coordinator(s)" : "employee(s)")}."
                    : "Task created!";

                if (failCount > 0)
                    message += $" ({failCount} failed to save - check your connection.)";

                await Shell.Current.DisplayAlert(
                    "Success",
                    message,
                    "OK");

                await Shell.Current.GoToAsync("..");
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