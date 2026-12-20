using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    public class BranchModel
    {
        public string BranchId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public string Location { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }
}