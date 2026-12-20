using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace ManjaruBranchSync.ViewModels
{
    [QueryProperty(nameof(TaskId), "taskId")]
    public partial class TaskDetailCoordinatorViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty]
        private string taskId = "";

        [ObservableProperty]
        private TaskModel? task;

        [ObservableProperty]
        private bool isLoading = false;

        // EDIT TASK
        [ObservableProperty]
        private bool isEditing = false;

        [ObservableProperty]
        private string editTitle = "";

        [ObservableProperty]
        private string editDescription = "";

        [ObservableProperty]
        private string editPriority = "";

        [ObservableProperty]
        private DateTime editDeadline = DateTime.Today;

        [ObservableProperty]
        private TimeSpan editDeadlineTime = DateTime.Now.TimeOfDay;

        [ObservableProperty]
        private ObservableCollection<SelectableCoordinator> editAssignees = new();

        // EMPLOYEE FEEDBACK
        [ObservableProperty]
        private ObservableCollection<FeedbackModel> employeeFeedbacks = new();


        // ============================================================
        // USER ROLE
        // ============================================================

        public string CurrentUserRole =>
            Preferences.Get("userRole", "");

        public bool IsEmployee =>
            string.Equals(
                CurrentUserRole,
                "Employee",
                StringComparison.OrdinalIgnoreCase);

        public bool IsCoordinator =>
            string.Equals(
                CurrentUserRole,
                "Coordinator",
                StringComparison.OrdinalIgnoreCase);

        public bool ShowCoordinatorActions =>
            IsAssignedToMe &&
            IsCoordinator;

        public bool ShowEmployeeActions =>
            IsAssignedToMe &&
            IsEmployee;

        public bool ShowEmployeeFeedbacks =>
            IsCoordinator &&
            CanEditTask;


        // ============================================================
        // TASK ASSIGNED TO CURRENT USER
        // ============================================================

        public bool IsAssignedToMe
        {
            get
            {
                if (Task == null)
                    return false;

                var userId =
                    Preferences.Get("userId", "");

                return
                    Task.AssignedTo == userId &&
                    Task.CreatedBy != userId;
            }
        }


        // ============================================================
        // CAN EDIT TASK
        // ============================================================

        public bool CanEditTask
        {
            get
            {
                if (Task == null)
                    return false;

                // Employees must never be able to edit tasks.
                if (!IsCoordinator)
                    return false;

                var currentUserId =
                    Preferences.Get("userId", "");

                var currentBranchId =
                    Preferences.Get("branchId", "");

                return
                    Task.CreatedBy == currentUserId &&
                    Task.BranchId == currentBranchId;
            }
        }


        // ============================================================
        // CONSTRUCTOR
        // ============================================================

        public TaskDetailCoordinatorViewModel(
            FirebaseService firebase)
        {
            _firebase = firebase;
        }


        // ============================================================
        // LOAD DATA
        // ============================================================

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;

                var tasks =
                    await _firebase.GetAllTasksAsync();

                Task =
                    tasks.FirstOrDefault(
                        t => t.TaskId == TaskId);

                if (Task == null)
                    return;

                OnPropertyChanged(
                    nameof(IsAssignedToMe));

                OnPropertyChanged(
                    nameof(CanEditTask));

                OnPropertyChanged(
                    nameof(IsEmployee));

                OnPropertyChanged(
                    nameof(IsCoordinator));

                OnPropertyChanged(
                    nameof(ShowCoordinatorActions));

                OnPropertyChanged(
                    nameof(ShowEmployeeActions));

                OnPropertyChanged(
                    nameof(ShowEmployeeFeedbacks));

                // Load employees from the same branch.
                if (CanEditTask)
                {
                    var users =
                        await _firebase.GetAllUsersAsync();

                    EditAssignees =
                        new ObservableCollection<SelectableCoordinator>(
                            users
                                .Where(u =>
                                    u.Role == "Employee" &&
                                    u.IsActive &&
                                    u.BranchId == Task.BranchId)
                                .OrderBy(u =>
                                    u.Username)
                                .Select(u =>
                                    new SelectableCoordinator(u)));
                }

                // Load feedback sent by the employee
                // to the Coordinator who created the task.
                if (ShowEmployeeFeedbacks)
                {
                    var feedbackList =
                        await _firebase.GetFeedbackByTaskAsync(TaskId);

                    var currentUserId =
                        Preferences.Get("userId", "");

                    EmployeeFeedbacks =
                        new ObservableCollection<FeedbackModel>(
                            feedbackList.Where(f =>
                                f.ToUserId == currentUserId));
                }
                else
                {
                    EmployeeFeedbacks =
                        new ObservableCollection<FeedbackModel>();
                }
            }
            finally
            {
                IsLoading = false;
            }
        }


        // ============================================================
        // UPDATE STATUS
        // ============================================================

        [RelayCommand]
        public async Task UpdateStatusAsync(
            string status)
        {
            if (Task == null)
                return;

            // Only the person assigned to the task
            // can update the status.
            if (!IsAssignedToMe)
                return;

            var previousStatus =
                Task.Status;

            var previousCompletedAt =
                Task.CompletedAt;

            Task.Status =
                status;

            if (status == "Done")
            {
                Task.CompletedAt =
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss");
            }

            bool saved =
                await _firebase.UpdateTaskAsync(
                    Task);

            if (!saved)
            {
                Task.Status =
                    previousStatus;

                Task.CompletedAt =
                    previousCompletedAt;

                await Shell.Current.DisplayAlert(
                    "Couldn't update",
                    "Check your internet connection and try again.",
                    "OK");

                return;
            }

            var allUsers =
                await _firebase.GetAllUsersAsync();

            var admins =
                allUsers.Where(
                    u =>
                        u.Role == "Admin" &&
                        u.IsActive);

            foreach (var admin in admins)
            {
                await _firebase.CreateNotificationAsync(
                    new NotificationModel
                    {
                        NotifId =
                            Guid.NewGuid().ToString(),

                        Title =
                            "Task Updated",

                        Message =
                            $"\"{Task.Title}\" was set to {status}.",

                        UserId =
                            admin.UserId,

                        IsRead =
                            false
                    });
            }

            // If this task was created by a Coordinator,
            // notify that Coordinator too.
            var creator =
                allUsers.FirstOrDefault(
                    u =>
                        u.UserId == Task.CreatedBy &&
                        u.Role == "Coordinator" &&
                        u.IsActive);

            if (creator != null &&
                creator.UserId !=
                Preferences.Get("userId", ""))
            {
                await _firebase.CreateNotificationAsync(
                    new NotificationModel
                    {
                        NotifId =
                            Guid.NewGuid().ToString(),

                        Title =
                            "Task Updated",

                        Message =
                            $"\"{Task.Title}\" was set to {status}.",

                        UserId =
                            creator.UserId,

                        IsRead =
                            false
                    });
            }

            await Shell.Current.DisplayAlert(
                "Updated",
                $"Status set to {status}",
                "OK");

            await LoadDataAsync();
        }


        // ============================================================
        // EDIT PRIORITY
        // ============================================================

        [RelayCommand]
        public void SelectEditPriority(
            string priority)
        {
            EditPriority =
                priority;
        }


        // ============================================================
        // EDIT ASSIGNEES
        // ============================================================

        [RelayCommand]
        public void ToggleEditAssignee(
            SelectableCoordinator item)
        {
            if (item != null)
            {
                item.IsChecked =
                    !item.IsChecked;
            }
        }


        [RelayCommand]
        public void SelectAllEditAssignees()
        {
            bool allAlreadyChecked =
                EditAssignees.Count > 0 &&
                EditAssignees.All(
                    c => c.IsChecked);

            foreach (var employee in EditAssignees)
            {
                employee.IsChecked =
                    !allAlreadyChecked;
            }
        }


        // ============================================================
        // OPEN / CLOSE EDIT
        // ============================================================

        [RelayCommand]
        public void ToggleEdit()
        {
            if (!CanEditTask ||
                Task == null)
            {
                return;
            }

            if (!IsEditing)
            {
                EditTitle =
                    Task.Title ?? "";

                EditDescription =
                    Task.Description ?? "";

                EditPriority =
                    Task.Priority ?? "";

                // Select the employee currently assigned.
                foreach (var employee in EditAssignees)
                {
                    employee.IsChecked =
                        employee.Coordinator.UserId ==
                        Task.AssignedTo;
                }

                if (DateTime.TryParse(
                    Task.Deadline,
                    out DateTime deadline))
                {
                    EditDeadline =
                        deadline.Date;

                    EditDeadlineTime =
                        deadline.TimeOfDay;
                }
                else
                {
                    EditDeadline =
                        DateTime.Today;

                    EditDeadlineTime =
                        DateTime.Now.TimeOfDay;
                }

                IsEditing =
                    true;
            }
            else
            {
                IsEditing =
                    false;
            }
        }


        // ============================================================
        // SAVE EDITED TASK
        // ============================================================

        [RelayCommand]
        public async Task SaveChangesAsync()
        {
            if (!CanEditTask ||
                Task == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(
                EditTitle))
            {
                await Shell.Current.DisplayAlert(
                    "Required",
                    "Task title is required.",
                    "OK");

                return;
            }

            if (string.IsNullOrWhiteSpace(
                EditPriority))
            {
                await Shell.Current.DisplayAlert(
                    "Required",
                    "Please select a priority.",
                    "OK");

                return;
            }

            var selectedEmployees =
                EditAssignees
                    .Where(c =>
                        c.IsChecked)
                    .ToList();

            if (selectedEmployees.Count == 0)
            {
                await Shell.Current.DisplayAlert(
                    "Required",
                    "Check at least one employee.",
                    "OK");

                return;
            }

            try
            {
                IsLoading =
                    true;

                DateTime completeDeadline =
                    EditDeadline.Date.Add(
                        EditDeadlineTime);

                var employee =
                    selectedEmployees[0].Coordinator;

                Task.Title =
                    EditTitle.Trim();

                Task.Description =
                    EditDescription?.Trim() ?? "";

                Task.Priority =
                    EditPriority;

                Task.Deadline =
                    completeDeadline.ToString(
                        "yyyy-MM-dd hh:mm tt");

                Task.AssignedTo =
                    employee.UserId;

                Task.AssignedToName =
                    employee.Username;

                Task.BranchId =
                    employee.BranchId;

                Task.BranchName =
                    employee.BranchName;

                bool saved =
                    await _firebase.UpdateTaskAsync(
                        Task);

                if (!saved)
                {
                    await Shell.Current.DisplayAlert(
                        "Couldn't save",
                        "Check your internet connection and try again.",
                        "OK");

                    return;
                }

                await _firebase.CreateNotificationAsync(
                    new NotificationModel
                    {
                        NotifId =
                            Guid.NewGuid().ToString(),

                        Title =
                            "Task Updated",

                        Message =
                            $"The task \"{Task.Title}\" was updated.",

                        UserId =
                            employee.UserId,

                        IsRead =
                            false
                    });

                IsEditing =
                    false;

                await Shell.Current.DisplayAlert(
                    "Updated",
                    "Task updated successfully.",
                    "OK");

                await LoadDataAsync();
            }
            finally
            {
                IsLoading =
                    false;
            }
        }


        // ============================================================
        // SEND FEEDBACK
        // ============================================================

        [RelayCommand]
        public async Task GoToSendFeedbackAsync() =>
            await Shell.Current.GoToAsync(
                $"SendFeedbackPage?taskId={TaskId}&taskTitle={Task?.Title}&assignedByUserId={Task?.CreatedBy}");


        // ============================================================
        // VOICE CALL
        // ============================================================

        [RelayCommand]
        public async Task GoToVoiceCallAsync() =>
            await Shell.Current.GoToAsync(
                "VoiceCallPage");
    }
}