using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    // A manual evaluation the admin submits for a branch, separate from the
    // auto-computed completion-rate stats on the Performance Evaluation page.
    // Lets the admin actually record a judgment call, not just view numbers.
    public class EvaluationModel
    {
        public string EvaluationId { get; set; } = "";
        public string BranchId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public int Rating { get; set; } = 5; // 1-5 stars
        public string Remarks { get; set; } = "";
        public string EvaluatedBy { get; set; } = "";
        public string CreatedAt { get; set; } = "";
    }
}
