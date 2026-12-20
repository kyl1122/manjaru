using System;
using System.Collections.Generic;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Services;
using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace ManjaruBranchSync.ViewModels
{
    public class RecentTaskLine
    {
        public string Title { get; set; } = "";
        public string Status { get; set; } = "";
        public string Deadline { get; set; } = "";
    }

    // One bar in the completion trend - BarHeight is a precomputed pixel value
    // (not a 0-1 ratio) so the XAML can bind straight to it, no converter needed.
    public class MonthlyTrendPoint
    {
        public string MonthLabel { get; set; } = "";
        public int Count { get; set; }
        public double BarHeight { get; set; } = 4;
    }

    // Expanded from a bare Total/Completed/Pending/Ongoing count per branch -
    // now includes who runs the branch, how fast it turns work around, how
    // much is overdue, and a short trail of its most recent tasks.
    public class BranchReport
    {
        public string BranchName { get; set; } = "";
        public string CoordinatorName { get; set; } = "No coordinator assigned";
        public int Total { get; set; }
        public int Completed { get; set; }
        public int Pending { get; set; }
        public int Ongoing { get; set; }
        public int Overdue { get; set; }
        public double CompletionRate { get; set; }
        public string CompletionRateText => $"{CompletionRate:0}%";

        public double AvgDurationDays { get; set; }
        public string DurationText => AvgDurationDays > 0
            ? $"{AvgDurationDays:0.#} days avg. turnaround"
            : "No completed tasks yet";

        public ObservableCollection<RecentTaskLine> RecentTasks { get; set; } = new();
    }

    public partial class ReportsViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty] private int totalTasks = 0;
        [ObservableProperty] private int completedTasks = 0;
        [ObservableProperty] private int pendingTasks = 0;
        [ObservableProperty] private int ongoingTasks = 0;
        [ObservableProperty] private int overdueTasks = 0;
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private ObservableCollection<BranchReport> branchReports = new();
        [ObservableProperty] private string generatedAt = "";
        [ObservableProperty] private ObservableCollection<MonthlyTrendPoint> completionTrend = new();

        // Coordinators and employees only ever see their own branch's numbers here -
        // Admin still sees the full cross-branch picture. Read the same Preferences
        // values LoginViewModel already stored, same pattern as everywhere else.
        public bool IsAdmin => Preferences.Get("userRole", "") == "Admin";
        public string ScopeLabel => IsAdmin ? "All branches" : Preferences.Get("branchName", "Your branch");

        public ReportsViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadReportsAsync()
        {
            try
            {
                IsLoading = true;
                var tasks = await _firebase.GetAllTasksAsync();
                var branches = await _firebase.GetAllBranchesAsync();
                var users = await _firebase.GetAllUsersAsync();

                // Non-admins are scoped to their own branch only - filter both the
                // task pool and the branch list down before any stat is computed,
                // so every number on this page (including the branch card below)
                // reflects just their branch, not the whole company.
                if (!IsAdmin)
                {
                    var myBranchId = Preferences.Get("branchId", "");
                    tasks = tasks.Where(t => t.BranchId == myBranchId).ToList();
                    branches = branches.Where(b => b.BranchId == myBranchId).ToList();
                }

                bool IsOverdue(Models.TaskModel t) =>
                    t.Status != "Done" &&
                    DateTime.TryParse(t.Deadline, out var d) &&
                    d.Date < DateTime.Today;

                TotalTasks = tasks.Count;
                CompletedTasks = tasks.Count(t => t.Status == "Done");
                PendingTasks = tasks.Count(t => t.Status == "To Do");
                OngoingTasks = tasks.Count(t => t.Status == "Ongoing");
                OverdueTasks = tasks.Count(IsOverdue);

                var reports = new List<BranchReport>();
                foreach (var b in branches)
                {
                    var branchTasks = tasks.Where(t => t.BranchId == b.BranchId).ToList();
                    int total = branchTasks.Count;
                    var completedTasksList = branchTasks.Where(t => t.Status == "Done").ToList();
                    int completed = completedTasksList.Count;

                    var durations = new List<double>();
                    foreach (var t in completedTasksList)
                    {
                        if (DateTime.TryParse(t.CreatedAt, out var created) &&
                            DateTime.TryParse(t.CompletedAt, out var done))
                            durations.Add((done - created).TotalDays);
                    }

                    var coordinator = users.FirstOrDefault(u =>
                        u.Role == "Coordinator" && u.IsActive && u.BranchId == b.BranchId);

                    var recent = branchTasks
                        .OrderByDescending(t => t.CreatedAt)
                        .Take(3)
                        .Select(t => new RecentTaskLine
                        {
                            Title = t.Title,
                            Status = t.Status,
                            Deadline = t.Deadline
                        });

                    reports.Add(new BranchReport
                    {
                        BranchName = b.BranchName,
                        CoordinatorName = coordinator?.Username ?? "No coordinator assigned",
                        Total = total,
                        Completed = completed,
                        Pending = branchTasks.Count(t => t.Status == "To Do"),
                        Ongoing = branchTasks.Count(t => t.Status == "Ongoing"),
                        Overdue = branchTasks.Count(IsOverdue),
                        CompletionRate = total > 0 ? (completed * 100.0 / total) : 0,
                        AvgDurationDays = durations.Count > 0 ? durations.Average() : 0,
                        RecentTasks = new ObservableCollection<RecentTaskLine>(recent)
                    });
                }

                BranchReports = new ObservableCollection<BranchReport>(
                    reports.OrderByDescending(r => r.Total));
                GeneratedAt = DateTime.Now.ToString("MMMM d, yyyy - h:mm tt");

                // Last 6 months' completed-task counts, using the real
                // CompletedAt stamp (falls back to CreatedAt for any
                // completed task from before that field was tracked).
                var trendPoints = new List<MonthlyTrendPoint>();
                var monthCounts = new List<int>();
                for (int i = 5; i >= 0; i--)
                {
                    var monthDate = DateTime.Today.AddMonths(-i);
                    int count = tasks.Count(t =>
                    {
                        if (t.Status != "Done") return false;
                        var stamp = string.IsNullOrWhiteSpace(t.CompletedAt) ? t.CreatedAt : t.CompletedAt;
                        return DateTime.TryParse(stamp, out var d)
                            && d.Year == monthDate.Year && d.Month == monthDate.Month;
                    });
                    monthCounts.Add(count);
                    trendPoints.Add(new MonthlyTrendPoint { MonthLabel = monthDate.ToString("MMM"), Count = count });
                }
                int maxMonthCount = Math.Max(1, monthCounts.Max());
                foreach (var p in trendPoints)
                    p.BarHeight = 4 + (p.Count / (double)maxMonthCount) * 76;
                CompletionTrend = new ObservableCollection<MonthlyTrendPoint>(trendPoints);
            }
            catch { }
            finally { IsLoading = false; }
        }

        // No PDF library is part of this project, and adding one is exactly
        // the kind of dependency that can silently fail to resolve without a
        // real build to catch it. Share.RequestAsync is already part of the
        // MAUI SDK, so this is guaranteed to be available - it opens the
        // device's native share sheet with a readable text summary, which
        // covers email/Drive/etc. just as well as a PDF attachment would.
        [RelayCommand]
        public async Task ExportReportAsync()
        {
            var sb = new StringBuilder();
            sb.AppendLine("BranchSync Performance Report");
            sb.AppendLine($"Scope: {ScopeLabel}");
            sb.AppendLine($"Generated: {GeneratedAt}");
            sb.AppendLine();
            sb.AppendLine($"Total Tasks: {TotalTasks}");
            sb.AppendLine($"Completed: {CompletedTasks} ({(TotalTasks > 0 ? CompletedTasks * 100.0 / TotalTasks : 0):0}%)");
            sb.AppendLine($"In Progress: {OngoingTasks}");
            sb.AppendLine($"Overdue: {OverdueTasks}");
            sb.AppendLine();
            sb.AppendLine("Completion trend (last 6 months):");
            foreach (var p in CompletionTrend)
                sb.AppendLine($"  {p.MonthLabel}: {p.Count} completed");
            sb.AppendLine();
            sb.AppendLine("Branch performance:");
            foreach (var b in BranchReports)
                sb.AppendLine($"  {b.BranchName}: {b.CompletionRateText} complete ({b.Completed}/{b.Total} tasks) - coordinator: {b.CoordinatorName}");

            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Title = "BranchSync Performance Report",
                Text = sb.ToString()
            });
        }
    }
}
