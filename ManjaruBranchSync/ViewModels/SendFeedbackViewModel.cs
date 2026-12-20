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
    [QueryProperty(nameof(TaskId), "taskId")]
    [QueryProperty(nameof(TaskTitle), "taskTitle")]
    [QueryProperty(nameof(AssignedByUserId), "assignedByUserId")]
    public partial class SendFeedbackViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private string taskId = "";
        [ObservableProperty] private string taskTitle = "";
        [ObservableProperty] private string assignedByUserId = "";
        [ObservableProperty] private string message = "";
        [ObservableProperty] private string errorMessage = "";
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private ObservableCollection<FeedbackModel> previousFeedbacks = new();

        public string CurrentUserRole =>
            Preferences.Get("userRole", "");

        public bool IsCoordinator =>
            string.Equals(
                CurrentUserRole,
                "Coordinator",
                StringComparison.OrdinalIgnoreCase);

        public bool IsEmployee =>
            string.Equals(
                CurrentUserRole,
                "Employee",
                StringComparison.OrdinalIgnoreCase);

        public SendFeedbackViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadFeedbackAsync()
        {
            var list = await _firebase.GetFeedbackByTaskAsync(TaskId);

            PreviousFeedbacks =
                new ObservableCollection<FeedbackModel>(list);

            OnPropertyChanged(nameof(IsCoordinator));
            OnPropertyChanged(nameof(IsEmployee));
        }

        [RelayCommand]
        public async Task SendAsync()
        {
            if (string.IsNullOrWhiteSpace(Message))
            {
                ErrorMessage = "Please type a message.";
                return;
            }

            try
            {
                IsLoading = true;

                var feedback = new FeedbackModel
                {
                    FeedbackId = Guid.NewGuid().ToString(),
                    TaskId = TaskId,
                    TaskTitle = TaskTitle,
                    Message = Message,
                    FromUserId = Preferences.Get("userId", ""),
                    FromUsername = Preferences.Get("username", ""),
                    ToUserId = string.IsNullOrWhiteSpace(AssignedByUserId)
                        ? "admin"
                        : AssignedByUserId
                };

                bool sent =
                    await _firebase.SendFeedbackAsync(feedback);

                if (!sent)
                {
                    ErrorMessage =
                        "Couldn't send feedback. Check your internet connection and try again.";

                    return;
                }

                Message = "";
                ErrorMessage = "";

                if (IsEmployee)
                {
                    await Shell.Current.DisplayAlert(
                        "Sent",
                        "Feedback sent to Coordinator!",
                        "OK");
                }
                else
                {
                    await Shell.Current.DisplayAlert(
                        "Sent",
                        "Feedback sent to Admin!",
                        "OK");
                }

                await LoadFeedbackAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}