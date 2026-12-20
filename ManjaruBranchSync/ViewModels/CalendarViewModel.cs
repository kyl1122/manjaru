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
    // One tappable cell in the month grid.
    public partial class CalendarDayCell : ObservableObject
    {
        public DateTime Date { get; set; }
        public bool InCurrentMonth { get; set; }
        public bool IsToday { get; set; }
        public int TaskCount { get; set; }
        public bool HasTasks => TaskCount > 0;
        [ObservableProperty] private bool isSelected;
        public string DayNumber => Date.Day.ToString();
    }

    // One row in the selected date's task list.
    public class TaskOnDate
    {
        public string TaskId { get; set; } = "";
        public string Title { get; set; } = "";
        public string BranchName { get; set; } = "";
        public string Status { get; set; } = "";
        public string AssignedToName { get; set; } = "";
    }

    public partial class CalendarViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private List<TaskModel> _tasks = new();

        [ObservableProperty] private ObservableCollection<CalendarDayCell> days = new();
        [ObservableProperty] private DateTime currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        [ObservableProperty] private string monthLabel = "";
        [ObservableProperty] private string selectedDateLabel = "Tap a date to see what's due";
        [ObservableProperty] private ObservableCollection<TaskOnDate> selectedDateTasks = new();
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private bool hasSelection = false;
        [ObservableProperty] private bool selectedDateIsEmpty = false;

        // Admin sees every branch's deadlines; a coordinator only sees their own
        // branch's - same scoping rule the dashboards already use elsewhere.
        public bool IsAdmin => Preferences.Get("userRole", "") == "Admin";

        public CalendarViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            IsLoading = true;
            _tasks = IsAdmin
                ? await _firebase.GetAllTasksAsync()
                : await _firebase.GetTasksByBranchAsync(Preferences.Get("branchId", ""));
            BuildMonth();
            IsLoading = false;
        }

        private void BuildMonth()
        {
            MonthLabel = CurrentMonth.ToString("MMMM yyyy");
            var firstOfMonth = CurrentMonth;
            int startOffset = (int)firstOfMonth.DayOfWeek; // Sunday = 0, matches the rest of the app
            var gridStart = firstOfMonth.AddDays(-startOffset);

            var cells = new ObservableCollection<CalendarDayCell>();
            for (int i = 0; i < 42; i++) // always 6 full weeks, so the grid height never jumps between months
            {
                var date = gridStart.AddDays(i);
                int count = _tasks.Count(t => DateTime.TryParse(t.Deadline, out var d) && d.Date == date.Date);
                cells.Add(new CalendarDayCell
                {
                    Date = date,
                    InCurrentMonth = date.Month == firstOfMonth.Month,
                    IsToday = date.Date == DateTime.Today,
                    TaskCount = count
                });
            }
            Days = cells;
            HasSelection = false;
            SelectedDateTasks = new ObservableCollection<TaskOnDate>();
        }

        [RelayCommand]
        public void PreviousMonth()
        {
            CurrentMonth = CurrentMonth.AddMonths(-1);
            BuildMonth();
        }

        [RelayCommand]
        public void NextMonth()
        {
            CurrentMonth = CurrentMonth.AddMonths(1);
            BuildMonth();
        }

        [RelayCommand]
        public void JumpToToday()
        {
            CurrentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            BuildMonth();
            var todayCell = Days.FirstOrDefault(d => d.IsToday);
            if (todayCell != null) SelectDay(todayCell);
        }

        [RelayCommand]
        public void SelectDay(CalendarDayCell cell)
        {
            if (cell == null) return;

            foreach (var d in Days) d.IsSelected = false;
            cell.IsSelected = true;

            HasSelection = true;
            SelectedDateLabel = cell.Date.ToString("MMMM d, yyyy");

            var tasksThatDay = _tasks
                .Where(t => DateTime.TryParse(t.Deadline, out var d) && d.Date == cell.Date.Date)
                .Select(t => new TaskOnDate
                {
                    TaskId = t.TaskId,
                    Title = t.Title,
                    BranchName = t.BranchName,
                    Status = t.Status,
                    AssignedToName = t.AssignedToName
                })
                .ToList();

            SelectedDateTasks = new ObservableCollection<TaskOnDate>(tasksThatDay);
            SelectedDateIsEmpty = tasksThatDay.Count == 0;
        }

        [RelayCommand]
        public async Task GoToTaskDetailAsync(TaskOnDate task)
        {
            if (task == null) return;
            string route = IsAdmin ? "TaskDetailAdminPage" : "TaskDetailCoordinatorPage";
            await Shell.Current.GoToAsync($"{route}?taskId={task.TaskId}");
        }
    }
}
