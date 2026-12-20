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
    // One tappable day in the calendar strip.
    public partial class DayItem : ObservableObject
    {
        public DateTime Date { get; set; }
        public string DayNumber => Date.Day.ToString();
        public string DayName => Date.ToString("ddd").ToUpper();
        [ObservableProperty] private bool isSelected;
    }

    [QueryProperty(nameof(InitialFilter), "initialFilter")]
    [QueryProperty(nameof(FilterBranchId), "filterBranchId")]
    [QueryProperty(nameof(FilterBranchName), "filterBranchName")]
    [QueryProperty(nameof(FilterUserId), "filterUserId")]
    [QueryProperty(nameof(FilterUserName), "filterUserName")]

    public partial class AllTasksViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;
        private List<TaskModel> _allTasks = new();

        [ObservableProperty] private ObservableCollection<TaskModel> tasks = new();
        [ObservableProperty] private bool isLoading = false;
        [ObservableProperty] private string searchText = "";
        [ObservableProperty] private string selectedFilter = "All";
        [ObservableProperty] private bool isEmpty = false;
        [ObservableProperty] private string initialFilter = "";

        [ObservableProperty] private string filterBranchId = "";
        [ObservableProperty] private string filterBranchName = "";
        [ObservableProperty] private string filterUserId = "";
        [ObservableProperty] private string filterUserName = "";

        public bool IsScoped => !string.IsNullOrWhiteSpace(FilterBranchId) || !string.IsNullOrWhiteSpace(FilterUserId);
        public string PageTitle =>
            !string.IsNullOrWhiteSpace(FilterBranchName) ? $"{FilterBranchName} Tasks" :
            !string.IsNullOrWhiteSpace(FilterUserName) ? $"{FilterUserName}'s Tasks" :
            "Tasks";

        [ObservableProperty] private ObservableCollection<DayItem> weekDates = new();
        [ObservableProperty] private DateTime? selectedDate = null;
        [ObservableProperty] private string selectedDateLabel = "All Dates";

        public AllTasksViewModel(FirebaseService firebase)
        {
            _firebase = firebase;
            BuildWeekStrip();
        }

        private void BuildWeekStrip()
        {
            var today = DateTime.Today;
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            var days = new ObservableCollection<DayItem>();
            for (int i = 0; i < 7; i++)
            {
                var date = startOfWeek.AddDays(i);
                days.Add(new DayItem { Date = date, IsSelected = false });
            }
            WeekDates = days;
        }

        [RelayCommand]
        public async Task LoadTasksAsync()
        {
            IsLoading = true;
            if (!string.IsNullOrWhiteSpace(InitialFilter))
            {
                SelectedFilter = InitialFilter;
                foreach (var d in WeekDates) d.IsSelected = false;
                SelectedDate = null;
                SelectedDateLabel = "All Dates";
            }
            _allTasks = await _firebase.GetAllTasksAsync();
            ApplyFilter();
            IsLoading = false;
        }

        [RelayCommand]
        public void FilterTasks(string filter)
        {
            SelectedFilter = filter;
            ApplyFilter();
        }

        [RelayCommand]
        public void SelectDate(DayItem day)
        {
            bool wasSelected = day.IsSelected;
            foreach (var d in WeekDates) d.IsSelected = false;
            if (wasSelected)
            {
                SelectedDate = null;
                SelectedDateLabel = "All Dates";
            }
            else
            {
                day.IsSelected = true;
                SelectedDate = day.Date;
                SelectedDateLabel = day.Date.ToString("MMMM d");
            }
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var filtered = _allTasks.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(FilterBranchId))
                filtered = filtered.Where(t => t.BranchId == FilterBranchId);

            if (!string.IsNullOrWhiteSpace(FilterUserId))
                filtered = filtered.Where(t => t.AssignedTo == FilterUserId);

            if (SelectedFilter != "All")
                filtered = filtered.Where(t => t.Status == SelectedFilter);

            if (SelectedDate.HasValue)
                filtered = filtered.Where(t =>
                    DateTime.TryParse(t.Deadline, out var d) &&
                    d.Date == SelectedDate.Value.Date);

            if (!string.IsNullOrWhiteSpace(SearchText))
                filtered = filtered.Where(t =>
                    t.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            var result = filtered.ToList();
            Tasks = new ObservableCollection<TaskModel>(result);
            IsEmpty = result.Count == 0;
        }

        [RelayCommand]
        public async Task GoToTaskDetailAsync(TaskModel task) =>
            await Shell.Current.GoToAsync($"TaskDetailAdminPage?taskId={task.TaskId}");

        [RelayCommand]
        public async Task GoToCreateTaskAsync() =>
            await Shell.Current.GoToAsync("CreateTaskPage");

        [RelayCommand]
        public async Task GoBackAsync() =>
            await Shell.Current.GoToAsync("..");
    }
}