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
    // The branch's "own page" - reached by tapping its card on Manage Branches.
    // Shows who coordinates it, how many staff it has, and every task assigned
    // there, filterable by status. Tapping a task opens the exact same Task
    // Detail page Admin already uses everywhere else, so nothing new had to
    // be built just to view one task's full details.
    [QueryProperty(nameof(BranchId), "branchId")]
    [QueryProperty(nameof(BranchName), "branchName")]
    public partial class BranchDetailViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private List<TaskModel> _allBranchTasks = new();

        [ObservableProperty] private string branchId = "";
        [ObservableProperty] private string branchName = "";
        [ObservableProperty] private string location = "";
        [ObservableProperty] private bool isActive = true;

        [ObservableProperty] private string coordinatorName = "No coordinator assigned";
        [ObservableProperty] private string coordinatorEmail = "";
        [ObservableProperty] private bool hasCoordinator = false;
        [ObservableProperty] private int employeeCount = 0;

        [ObservableProperty] private ObservableCollection<TaskModel> tasks = new();
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private bool isEmpty = false;
        [ObservableProperty] private string selectedFilter = "All";

        [ObservableProperty] private int totalTasks = 0;
        [ObservableProperty] private int pendingTasks = 0;
        [ObservableProperty] private int ongoingTasks = 0;
        [ObservableProperty] private int doneTasks = 0;

        public BranchDetailViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;
                SelectedFilter = "All";

                var branches = await _firebase.GetAllBranchesAsync();
                var branch = branches.FirstOrDefault(b => b.BranchId == BranchId);
                if (branch != null)
                {
                    BranchName = branch.BranchName;
                    Location = branch.Location;
                    IsActive = branch.IsActive;
                }

                var allUsers = await _firebase.GetAllUsersAsync();
                var coordinator = allUsers.FirstOrDefault(u =>
                    u.Role == "Coordinator" && u.IsActive && u.BranchId == BranchId);
                CoordinatorName = coordinator?.Username ?? "No coordinator assigned";
                CoordinatorEmail = coordinator?.Email ?? "";
                HasCoordinator = coordinator != null;
                EmployeeCount = allUsers.Count(u =>
                    u.Role == "Employee" && u.IsActive && u.BranchId == BranchId);

                _allBranchTasks = await _firebase.GetTasksByBranchAsync(BranchId);
                TotalTasks = _allBranchTasks.Count;
                PendingTasks = _allBranchTasks.Count(t => t.Status == "To Do");
                OngoingTasks = _allBranchTasks.Count(t => t.Status == "Ongoing");
                DoneTasks = _allBranchTasks.Count(t => t.Status == "Done");

                ApplyFilter();
            }
            catch { }
            finally { IsLoading = false; }
        }

        [RelayCommand]
        public void FilterTasks(string filter)
        {
            SelectedFilter = filter;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var filtered = SelectedFilter == "All"
                ? _allBranchTasks.AsEnumerable()
                : _allBranchTasks.Where(t => t.Status == SelectedFilter);

            var result = filtered.OrderByDescending(t => t.CreatedAt).ToList();
            Tasks = new ObservableCollection<TaskModel>(result);
            IsEmpty = result.Count == 0;
        }

        [RelayCommand]
        public async Task GoToTaskDetailAsync(TaskModel task)
        {
            if (task == null) return;
            await Shell.Current.GoToAsync($"TaskDetailAdminPage?taskId={task.TaskId}");
        }

        [RelayCommand]
        public async Task GoToEmployeesAsync()
        {
            string id = Uri.EscapeDataString(BranchId);
            string name = Uri.EscapeDataString(BranchName);
            await Shell.Current.GoToAsync($"ManageEmployeesPage?branchId={id}&branchName={name}");
        }

        // Jumps straight into the call for THIS branch - Admin lands in the
        // room directly instead of having to re-pick it from the dropdown
        // on Voice Call, since we already know which branch they mean here.
        [RelayCommand]
        public async Task GoToCallBranchAsync()
        {
            string id = Uri.EscapeDataString(BranchId);
            await Shell.Current.GoToAsync($"VoiceCallPage?branchId={id}");
        }

        [RelayCommand]
        public async Task GoBackAsync() => await Shell.Current.GoToAsync("..");
    }
}
