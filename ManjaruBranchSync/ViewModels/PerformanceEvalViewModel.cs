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
    public class EvalItem
    {
        public string BranchId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public double Rate { get; set; }
        public string RateText => $"{Rate:0}%";
        public string Label => Rate >= 90 ? "Top" : Rate >= 70 ? "Good" : Rate >= 50 ? "Fair" : "Low";

        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OngoingTasks { get; set; }
        public int PendingTasks { get; set; }

        // Average number of days between a task being created and marked Done -
        // shows how fast a branch actually turns work around, not just whether
        // it finishes it.
        public double AvgDurationDays { get; set; }
        public string DurationText => AvgDurationDays > 0
            ? $"{AvgDurationDays:0.#} days avg."
            : "No completed tasks yet";

        // Most recent manual evaluation, if the admin has left one.
        public string? LastRatingStars { get; set; }
        public string? LastRemarks { get; set; }
        public string? LastEvaluatedAt { get; set; }
        public bool HasEvaluation => !string.IsNullOrEmpty(LastEvaluatedAt);
    }

    public partial class PerformanceEvalViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private ObservableCollection<EvalItem> evalItems = new();
        [ObservableProperty] private bool isLoading = false;

        public PerformanceEvalViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadEvalAsync()
        {
            try
            {
                IsLoading = true;
                var tasks = await _firebase.GetAllTasksAsync();
                var branches = await _firebase.GetAllBranchesAsync();

                var items = new List<EvalItem>();
                foreach (var b in branches)
                {
                    var bt = tasks.Where(t => t.BranchId == b.BranchId).ToList();
                    int total = bt.Count;
                    var completedTasks = bt.Where(t => t.Status == "Done").ToList();
                    int completed = completedTasks.Count;

                    var durations = new List<double>();
                    foreach (var t in completedTasks)
                    {
                        if (DateTime.TryParse(t.CreatedAt, out var created) &&
                            DateTime.TryParse(t.CompletedAt, out var done))
                        {
                            durations.Add((done - created).TotalDays);
                        }
                    }

                    var pastEvals = await _firebase.GetEvaluationsByBranchAsync(b.BranchId);
                    var latest = pastEvals.FirstOrDefault();

                    items.Add(new EvalItem
                    {
                        BranchId = b.BranchId,
                        BranchName = b.BranchName,
                        Rate = total > 0 ? (completed * 100.0 / total) : 0,
                        TotalTasks = total,
                        CompletedTasks = completed,
                        OngoingTasks = bt.Count(t => t.Status == "Ongoing"),
                        PendingTasks = bt.Count(t => t.Status == "To Do"),
                        AvgDurationDays = durations.Count > 0 ? durations.Average() : 0,
                        LastRatingStars = latest != null ? new string('*', latest.Rating) : null,
                        LastRemarks = latest?.Remarks,
                        LastEvaluatedAt = latest?.CreatedAt
                    });
                }

                EvalItems = new ObservableCollection<EvalItem>(items.OrderByDescending(e => e.Rate));
            }
            catch { }
            finally { IsLoading = false; }
        }

        // Lets the admin actually record a judgment call on a branch - a star
        // rating plus a short remark - instead of the page only ever showing
        // auto-computed completion stats.
        [RelayCommand]
        public async Task EvaluateBranchAsync(EvalItem item)
        {
            if (item == null) return;

            string ratingText = await Shell.Current.DisplayPromptAsync(
                $"Evaluate {item.BranchName}",
                "Rating from 1 (poor) to 5 (excellent):",
                accept: "Next", cancel: "Cancel",
                initialValue: "5",
                keyboard: Keyboard.Numeric);
            if (string.IsNullOrWhiteSpace(ratingText)) return;

            if (!int.TryParse(ratingText, out int rating) || rating < 1 || rating > 5)
            {
                await Shell.Current.DisplayAlert("Invalid rating", "Enter a whole number from 1 to 5.", "OK");
                return;
            }

            string remarks = await Shell.Current.DisplayPromptAsync(
                $"Evaluate {item.BranchName}",
                "Remarks (optional):",
                accept: "Submit", cancel: "Skip") ?? "";

            var eval = new EvaluationModel
            {
                BranchId = item.BranchId,
                BranchName = item.BranchName,
                Rating = rating,
                Remarks = remarks,
                EvaluatedBy = Preferences.Get("username", "Admin")
            };

            bool saved = await _firebase.SubmitEvaluationAsync(eval);
            if (!saved)
            {
                await Shell.Current.DisplayAlert("Couldn't save", "Check your internet connection and try again.", "OK");
                return;
            }

            await Shell.Current.DisplayAlert("Saved", $"Evaluation recorded for {item.BranchName}.", "OK");
            await LoadEvalAsync();
        }
    }
}
