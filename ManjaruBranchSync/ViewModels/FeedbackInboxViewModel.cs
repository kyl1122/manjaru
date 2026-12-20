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
    public partial class FeedbackInboxViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private ObservableCollection<FeedbackModel> feedbacks = new();
        [ObservableProperty] private bool isLoading = false;

        public FeedbackInboxViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadFeedbackAsync()
        {
            IsLoading = true;
            string myUserId = Preferences.Get("userId", "");
            var list = await _firebase.GetAllFeedbackAsync();
            // Only feedback actually addressed to this user - previously this
            // showed every piece of feedback in the whole system to whoever
            // opened this page, regardless of who it was actually meant for.
            Feedbacks = new ObservableCollection<FeedbackModel>(
                list.Where(f => f.ToUserId == myUserId));
            IsLoading = false;
        }

        // Tapping a feedback card prompts the admin for a reply and saves it.
        // Previously this list was entirely read-only - nothing was clickable.
        [RelayCommand]
        public async Task ReplyAsync(FeedbackModel feedback)
        {
            if (feedback == null) return;

            string title = feedback.IsReplied ? "Edit Reply" : "Reply";
            string replyText = await Shell.Current.DisplayPromptAsync(
                title,
                $"Replying to {feedback.FromUsername} about \"{feedback.TaskTitle}\":",
                initialValue: feedback.Reply,
                maxLength: 500,
                accept: "Send",
                cancel: "Cancel");

            if (string.IsNullOrWhiteSpace(replyText)) return;

            bool sent = await _firebase.ReplyToFeedbackAsync(feedback.FeedbackId, replyText);
            if (!sent)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't send reply",
                    "Check your internet connection and try again.",
                    "OK");
                return;
            }

            await LoadFeedbackAsync();
        }
    }
}
