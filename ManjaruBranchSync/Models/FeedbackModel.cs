using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    public class FeedbackModel
    {
        public string FeedbackId { get; set; } = "";
        public string TaskId { get; set; } = "";
        public string TaskTitle { get; set; } = "";
        public string Message { get; set; } = "";
        public string FromUserId { get; set; } = "";
        public string FromUsername { get; set; } = "";
        public string ToUserId { get; set; } = "";
        public string CreatedAt { get; set; } = "";

        // Admin reply thread on this feedback item.
        public string Reply { get; set; } = "";
        public string RepliedAt { get; set; } = "";
        public bool IsReplied { get; set; } = false;
    }
}
