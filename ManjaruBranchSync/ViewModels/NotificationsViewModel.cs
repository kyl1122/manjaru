using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using System.Collections.ObjectModel;

namespace ManjaruBranchSync.ViewModels
{
    public partial class NotificationsViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private IDisposable? _subscription;

        [ObservableProperty] private ObservableCollection<NotificationModel> notifications = new();
        [ObservableProperty] private bool isLoading = false;

        public NotificationsViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadNotificationsAsync()
        {
            IsLoading = true;
            var userId = Preferences.Get("userId", "");
            var list = await _firebase.GetNotificationsAsync(userId);

            Notifications = new ObservableCollection<NotificationModel>(
                list.OrderByDescending(n => n.CreatedAt));

            IsLoading = false;
        }

        // Keeps the list live while this page is open - a notification created
        // on another device (or from another screen in this same app) appears
        // here immediately, instead of only on the next manual refresh. Call
        // StopListening() from the page's OnDisappearing to close the connection.
        public void StartListening()
        {
            _subscription?.Dispose();
            var userId = Preferences.Get("userId", "");
            _subscription = _firebase.ObserveNotifications(userId)
                .Subscribe(_ => MainThread.BeginInvokeOnMainThread(async () => await LoadNotificationsAsync()));
        }

        public void StopListening()
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        [RelayCommand]
        public async Task MarkReadAsync(NotificationModel notif)
        {
            await _firebase.MarkNotificationReadAsync(notif.NotifId);

            // A Call-type notification's whole point is getting you into the
            // call quickly - tapping it both clears the unread state and
            // takes you straight to that branch's Voice Call screen, reusing
            // the same PreselectBranchId navigation already built for the
            // "Call This Branch" shortcut elsewhere in the app.
            if (notif.NotifType == "Call" && !string.IsNullOrWhiteSpace(notif.LinkedBranchId))
            {
                await Shell.Current.GoToAsync($"VoiceCallPage?branchId={notif.LinkedBranchId}");
                return;
            }

            await LoadNotificationsAsync();
        }
    }
}