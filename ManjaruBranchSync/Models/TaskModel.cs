using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    public class TaskModel
    {
        public string TaskId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Priority { get; set; } = "Normal";
        public string Status { get; set; } = "To Do";
        public string AssignedTo { get; set; } = "";
        public string AssignedToName { get; set; } = "";
        public string BranchId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public string Deadline { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public string CreatedBy { get; set; } = "";
        public bool ReminderSent { get; set; } = false;

        // Every task created in one "Create Task" action shares the same
        // BatchId, whether it went to one branch or ten - lets Task Detail
        // show the full "assigned to" spread instead of just this one branch's
        // slice of it. Empty for tasks predating this field.
        public string BatchId { get; set; } = "";

        // Set the moment a coordinator marks a task Completed - used by the
        // Performance Evaluation screen to show how long tasks actually took.
        public string CompletedAt { get; set; } = "";
    }
}
