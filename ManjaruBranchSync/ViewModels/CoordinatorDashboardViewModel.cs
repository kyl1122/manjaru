using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace ManjaruBranchSync.ViewModels
{
    public partial class CoordinatorDashboardViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private List<TaskModel> _branchTasks = new();
        private IDisposable? _notifSubscription;

        // ============================================================
        // TASK DATA
        // ============================================================

        [ObservableProperty]
        private ObservableCollection<TaskModel> myTasks = new();

        // Used specifically by EmployeeDashboardPage for:
        // All / To Do / Ongoing / Done
        [ObservableProperty]
        private ObservableCollection<TaskModel> filteredMyTasks = new();

        [ObservableProperty]
        private bool isLoading = false;

        [ObservableProperty]
        private int pendingCount = 0;

        [ObservableProperty]
        private int ongoingCount = 0;

        [ObservableProperty]
        private int completedCount = 0;

        [ObservableProperty]
        private int unreadNotifCount = 0;

        // Existing Coordinator dashboard stat filter.
        [ObservableProperty]
        private string activeStatFilter = "";

        // Employee dashboard filter.
        [ObservableProperty]
        private string statusFilter = "All";

        // ============================================================
        // COORDINATOR TASK VIEW
        // ============================================================

        // Coordinator:
        // AssignedToMe = tasks assigned to the coordinator
        // AssignedByMe = tasks created by coordinator for employees
        //
        // Employee:
        // Only AssignedToMe is effectively used.
        [ObservableProperty]
        private string taskViewMode = "AssignedToMe";

        private string _searchText = "";

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    if (IsEmployee)
                    {
                        ApplyEmployeeStatusFilter();
                    }
                    else
                    {
                        ApplyStatFilter(ActiveStatFilter);
                    }
                }
            }
        }

        // ============================================================
        // USER INFORMATION
        // ============================================================

        public string CoordinatorName =>
            Preferences.Get("username", "Coordinator");

        public string BranchId =>
            Preferences.Get("branchId", "");

        public string UserRole =>
            Preferences.Get("userRole", "");

        public bool IsEmployee =>
            string.Equals(
                UserRole,
                "Employee",
                StringComparison.OrdinalIgnoreCase);

        public bool IsCoordinator =>
            string.Equals(
                UserRole,
                "Coordinator",
                StringComparison.OrdinalIgnoreCase);

        // ============================================================
        // CONSTRUCTOR
        // ============================================================

        public CoordinatorDashboardViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        // ============================================================
        // LOAD DASHBOARD DATA
        // ============================================================

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;

                await _firebase.CheckAndSendDeadlineRemindersAsync();

                _branchTasks =
                    await _firebase.GetTasksByBranchAsync(BranchId);

                var myUserId =
                    Preferences.Get("userId", "");

                // Employee counts should only count tasks assigned to employee.
                if (IsEmployee)
                {
                    var employeeTasks =
                        _branchTasks.Where(
                            t => t.AssignedTo == myUserId);

                    PendingCount =
                        employeeTasks.Count(t =>
                            string.Equals(
                                t.Status,
                                "To Do",
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                t.Status,
                                "Pending",
                                StringComparison.OrdinalIgnoreCase));

                    OngoingCount =
                        employeeTasks.Count(t =>
                            string.Equals(
                                t.Status,
                                "Ongoing",
                                StringComparison.OrdinalIgnoreCase));

                    CompletedCount =
                        employeeTasks.Count(t =>
                            string.Equals(
                                t.Status,
                                "Done",
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                t.Status,
                                "Completed",
                                StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    // Existing Coordinator dashboard counts.
                    PendingCount =
                        _branchTasks.Count(
                            t => t.Status == "To Do");

                    OngoingCount =
                        _branchTasks.Count(
                            t => t.Status == "Ongoing");

                    CompletedCount =
                        _branchTasks.Count(
                            t => t.Status == "Done");
                }

                // Coordinator dashboard list.
                ApplyStatFilter(ActiveStatFilter);

                // Employee dashboard list.
                ApplyEmployeeStatusFilter();

                // Notification badge.
                await RefreshUnreadCountAsync();
            }
            catch
            {
                // Existing behavior retained.
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // COORDINATOR DASHBOARD FILTER
        // ============================================================

        // Used by Coordinator dashboard To Do / Ongoing / Done cards.
        [RelayCommand]
        public void GoToFilteredTasks(string status)
        {
            ActiveStatFilter =
                ActiveStatFilter == status ? "" : status;

            ApplyStatFilter(ActiveStatFilter);
        }

        // ============================================================
        // COORDINATOR ASSIGNED TO ME / ASSIGNED BY ME
        // ============================================================

        [RelayCommand]
        public void SelectTaskViewMode(string mode)
        {
            TaskViewMode = mode;

            ApplyStatFilter(ActiveStatFilter);
        }

        private void ApplyStatFilter(string status)
        {
            var myUserId =
                Preferences.Get("userId", "");

            IEnumerable<TaskModel> scoped;

            // Coordinator viewing tasks assigned by them.
            if (IsCoordinator &&
                TaskViewMode == "AssignedByMe")
            {
                var assignedByMe =
                    _branchTasks.Where(
                        t => t.CreatedBy == myUserId);

                if (string.IsNullOrEmpty(status))
                {
                    assignedByMe =
                        assignedByMe.Where(
                            t => t.Status != "Done");
                }
                else
                {
                    assignedByMe =
                        assignedByMe.Where(
                            t => t.Status == status);
                }

                var groupedTasks =
                    assignedByMe
                        .GroupBy(t =>
                            string.IsNullOrWhiteSpace(t.BatchId)
                                ? t.TaskId
                                : t.BatchId)
                        .Select(group =>
                        {
                            var displayTask =
                                group.First();

                            displayTask.AssignedToName =
                                string.Join(
                                    ", ",
                                    group
                                        .Where(t =>
                                            !string.IsNullOrWhiteSpace(
                                                t.AssignedToName))
                                        .Select(t =>
                                            t.AssignedToName)
                                        .Distinct());

                            return displayTask;
                        })
                        .ToList();

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    var search =
                        SearchText.Trim();

                    groupedTasks =
                        groupedTasks
                            .Where(t =>
                                (!string.IsNullOrWhiteSpace(t.Title) &&
                                 t.Title.Contains(
                                     search,
                                     StringComparison.OrdinalIgnoreCase))
                                ||
                                (!string.IsNullOrWhiteSpace(t.Description) &&
                                 t.Description.Contains(
                                     search,
                                     StringComparison.OrdinalIgnoreCase))
                                ||
                                (!string.IsNullOrWhiteSpace(t.AssignedToName) &&
                                 t.AssignedToName.Contains(
                                     search,
                                     StringComparison.OrdinalIgnoreCase)))
                            .ToList();
                }

                MyTasks =
                    new ObservableCollection<TaskModel>(
                        groupedTasks);

                return;
            }
            else
            {
                // Coordinator assigned-to-me OR Employee.
                scoped =
                    _branchTasks.Where(
                        t => t.AssignedTo == myUserId);
            }

            IEnumerable<TaskModel> filtered;

            if (string.IsNullOrEmpty(status))
            {
                // Existing Coordinator behavior:
                // Done tasks are hidden from default active list.
                filtered =
                    scoped.Where(
                        t => t.Status != "Done");
            }
            else
            {
                filtered =
                    scoped.Where(
                        t => t.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search =
                    SearchText.Trim();

                filtered =
                    filtered.Where(t =>
                        (!string.IsNullOrWhiteSpace(t.Title) &&
                         t.Title.Contains(
                             search,
                             StringComparison.OrdinalIgnoreCase))
                        ||
                        (!string.IsNullOrWhiteSpace(t.Description) &&
                         t.Description.Contains(
                             search,
                             StringComparison.OrdinalIgnoreCase))
                        ||
                        (!string.IsNullOrWhiteSpace(t.AssignedToName) &&
                         t.AssignedToName.Contains(
                             search,
                             StringComparison.OrdinalIgnoreCase)));
            }

            MyTasks =
                new ObservableCollection<TaskModel>(
                    filtered.ToList());
        }

        // ============================================================
        // EMPLOYEE DASHBOARD FILTER
        // ============================================================

        // Used by:
        //
        // All
        // To Do
        // Ongoing
        // Done
        //
        // buttons on EmployeeDashboardPage.
        [RelayCommand]
        public void SelectStatusFilter(string filter)
        {
            if (!IsEmployee)
                return;

            StatusFilter =
                string.IsNullOrWhiteSpace(filter)
                    ? "All"
                    : filter;

            ApplyEmployeeStatusFilter();
        }

        private void ApplyEmployeeStatusFilter()
        {
            if (!IsEmployee)
            {
                FilteredMyTasks =
                    new ObservableCollection<TaskModel>();

                return;
            }

            var myUserId =
                Preferences.Get("userId", "");

            // Employee can only see tasks assigned directly to them.
            IEnumerable<TaskModel> tasks =
                _branchTasks.Where(
                    t => t.AssignedTo == myUserId);

            switch (StatusFilter)
            {
                case "To Do":

                    tasks =
                        tasks.Where(t =>
                            string.Equals(
                                t.Status,
                                "To Do",
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                t.Status,
                                "Pending",
                                StringComparison.OrdinalIgnoreCase));

                    break;

                case "Ongoing":

                    tasks =
                        tasks.Where(t =>
                            string.Equals(
                                t.Status,
                                "Ongoing",
                                StringComparison.OrdinalIgnoreCase));

                    break;

                case "Done":

                    tasks =
                        tasks.Where(t =>
                            string.Equals(
                                t.Status,
                                "Done",
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                t.Status,
                                "Completed",
                                StringComparison.OrdinalIgnoreCase));

                    break;

                case "All":
                default:

                    // Show every task assigned to this employee.
                    break;
            }

            // Keep search compatible with Employee filtering.
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search =
                    SearchText.Trim();

                tasks =
                    tasks.Where(t =>
                        (!string.IsNullOrWhiteSpace(t.Title) &&
                         t.Title.Contains(
                             search,
                             StringComparison.OrdinalIgnoreCase))
                        ||
                        (!string.IsNullOrWhiteSpace(t.Description) &&
                         t.Description.Contains(
                             search,
                             StringComparison.OrdinalIgnoreCase)));
            }

            FilteredMyTasks =
                new ObservableCollection<TaskModel>(
                    tasks.ToList());
        }

        // ============================================================
        // NOTIFICATIONS
        // ============================================================

        public void StartListening()
        {
            _notifSubscription?.Dispose();

            var userId =
                Preferences.Get("userId", "");

            _notifSubscription =
                _firebase
                    .ObserveNotifications(userId)
                    .Subscribe(_ =>
                        MainThread.BeginInvokeOnMainThread(
                            async () =>
                                await RefreshUnreadCountAsync()));
        }

        public void StopListening()
        {
            _notifSubscription?.Dispose();

            _notifSubscription = null;
        }

        private async Task RefreshUnreadCountAsync()
        {
            var userId =
                Preferences.Get("userId", "");

            var list =
                await _firebase.GetNotificationsAsync(userId);

            UnreadNotifCount =
                list.Count(n => !n.IsRead);
        }

        partial void OnUnreadNotifCountChanged(int value)
        {
            OnPropertyChanged(
                nameof(HasUnreadNotifs));
        }

        public bool HasUnreadNotifs =>
            UnreadNotifCount > 0;

        // ============================================================
        // TASK DETAILS
        // ============================================================

        [RelayCommand]
        public async Task GoToTaskDetailAsync(
            TaskModel task)
        {
            if (task == null ||
                string.IsNullOrWhiteSpace(task.TaskId))
            {
                return;
            }

            await Shell.Current.GoToAsync(
                $"TaskDetailCoordinatorPage?taskId={task.TaskId}");
        }

        // ============================================================
        // NOTIFICATIONS PAGE
        // ============================================================

        [RelayCommand]
        public async Task GoToNotificationsAsync()
        {
            await Shell.Current.GoToAsync(
                "CoordinatorNotificationsPage");
        }

        // ============================================================
        // VOICE CALL
        // ============================================================

        [RelayCommand]
        public async Task GoToVoiceCallAsync()
        {
            await Shell.Current.GoToAsync(
                "VoiceCallPage");
        }

        // ============================================================
        // CALENDAR
        // ============================================================

        [RelayCommand]
        public async Task GoToCalendarAsync()
        {
            await Shell.Current.GoToAsync(
                "CalendarPage");
        }

        // ============================================================
        // MANAGE EMPLOYEES
        // ============================================================

        [RelayCommand]
        public async Task GoToManageEmployeesAsync()
        {
            await Shell.Current.GoToAsync(
                "ManageEmployeesPage");
        }

        // ============================================================
        // CREATE TASK
        // ============================================================

        [RelayCommand]
        public async Task GoToCreateTaskAsync()
        {
            await Shell.Current.GoToAsync(
                "CreateTaskPage");
        }

        // ============================================================
        // REPORTS
        // ============================================================

        [RelayCommand]
        public async Task GoToReportsAsync()
        {
            await Shell.Current.GoToAsync(
                "ReportsPage");
        }

        // ============================================================
        // FEEDBACK
        // ============================================================

        [RelayCommand]
        public async Task GoToFeedbackAsync()
        {
            await Shell.Current.GoToAsync(
                "FeedbackInboxPage");
        }

        // ============================================================
        // PROFILE
        // ============================================================

        [RelayCommand]
        public async Task GoToManageAccountAsync()
        {
            await Shell.Current.GoToAsync(
                "ManageAccountPage");
        }

        // ============================================================
        // LOGOUT
        // ============================================================

        [RelayCommand]
        public async Task LogoutAsync()
        {
            bool confirm =
                await Shell.Current.DisplayAlert(
                    "Logout",
                    "Are you sure?",
                    "Yes",
                    "No");

            if (!confirm)
                return;

            StopListening();

            Preferences.Clear();

            await Shell.Current.GoToAsync(
                "//LoginPage");
        }
    }
}