using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    public class NotificationModel
    {
        public string NotifId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string UserId { get; set; } = "";
        public bool IsRead { get; set; } = false;
        public string CreatedAt { get; set; } = "";
        // "Call" for a "someone's calling your branch" notification, empty/
        // "General" for everything else. LinkedBranchId is only set for Call
        // notifications - it's what lets tapping one jump straight into that
        // branch's call instead of just marking it read.
        public string NotifType { get; set; } = "General";
        public string LinkedBranchId { get; set; } = "";
    }
}