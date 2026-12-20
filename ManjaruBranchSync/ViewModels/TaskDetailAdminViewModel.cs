using Android.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ManjaruBranchSync.ViewModels
{
    [QueryProperty(nameof(TaskId), "taskId")]
    public partial class TaskDetailAdminViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        [ObservableProperty]
        private string taskId = "";

        [ObservableProperty]
        private TaskModel? task;

        [ObservableProperty]
        private ObservableCollection<FeedbackModel> feedbacks = new();

        [ObservableProperty]
        private bool isLoading = false;


        // ============================================================
        // MULTI-BRANCH TASKS
        // ============================================================

        [ObservableProperty]
        private ObservableCollection<TaskModel> siblingTasks = new();

        public bool HasMultipleBranches =>
            SiblingTasks.Count > 1;

        partial void OnSiblingTasksChanged(
            ObservableCollection<TaskModel> value)
        {
            OnPropertyChanged(nameof(HasMultipleBranches));
        }


        // ============================================================
        // SELECTED BRANCH
        // ============================================================

        [ObservableProperty]
        private TaskModel? selectedSibling;

        partial void OnSelectedSiblingChanged(
            TaskModel? value)
        {
            OnPropertyChanged(nameof(HasSelectedSibling));
        }

        public bool HasSelectedSibling =>
            SelectedSibling != null;


        [ObservableProperty]
        private ObservableCollection<FeedbackModel> siblingFeedbacks = new();


        // ============================================================
        // EDIT POPUP
        // ============================================================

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
        private ObservableCollection<SelectableCoordinator> editCoordinators = new();


        // ============================================================
        // CONSTRUCTOR
        // ============================================================

        public TaskDetailAdminViewModel(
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

                SelectedSibling = null;

                var tasks =
                    await _firebase.GetAllTasksAsync();

                Task =
                    tasks.FirstOrDefault(
                        t => t.TaskId == TaskId);

                if (Task != null)
                {
                    var fb =
                        await _firebase
                            .GetFeedbackByTaskAsync(
                                TaskId);

                    Feedbacks =
                        new ObservableCollection<FeedbackModel>(
                            fb);


                    // Load sibling tasks if this task belongs
                    // to a multi-branch batch.
                    SiblingTasks =
                        !string.IsNullOrWhiteSpace(
                            Task.BatchId)
                            ? new ObservableCollection<TaskModel>(
                                tasks
                                    .Where(t =>
                                        t.BatchId ==
                                        Task.BatchId)
                                    .OrderBy(t =>
                                        t.BranchName))
                            : new ObservableCollection<TaskModel>();
                }

                var users =
                    await _firebase.GetAllUsersAsync();

                EditCoordinators =
                    new ObservableCollection<SelectableCoordinator>(
                        users
                            .Where(u =>
                                u.Role == "Coordinator" &&
                                u.IsActive)
                            .OrderBy(u =>
                                u.BranchName)
                            .Select(u =>
                                new SelectableCoordinator(u)));
            }
            finally
            {
                IsLoading = false;
            }
        }


        // ============================================================
        // SELECT BRANCH
        // ============================================================

        [RelayCommand]
        public async Task SelectSiblingAsync(
            TaskModel sibling)
        {
            if (sibling == null)
                return;


            // Tap the selected branch again to return
            // to the branch list.
            if (SelectedSibling?.TaskId ==
                sibling.TaskId)
            {
                SelectedSibling = null;

                SiblingFeedbacks =
                    new ObservableCollection<FeedbackModel>();

                return;
            }


            SelectedSibling =
                sibling;


            var fb =
                await _firebase
                    .GetFeedbackByTaskAsync(
                        sibling.TaskId);


            SiblingFeedbacks =
                new ObservableCollection<FeedbackModel>(
                    fb);
        }


        // ============================================================
        // SELECT EDIT PRIORITY
        // ============================================================

        [RelayCommand]
        public void SelectEditPriority(
            string priority)
        {
            EditPriority = priority;
        }


        // ============================================================
        // TOGGLE EDIT COORDINATOR
        // ============================================================

        [RelayCommand]
        public void ToggleEditCoordinator(
            SelectableCoordinator item)
        {
            if (item != null)
                item.IsChecked = !item.IsChecked;
        }


        // ============================================================
        // SELECT ALL EDIT COORDINATORS
        // ============================================================

        [RelayCommand]
        public void SelectAllEditCoordinators()
        {
            bool allAlreadyChecked =
                EditCoordinators.Count > 0 &&
                EditCoordinators.All(
                    c => c.IsChecked);

            foreach (var c in EditCoordinators)
                c.IsChecked = !allAlreadyChecked;
        }


        // ============================================================
        // OPEN / CLOSE EDIT POPUP
        // ============================================================

        [RelayCommand]
        public void ToggleEdit()
        {
            // OPEN POPUP
            if (!IsEditing)
            {
                // If Admin selected one branch from a
                // multi-branch task, edit that specific task.
                // Otherwise edit the main task.
                var target =
                    SelectedSibling ?? Task;


                if (target == null)
                    return;


                EditTitle =
                    target.Title ?? "";


                EditDescription =
                    target.Description ?? "";


                EditPriority =
                    target.Priority ?? "";


                // Mark the currently assigned coordinator
                // as selected when the Edit Task form opens.
                foreach (var item in EditCoordinators)
                {
                    item.IsChecked =
                        item.Coordinator.UserId ==
                        target.AssignedTo;
                }


                // Load existing deadline.
                if (DateTime.TryParse(
                    target.Deadline,
                    out DateTime deadline))
                {
                    EditDeadline =
                        deadline.Date;


                    EditDeadlineTime =
                        deadline.TimeOfDay;


                    // Older tasks only stored the date,
                    // so their time will be 12:00 AM.
                    // Use the current time when editing
                    // those older tasks.
                    if (EditDeadlineTime ==
                        TimeSpan.Zero)
                    {
                        EditDeadlineTime =
                            DateTime.Now.TimeOfDay;
                    }
                }
                else
                {
                    EditDeadline =
                        DateTime.Today;


                    EditDeadlineTime =
                        DateTime.Now.TimeOfDay;
                }


                IsEditing = true;

                return;
            }


            // CLOSE POPUP
            IsEditing = false;
        }


        // ============================================================
        // SAVE EDITED TASK
        // ============================================================

        [RelayCommand]
        public async Task SaveChangesAsync()
        {
            // If Admin selected one branch from a multi-branch task,
            // edit that branch's specific task.
            // Otherwise edit the currently opened task.
            var target = SelectedSibling ?? Task;

            if (target == null)
                return;

            // ============================================================
            // VALIDATION
            // ============================================================

            if (string.IsNullOrWhiteSpace(EditTitle))
            {
                await Shell.Current.DisplayAlert(
                    "Required",
                    "Task title is required.",
                    "OK");

                return;
            }

            if (string.IsNullOrWhiteSpace(EditPriority))
            {
                await Shell.Current.DisplayAlert(
                    "Required",
                    "Please select a priority.",
                    "OK");

                return;
            }


            var targets =
                EditCoordinators
                    .Where(c => c.IsChecked)
                    .ToList();

            if (targets.Count == 0)
            {
                await Shell.Current.DisplayAlert(
                    "Required",
                    "Check at least one branch coordinator to assign this to.",
                    "OK");

                return;
            }


            try
            {
                IsLoading = true;

                // Keep the old information so we can mention
                // what changed in the notification if needed.
                string oldTitle = target.Title;
                string oldDeadline = target.Deadline;
                string oldPriority = target.Priority;

                // ========================================================
                // COMBINE DEADLINE DATE + TIME
                // ========================================================

                DateTime completeDeadline =
                    EditDeadline.Date.Add(EditDeadlineTime);


                // ========================================================
                // BATCH ID
                // ========================================================

                string batchId =
                    !string.IsNullOrWhiteSpace(
                        target.BatchId)
                        ? target.BatchId
                        : Guid.NewGuid().ToString();


                // ========================================================
                // UPDATE CURRENT TASK
                // ========================================================

                var firstCoordinator =
                    targets[0].Coordinator;


                target.BatchId =
                    batchId;

                target.Title =
                    EditTitle.Trim();

                target.Description =
                    EditDescription?.Trim() ?? "";

                target.Priority =
                    EditPriority;

                target.AssignedTo =
                    firstCoordinator.UserId;

                target.AssignedToName =
                    firstCoordinator.Username;

                target.BranchId =
                    firstCoordinator.BranchId;

                target.BranchName =
                    firstCoordinator.BranchName;

                target.Deadline =
                    completeDeadline.ToString(
                        "yyyy-MM-dd hh:mm tt");


                // ========================================================
                // SAVE CURRENT TASK
                // ========================================================

                bool saved =
                    await _firebase.UpdateTaskAsync(
                        target);

                if (!saved)
                {
                    await Shell.Current.DisplayAlert(
                        "Couldn't save",
                        "Check your internet connection and try again.",
                        "OK");

                    return;
                }


                // ========================================================
                // NOTIFY CURRENT COORDINATOR
                // ========================================================

                var firstNotification =
                    new NotificationModel
                    {
                        NotifId =
                            Guid.NewGuid().ToString(),

                        UserId =
                            firstCoordinator.UserId,

                        Title =
                            "Task Updated",

                        Message =
                            $"The task \"{target.Title}\" was updated by Admin. " +
                            $"Priority: {target.Priority}. " +
                            $"Deadline: {target.Deadline}.",

                        IsRead =
                            false
                    };

                await _firebase.CreateNotificationAsync(
                    firstNotification);


                // ========================================================
                // ASSIGN TO ADDITIONAL COORDINATORS
                // ========================================================

                var allTasks =
                    await _firebase.GetAllTasksAsync();


                foreach (var item in targets.Skip(1))
                {
                    var coordinator =
                        item.Coordinator;


                    // Do not create another copy if this
                    // coordinator already has the same batch task.
                    bool alreadyAssigned =
                        allTasks.Any(t =>
                            t.BatchId == batchId &&
                            t.AssignedTo ==
                            coordinator.UserId);


                    if (alreadyAssigned)
                        continue;


                    var additionalTask =
                        new TaskModel
                        {
                            TaskId =
                                Guid.NewGuid().ToString(),

                            BatchId =
                                batchId,

                            Title =
                                EditTitle.Trim(),

                            Description =
                                EditDescription?.Trim() ?? "",

                            Priority =
                                EditPriority,

                            Status =
                                "To Do",

                            AssignedTo =
                                coordinator.UserId,

                            AssignedToName =
                                coordinator.Username,

                            BranchId =
                                coordinator.BranchId,

                            BranchName =
                                coordinator.BranchName,

                            Deadline =
                                completeDeadline.ToString(
                                    "yyyy-MM-dd hh:mm tt"),

                            CreatedBy =
                                target.CreatedBy
                        };


                    bool additionalSaved =
                        await _firebase
                            .CreateTaskAsync(
                                additionalTask);


                    if (!additionalSaved)
                        continue;


                    var notification =
                        new NotificationModel
                        {
                            NotifId =
                                Guid.NewGuid().ToString(),

                            UserId =
                                coordinator.UserId,

                            Title =
                                "New Task Assigned",

                            Message =
                                $"You have a new task: {EditTitle}",

                            IsRead =
                                false
                        };


                    await _firebase
                        .CreateNotificationAsync(
                            notification);
                }


                // ========================================================
                // CLOSE POPUP
                // ========================================================

                IsEditing = false;

                await Shell.Current.DisplayAlert(
                    "Updated",
                    "Task updated successfully.",
                    "OK");

                // ========================================================
                // RELOAD
                // ========================================================

                await ReloadAfterEditAsync(
                    target.TaskId);
            }
            catch
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't save",
                    "Something went wrong. Check your internet connection and try again.",
                    "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }


        // ============================================================
        // RELOAD AFTER EDIT
        // ============================================================

        private async Task ReloadAfterEditAsync(
            string editedTaskId)
        {
            var tasks =
                await _firebase.GetAllTasksAsync();


            Task =
                tasks.FirstOrDefault(
                    t => t.TaskId == TaskId);


            if (Task == null)
                return;


            // Refresh main task feedback.
            var fb =
                await _firebase
                    .GetFeedbackByTaskAsync(
                        TaskId);


            Feedbacks =
                new ObservableCollection<FeedbackModel>(
                    fb);


            // Refresh sibling tasks.
            SiblingTasks =
                !string.IsNullOrWhiteSpace(
                    Task.BatchId)
                    ? new ObservableCollection<TaskModel>(
                        tasks
                            .Where(t =>
                                t.BatchId ==
                                Task.BatchId)
                            .OrderBy(t =>
                                t.BranchName))
                    : new ObservableCollection<TaskModel>();


            // If Admin was editing a selected branch,
            // keep that branch selected after saving.
            if (editedTaskId != TaskId)
            {
                SelectedSibling =
                    SiblingTasks.FirstOrDefault(
                        t =>
                            t.TaskId ==
                            editedTaskId);


                if (SelectedSibling != null)
                {
                    var siblingFb =
                        await _firebase
                            .GetFeedbackByTaskAsync(
                                SelectedSibling.TaskId);


                    SiblingFeedbacks =
                        new ObservableCollection<FeedbackModel>(
                            siblingFb);
                }
            }
            else
            {
                SelectedSibling = null;

                SiblingFeedbacks =
                    new ObservableCollection<FeedbackModel>();
            }
        }


        // ============================================================
        // DELETE TASK
        // ============================================================

        [RelayCommand]
        public async Task DeleteTaskAsync()
        {
            bool confirm =
                await Shell.Current.DisplayAlert(
                    "Delete",
                    "Delete this task?",
                    "Yes",
                    "No");


            if (!confirm)
                return;


            bool deleted =
                await _firebase.DeleteTaskAsync(
                    TaskId);


            if (!deleted)
            {
                await Shell.Current.DisplayAlert(
                    "Couldn't delete",
                    "Something went wrong, check your internet connection and try again.",
                    "OK");

                return;
            }


            await Shell.Current.GoToAsync("..");
        }
    }
}