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
    public class CallLogDisplayItem
    {
        public string DisplayName { get; set; } = "Unknown";
        public string DisplayTime { get; set; } = "";
        public bool IsMissed { get; set; }
    }

    public partial class CallLogsViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private List<CallLogDisplayItem> _allLogs = new();
        private IDisposable? _liveSubscription;
        private List<UserModel> _cachedUsers = new();

        [ObservableProperty] private ObservableCollection<CallLogDisplayItem> logs = new();
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private string selectedTab = "All";

        public bool IsEmpty => !IsLoading && Logs.Count == 0;
        partial void OnLogsChanged(ObservableCollection<CallLogDisplayItem> value) => OnPropertyChanged(nameof(IsEmpty));
        partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(IsEmpty));

        public CallLogsViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            try
            {
                IsLoading = true;
                string myUserId = Preferences.Get("userId", "");

                var rawLogs = await _firebase.GetCallLogsAsync();
                _cachedUsers = await _firebase.GetAllUsersAsync();

                _allLogs = rawLogs
                    .Where(l => l.UserID == myUserId)
                    .Select(BuildDisplayItem)
                    .OrderByDescending(l => l.DisplayTime)
                    .ToList();

                ApplyFilter();

                _liveSubscription?.Dispose();
                _liveSubscription = _firebase.ObserveCallLogs(myUserId)
                    .Subscribe(_ => MainThread.BeginInvokeOnMainThread(async () => await RefreshQuietlyAsync()));
            }
            catch { }
            finally { IsLoading = false; }
        }

        private async Task RefreshQuietlyAsync()
        {
            try
            {
                string myUserId = Preferences.Get("userId", "");
                var rawLogs = await _firebase.GetCallLogsAsync();

                _allLogs = rawLogs
                    .Where(l => l.UserID == myUserId)
                    .Select(BuildDisplayItem)
                    .OrderByDescending(l => l.DisplayTime)
                    .ToList();

                ApplyFilter();
            }
            catch { }
        }

        private CallLogDisplayItem BuildDisplayItem(CallLogModel l)
        {
            var user = _cachedUsers.FirstOrDefault(u => u.UserId == l.UserID);
            bool missed = string.IsNullOrWhiteSpace(l.Duration) || l.Duration == "0";
            return new CallLogDisplayItem
            {
                DisplayName = user?.Username ?? "Unknown caller",
                DisplayTime = l.Time,
                IsMissed = missed
            };
        }

        [RelayCommand]
        public void SelectTab(string tab)
        {
            SelectedTab = tab;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var filtered = SelectedTab == "Missed"
                ? _allLogs.Where(l => l.IsMissed)
                : _allLogs;
            Logs = new ObservableCollection<CallLogDisplayItem>(filtered);
        }

        public void StopListening() => _liveSubscription?.Dispose();
    }
}
