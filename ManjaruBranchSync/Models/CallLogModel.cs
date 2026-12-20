using System;

namespace ManjaruBranchSync.Models
{
    // Matches the "callLogs" node exactly as found in the shared Firebase
    // project (written by an earlier build of this app) - field names and
    // casing kept identical so existing records read correctly.
    public class CallLogModel
    {
        public string CallID { get; set; } = "";
        public string Duration { get; set; } = "";
        public string Status { get; set; } = "";
        public string Time { get; set; } = "";
        public string UserID { get; set; } = "";
    }
}
