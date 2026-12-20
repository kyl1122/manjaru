using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    public class UserModel
    {
        public string UserId { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string Role { get; set; } = "";
        public string BranchId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }
}