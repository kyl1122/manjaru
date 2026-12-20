using System;
using System.Collections.Generic;
using System.Text;

namespace ManjaruBranchSync.Models
{
    // One row per in-flight "forgot password" request, keyed by a sanitized
    // version of the user's email (see FirebaseService.SanitizeKey). Overwritten
    // each time the user requests a new OTP, so only the latest code is ever valid.
    public class PasswordResetModel
    {
        public string Email { get; set; } = "";
        public string Otp { get; set; } = "";
        public string ExpiresAt { get; set; } = "";
        public bool Used { get; set; } = false;
    }
}
