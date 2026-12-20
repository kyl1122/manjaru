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
    public partial class AdminDashboardViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private IDisposable? _notifSubscription;

        [ObservableProperty] private ObservableCollection<TaskModel> recentTasks = new();
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private int totalTasks = 0;
        [ObservableProperty] private int pendingTasks = 0;
        [ObservableProperty] private int ongoingTasks = 0;
        [ObservableProperty] private int completedTasks = 0;
        [ObservableProperty] private int unreadNotifCount = 0;

        // Tasks created within the current calendar week - what the "Weekly
        // Progress" hero card actually measures, so the fraction it shows is
        // real instead of a raw task count silently clamped to a full bar.
        [ObservableProperty] private int weeklyTotal = 0;
        [ObservableProperty] private int weeklyCompleted = 0;
        [ObservableProperty] private double weeklyProgress = 0;

        public string AdminName => Preferences.Get("username", "Admin");

        public AdminDashboardViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;
                await _firebase.CheckAndSendDeadlineRemindersAsync();
                var tasks = await _firebase.GetAllTasksAsync();
                TotalTasks = tasks.Count;
                PendingTasks = tasks.Count(t => t.Status == "To Do");
                OngoingTasks = tasks.Count(t => t.Status == "Ongoing");
                CompletedTasks = tasks.Count(t => t.Status == "Done");
                RecentTasks = new ObservableCollection<TaskModel>(
                    tasks.OrderByDescending(t => t.CreatedAt).Take(5).ToList());

                var startOfWeek = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
                var weekTasks = tasks.Where(t =>
                    DateTime.TryParse(t.CreatedAt, out var created) && created.Date >= startOfWeek).ToList();
                WeeklyTotal = weekTasks.Count;
                WeeklyCompleted = weekTasks.Count(t => t.Status == "Done");
                WeeklyProgress = WeeklyTotal > 0 ? (double)WeeklyCompleted / WeeklyTotal : 0;

                await RefreshUnreadCountAsync();
            }
            catch { }
            finally { IsLoading = false; }
        }

        // See CoordinatorDashboardViewModel.StartListening for why this exists -
        // same live-badge mechanism, mirrored for the admin side.
        public void StartListening()
        {
            _notifSubscription?.Dispose();
            var userId = Preferences.Get("userId", "");
            _notifSubscription = _firebase.ObserveNotifications(userId)
                .Subscribe(_ => MainThread.BeginInvokeOnMainThread(async () => await RefreshUnreadCountAsync()));
        }

        public void StopListening()
        {
            _notifSubscription?.Dispose();
            _notifSubscription = null;
        }

        private async Task RefreshUnreadCountAsync()
        {
            var userId = Preferences.Get("userId", "");
            var list = await _firebase.GetNotificationsAsync(userId);
            UnreadNotifCount = list.Count(n => !n.IsRead);
        }

        // IsVisible can't bind directly to an int - this keeps in step with
        // UnreadNotifCount automatically via the CommunityToolkit source generator.
        partial void OnUnreadNotifCountChanged(int value) => OnPropertyChanged(nameof(HasUnreadNotifs));
        public bool HasUnreadNotifs => UnreadNotifCount > 0;

        [RelayCommand]
        public async Task GoToCreateTaskAsync() =>
            await Shell.Current.GoToAsync("CreateTaskPage");

        [RelayCommand]
        public async Task GoToAllTasksAsync() =>
            await Shell.Current.GoToAsync("AllTasksPage");

        // Tapping a To Do / Ongoing / Done stat tile jumps into All Tasks
        // pre-filtered to that status, instead of the numbers being read-only.
        [RelayCommand]
        public async Task GoToFilteredTasksAsync(string status) =>
            await Shell.Current.GoToAsync($"AllTasksPage?initialFilter={status}");

        [RelayCommand]
        public async Task GoToManageUsersAsync() =>
            await Shell.Current.GoToAsync("ManageUsersPage");

        [RelayCommand]
        public async Task GoToManageBranchesAsync() =>
            await Shell.Current.GoToAsync("ManageBranchesPage");

        [RelayCommand]
        public async Task GoToReportsAsync() =>
            await Shell.Current.GoToAsync("ReportsPage");

        [RelayCommand]
        public async Task GoToRankingsAsync() =>
            await Shell.Current.GoToAsync("RankingsPage");

        [RelayCommand]
        public async Task GoToCalendarAsync() =>
            await Shell.Current.GoToAsync("CalendarPage");

        [RelayCommand]
        public async Task GoToNotificationsAsync() =>
            await Shell.Current.GoToAsync("AdminNotificationsPage");

        [RelayCommand]
        public async Task GoToFeedbackInboxAsync() =>
            await Shell.Current.GoToAsync("FeedbackInboxPage");

        [RelayCommand]
        public async Task GoToPerformanceEvalAsync() =>
            await Shell.Current.GoToAsync("PerformanceEvalPage");

        [RelayCommand]
        public async Task GoToVoiceCallAsync() =>
            await Shell.Current.GoToAsync("VoiceCallPage");

        [RelayCommand]
        public async Task GoToManageAccountAsync() =>
            await Shell.Current.GoToAsync("ManageAccountPage");

        [RelayCommand]
        public async Task LogoutAsync()
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Logout", "Are you sure?", "Yes", "No");
            if (confirm)
            {
                StopListening();
                Preferences.Clear();
                await Shell.Current.GoToAsync("//LoginPage");
            }
        }
    }
}
