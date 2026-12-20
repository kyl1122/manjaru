using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reactive.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

using Firebase.Database;
using Firebase.Database.Query;
using Firebase.Database.Streaming;
using ManjaruBranchSync.Models;
using Microsoft.Maui.Storage;

namespace ManjaruBranchSync.Services
{
    public class FirebaseService
    {
        private readonly FirebaseClient _firebase;

        private const string FirebaseUrl =
            "https://manjarubranchsync-f2704-default-rtdb.firebaseio.com";

        private static readonly HttpClient _http = new HttpClient();

        private const string EmailJsServiceId = "service_r407ddx";
        private const string EmailJsTemplateId = "template_evxdfih";
        private const string EmailJsPublicKey = "QITgcFFe3RlBfV3Kq";

        // Keep your current EmailJS private key here.
        private const string EmailJsPrivateKey = "vec2EyCBF8_9mpQHORmzF";

        private const string PasswordHashPrefix = "PBKDF2";
        private const int PasswordIterations = 600000;
        private const int PasswordSaltSize = 16;
        private const int PasswordHashSize = 32;

        public const string PasswordRequirements =
            "Password must be 8 to 64 characters and include an uppercase letter, " +
            "a lowercase letter, a number, and a special character, with no spaces.";

        public FirebaseService()
        {
            _firebase = new FirebaseClient(FirebaseUrl);
        }

        // ============================================================
        // LOGIN
        // ============================================================

        public async Task<UserModel?> LoginAsync(
            string email,
            string password)
        {
            try
            {
                var users = await _firebase
                    .Child("users")
                    .OnceAsync<UserModel>();

                var user = users.FirstOrDefault(u =>
                    u.Object != null &&
                    u.Object.Email.ToLower() == email.ToLower() &&
                    u.Object.IsActive);

                if (user == null ||
                    !VerifyPassword(password, user.Object.Password))
                {
                    return null;
                }

                var result = user.Object;
                result.UserId = user.Key;

                // Automatically migrate old plain-text password.
                if (!IsPasswordHash(result.Password))
                {
                    result.Password = HashPassword(password);

                    await UpdateUserAsync(result);
                }

                return result;
            }
            catch
            {
                return null;
            }
        }

        // ============================================================
        // USERS
        // ============================================================

        public async Task<bool> CreateUserAsync(UserModel user)
        {
            try
            {
                var existing = await _firebase
                    .Child("users")
                    .OnceAsync<UserModel>();

                bool emailExists = existing.Any(u =>
                    u.Object != null &&
                    u.Object.Email.ToLower() ==
                    user.Email.ToLower());

                if (emailExists)
                    return false;

                if (!IsPasswordHash(user.Password))
                {
                    if (!IsPasswordValid(user.Password))
                        return false;

                    user.Password =
                        HashPassword(user.Password);
                }

                await _firebase
                    .Child("users")
                    .Child(user.UserId)
                    .PutAsync(user);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<UserModel>> GetAllUsersAsync()
        {
            try
            {
                var users = await _firebase
                    .Child("users")
                    .OnceAsync<UserModel>();

                return users
                    .Where(u => u.Object != null)
                    .Select(u =>
                    {
                        u.Object.UserId = u.Key;
                        return u.Object;
                    })
                    .ToList();
            }
            catch
            {
                return new List<UserModel>();
            }
        }

        public async Task<bool> UpdateUserAsync(UserModel user)
        {
            try
            {
                if (user == null ||
                    string.IsNullOrWhiteSpace(user.UserId))
                {
                    await Shell.Current.DisplayAlert(
                        "Update Error",
                        "User ID is missing.",
                        "OK");

                    return false;
                }

                if (!IsPasswordHash(user.Password))
                {
                    if (!IsPasswordValid(user.Password))
                    {
                        await Shell.Current.DisplayAlert(
                            "Update Error",
                            "The stored password is not valid.",
                            "OK");

                        return false;
                    }

                    user.Password =
                        HashPassword(user.Password);
                }

                await _firebase
                    .Child("users")
                    .Child(user.UserId)
                    .PutAsync(user);

                return true;
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert(
                    "Firebase Error",
                    ex.Message,
                    "OK");

                return false;
            }
        }
        public async Task<bool> UpdateUserInformationAsync(UserModel user)
        {
            try
            {
                if (user == null ||
                    string.IsNullOrWhiteSpace(user.UserId))
                {
                    return false;
                }

                await _firebase
                    .Child("users")
                    .Child(user.UserId)
                    .PutAsync(user);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // BRANCHES
        // ============================================================

        public async Task<bool> CreateBranchAsync(
            BranchModel branch)
        {
            try
            {
                await _firebase
                    .Child("branches")
                    .Child(branch.BranchId)
                    .PutAsync(branch);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateBranchAsync(
            BranchModel branch)
        {
            try
            {
                await _firebase
                    .Child("branches")
                    .Child(branch.BranchId)
                    .PutAsync(branch);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<BranchModel>>
            GetAllBranchesAsync()
        {
            try
            {
                var branches = await _firebase
                    .Child("branches")
                    .OnceAsync<BranchModel>();

                return branches
                    .Where(b => b.Object != null)
                    .Select(b =>
                    {
                        b.Object.BranchId = b.Key;
                        return b.Object;
                    })
                    .ToList();
            }
            catch
            {
                return new List<BranchModel>();
            }
        }

        public async Task<bool> DeleteBranchAsync(
            string branchId)
        {
            try
            {
                await _firebase
                    .Child("branches")
                    .Child(branchId)
                    .DeleteAsync();

                return true;
            }
            catch
            {
                return false;
            }
        }
        public async Task<bool> DeleteUserAsync(string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return false;

                await _firebase
                    .Child("users")
                    .Child(userId)
                    .DeleteAsync();

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"DeleteUserAsync Error: {ex.Message}");

                return false;
            }
        }

        // ============================================================
        // TASKS
        // ============================================================

        public async Task<bool> CreateTaskAsync(TaskModel task)
        {
            try
            {
                task.CreatedAt =
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss");

                await _firebase
                    .Child("tasks")
                    .Child(task.TaskId)
                    .PutAsync(task);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<TaskModel>> GetAllTasksAsync()
        {
            try
            {
                var tasks = await _firebase
                    .Child("tasks")
                    .OnceAsync<TaskModel>();

                return tasks
                    .Where(t => t.Object != null)
                    .Select(t =>
                    {
                        t.Object.TaskId = t.Key;
                        return t.Object;
                    })
                    .ToList();
            }
            catch
            {
                return new List<TaskModel>();
            }
        }

        public async Task<List<TaskModel>>
            GetTasksByBranchAsync(string branchId)
        {
            try
            {
                var tasks = await _firebase
                    .Child("tasks")
                    .OnceAsync<TaskModel>();

                return tasks
                    .Where(t =>
                        t.Object != null &&
                        t.Object.BranchId == branchId)
                    .Select(t =>
                    {
                        t.Object.TaskId = t.Key;
                        return t.Object;
                    })
                    .ToList();
            }
            catch
            {
                return new List<TaskModel>();
            }
        }

        // ============================================================
        // UPDATE TASK
        // ============================================================
        // notifyAdmin:
        // false = normal update only
        // true  = update task + send notification to Admin
        // ============================================================

        public async Task<bool> UpdateTaskAsync(
            TaskModel task,
            bool notifyAdmin = false)
        {
            try
            {
                await _firebase
                    .Child("tasks")
                    .Child(task.TaskId)
                    .PutAsync(task);

                if (notifyAdmin)
                {
                    string username =
                        Preferences.Get(
                            "username",
                            "Branch Coordinator");

                    string branchName =
                        string.IsNullOrWhiteSpace(
                            task.BranchName)
                            ? "a branch"
                            : task.BranchName;

                    await NotifyAdminsAsync(
                        "Task Updated",
                        $"{username} from {branchName} updated \"{task.Title}\" to {task.Status}.");
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteTaskAsync(
            string taskId)
        {
            try
            {
                await _firebase
                    .Child("tasks")
                    .Child(taskId)
                    .DeleteAsync();

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // NOTIFICATIONS
        // ============================================================

        public async Task<bool> CreateNotificationAsync(
            NotificationModel notif)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(notif.NotifId))
                {
                    notif.NotifId =
                        Guid.NewGuid().ToString();
                }

                notif.CreatedAt =
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss");

                await _firebase
                    .Child("notifications")
                    .Child(notif.NotifId)
                    .PutAsync(notif);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // NOTIFY ADMIN
        // ============================================================
        // RoleId 1 = Admin
        //
        // Creates one notification for every active Admin.
        // AdminNotificationsPage will receive it because the
        // notification UserId is the Admin's actual Firebase UserId.
        // ============================================================

        public async Task NotifyAdminsAsync(
            string title,
            string message)
        {
            try
            {
                var users = await GetAllUsersAsync();

                var admins = users
                    .Where(u =>
                        u.IsActive &&
                        string.Equals(
                            u.Role,
                            "Admin",
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var admin in admins)
                {
                    if (string.IsNullOrWhiteSpace(
                        admin.UserId))
                    {
                        continue;
                    }

                    var notification =
                        new NotificationModel
                        {
                            NotifId =
                                Guid.NewGuid()
                                    .ToString(),

                            UserId =
                                admin.UserId,

                            Title =
                                title,

                            Message =
                                message,

                            IsRead =
                                false
                        };

                    await CreateNotificationAsync(
                        notification);
                }
            }
            catch
            {
                // Do not prevent task updates if a
                // notification temporarily fails.
            }
        }

        public async Task<List<NotificationModel>>
            GetNotificationsAsync(string userId)
        {
            try
            {
                var notifs = await _firebase
                    .Child("notifications")
                    .OnceAsync<NotificationModel>();

                return notifs
                    .Where(n =>
                        n.Object != null &&
                        n.Object.UserId == userId)
                    .Select(n =>
                    {
                        n.Object.NotifId = n.Key;
                        return n.Object;
                    })
                    .OrderByDescending(
                        n => n.CreatedAt)
                    .ToList();
            }
            catch
            {
                return new List<NotificationModel>();
            }
        }

        public IObservable<
            FirebaseEvent<NotificationModel>>
            ObserveNotifications(string userId)
        {
            return _firebase
                .Child("notifications")
                .AsObservable<NotificationModel>()
                .Where(e =>
                    e.Object != null &&
                    e.Object.UserId == userId);
        }

        public async Task<bool>
            MarkNotificationReadAsync(
                string notifId)
        {
            try
            {
                await _firebase
                    .Child("notifications")
                    .Child(notifId)
                    .Child("IsRead")
                    .PutAsync(true);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // FEEDBACK
        // ============================================================

        public async Task<bool> SendFeedbackAsync(
            FeedbackModel feedback)
        {
            try
            {
                feedback.CreatedAt =
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss");

                await _firebase
                    .Child("feedback")
                    .Child(feedback.FeedbackId)
                    .PutAsync(feedback);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<FeedbackModel>>
            GetFeedbackByTaskAsync(string taskId)
        {
            try
            {
                var feedbacks = await _firebase
                    .Child("feedback")
                    .OnceAsync<FeedbackModel>();

                return feedbacks
                    .Where(f =>
                        f.Object != null &&
                        f.Object.TaskId == taskId)
                    .Select(f =>
                    {
                        f.Object.FeedbackId =
                            f.Key;

                        return f.Object;
                    })
                    .OrderByDescending(
                        f => f.CreatedAt)
                    .ToList();
            }
            catch
            {
                return new List<FeedbackModel>();
            }
        }

        public async Task<List<FeedbackModel>>
            GetAllFeedbackAsync()
        {
            try
            {
                var feedbacks = await _firebase
                    .Child("feedback")
                    .OnceAsync<FeedbackModel>();

                return feedbacks
                    .Where(f =>
                        f.Object != null)
                    .Select(f =>
                    {
                        f.Object.FeedbackId =
                            f.Key;

                        return f.Object;
                    })
                    .OrderByDescending(
                        f => f.CreatedAt)
                    .ToList();
            }
            catch
            {
                return new List<FeedbackModel>();
            }
        }

        public async Task<bool>
            ReplyToFeedbackAsync(
                string feedbackId,
                string replyText)
        {
            try
            {
                await _firebase
                    .Child("feedback")
                    .Child(feedbackId)
                    .Child("Reply")
                    .PutAsync(replyText);

                await _firebase
                    .Child("feedback")
                    .Child(feedbackId)
                    .Child("IsReplied")
                    .PutAsync(true);

                await _firebase
                    .Child("feedback")
                    .Child(feedbackId)
                    .Child("RepliedAt")
                    .PutAsync(
                        DateTime.Now.ToString(
                            "yyyy-MM-dd HH:mm:ss"));

                return true;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // EVALUATIONS
        // ============================================================

        public async Task<bool> SubmitEvaluationAsync(
            EvaluationModel eval)
        {
            try
            {
                eval.EvaluationId =
                    string.IsNullOrEmpty(
                        eval.EvaluationId)
                        ? Guid.NewGuid()
                            .ToString()
                        : eval.EvaluationId;

                eval.CreatedAt =
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss");

                await _firebase
                    .Child("evaluations")
                    .Child(eval.EvaluationId)
                    .PutAsync(eval);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<EvaluationModel>>
            GetEvaluationsByBranchAsync(
                string branchId)
        {
            try
            {
                var items = await _firebase
                    .Child("evaluations")
                    .OnceAsync<EvaluationModel>();

                return items
                    .Where(e =>
                        e.Object != null &&
                        e.Object.BranchId ==
                        branchId)
                    .Select(e =>
                    {
                        e.Object.EvaluationId =
                            e.Key;

                        return e.Object;
                    })
                    .OrderByDescending(
                        e => e.CreatedAt)
                    .ToList();
            }
            catch
            {
                return new List<EvaluationModel>();
            }
        }

        // ============================================================
        // PASSWORD HELPERS
        // ============================================================

        private static string SanitizeKey(
            string raw)
        {
            return raw
                .Replace(".", "_dot_")
                .Replace("#", "_h_")
                .Replace("$", "_d_")
                .Replace("[", "_")
                .Replace("]", "_")
                .Replace("/", "_")
                .ToLower();
        }

        public static bool IsPasswordValid(
            string password)
        {
            if (string.IsNullOrEmpty(password) ||
                password.Length < 8 ||
                password.Length > 64)
            {
                return false;
            }

            return
                password.Any(char.IsUpper) &&
                password.Any(char.IsLower) &&
                password.Any(char.IsDigit) &&
                password.Any(c =>
                    !char.IsLetterOrDigit(c) &&
                    !char.IsWhiteSpace(c)) &&
                !password.Any(
                    char.IsWhiteSpace);
        }

        private static string HashPassword(
            string password)
        {
            byte[] salt =
                RandomNumberGenerator
                    .GetBytes(
                        PasswordSaltSize);

            byte[] hash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    PasswordIterations,
                    HashAlgorithmName.SHA256,
                    PasswordHashSize);

            return
                $"{PasswordHashPrefix}" +
                $"${PasswordIterations}" +
                $"${Convert.ToBase64String(salt)}" +
                $"${Convert.ToBase64String(hash)}";
        }

        private static bool VerifyPassword(
            string password,
            string storedPassword)
        {
            if (TryReadPasswordHash(
                storedPassword,
                out int iterations,
                out byte[] salt,
                out byte[] expectedHash))
            {
                byte[] actualHash =
                    Rfc2898DeriveBytes
                        .Pbkdf2(
                            password,
                            salt,
                            iterations,
                            HashAlgorithmName.SHA256,
                            expectedHash.Length);

                return CryptographicOperations
                    .FixedTimeEquals(
                        actualHash,
                        expectedHash);
            }

            // Legacy plain-text password support.
            return string.Equals(
                password,
                storedPassword,
                StringComparison.Ordinal);
        }

        private static bool IsPasswordHash(
            string password)
        {
            return TryReadPasswordHash(
                password,
                out _,
                out _,
                out _);
        }

        private static bool TryReadPasswordHash(
            string storedPassword,
            out int iterations,
            out byte[] salt,
            out byte[] hash)
        {
            iterations = 0;
            salt = Array.Empty<byte>();
            hash = Array.Empty<byte>();

            if (string.IsNullOrWhiteSpace(
                storedPassword))
            {
                return false;
            }

            string[] parts =
                storedPassword.Split('$');

            if (parts.Length != 4 ||
                parts[0] != PasswordHashPrefix ||
                !int.TryParse(
                    parts[1],
                    out iterations) ||
                iterations < 100000 ||
                iterations > 1000000)
            {
                return false;
            }

            try
            {
                salt =
                    Convert.FromBase64String(
                        parts[2]);

                hash =
                    Convert.FromBase64String(
                        parts[3]);

                return
                    salt.Length ==
                    PasswordSaltSize &&
                    hash.Length ==
                    PasswordHashSize;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // ============================================================
        // FORGOT PASSWORD / OTP
        // ============================================================

        public async Task<(
            bool userFound,
            string otp,
            bool emailSent)>
            RequestPasswordResetOtpAsync(
                string email)
        {
            var users =
                await GetAllUsersAsync();

            var user =
                users.FirstOrDefault(u =>
                    u.Email.Equals(
                        email.Trim(),
                        StringComparison
                            .OrdinalIgnoreCase) &&
                    u.IsActive);

            if (user == null)
            {
                return (
                    false,
                    "",
                    false);
            }

            string otp =
                RandomNumberGenerator
                    .GetInt32(
                        100000,
                        1000000)
                    .ToString();

            // OTP expires 15 minutes after generation.
            DateTime expiry =
                DateTime.Now.AddMinutes(15);

            var reset =
                new PasswordResetModel
                {
                    Email =
                        email.Trim(),

                    Otp =
                        otp,

                    ExpiresAt =
                        expiry.ToString(
                            "yyyy-MM-dd HH:mm:ss"),

                    Used =
                        false
                };

            try
            {
                await _firebase
                    .Child("passwordResets")
                    .Child(
                        SanitizeKey(
                            email.Trim()))
                    .PutAsync(reset);
            }
            catch
            {
                return (
                    true,
                    "",
                    false);
            }

            bool emailSent =
                await SendOtpEmailAsync(
                    email.Trim(),
                    otp,
                    expiry.ToString(
                        "h:mm tt"));

            return (
                true,
                otp,
                emailSent);
        }

        public async Task<bool>
            VerifyOtpAndResetPasswordAsync(
                string email,
                string otp,
                string newPassword)
        {
            try
            {
                if (!IsPasswordValid(
                    newPassword))
                {
                    return false;
                }

                var reset =
                    await _firebase
                        .Child("passwordResets")
                        .Child(
                            SanitizeKey(email))
                        .OnceSingleAsync<
                            PasswordResetModel>();

                if (reset == null ||
                    reset.Used ||
                    reset.Otp != otp)
                {
                    return false;
                }

                if (!DateTime.TryParse(
                        reset.ExpiresAt,
                        out var expiry) ||
                    DateTime.Now > expiry)
                {
                    return false;
                }

                var users =
                    await GetAllUsersAsync();

                var user =
                    users.FirstOrDefault(u =>
                        u.Email.ToLower() ==
                        email.ToLower());

                if (user == null)
                    return false;

                user.Password =
                    newPassword;

                bool saved =
                    await UpdateUserAsync(user);

                if (!saved)
                    return false;

                reset.Used = true;

                await _firebase
                    .Child("passwordResets")
                    .Child(
                        SanitizeKey(email))
                    .PutAsync(reset);

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool>
            SendOtpEmailAsync(
                string toEmail,
                string otp,
                string expiryTimeDisplay)
        {
            try
            {
                var payload =
                    new
                    {
                        service_id =
                            EmailJsServiceId,

                        template_id =
                            EmailJsTemplateId,

                        user_id =
                            EmailJsPublicKey,

                        accessToken =
                            EmailJsPrivateKey,

                        template_params =
                            new
                            {
                                to_email =
                                    toEmail.Trim(),

                                otp_code =
                                    otp,

                                expiry_time =
                                    expiryTimeDisplay
                            }
                    };

                var json =
                    JsonSerializer.Serialize(
                        payload);

                using var content =
                    new StringContent(
                        json,
                        Encoding.UTF8,
                        "application/json");

                var response =
                    await _http.PostAsync(
                        "https://api.emailjs.com/api/v1.0/email/send",
                        content);

                var responseMessage =
                    await response.Content
                        .ReadAsStringAsync();

                System.Diagnostics.Debug
                    .WriteLine(
                        $"EmailJS status: {(int)response.StatusCode}");

                System.Diagnostics.Debug
                    .WriteLine(
                        $"EmailJS response: {responseMessage}");

                return response
                    .IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug
                    .WriteLine(
                        $"EmailJS exception: {ex.Message}");

                return false;
            }
        }

        // ============================================================
        // DEADLINE REMINDERS
        // ============================================================

        public async Task
            CheckAndSendDeadlineRemindersAsync()
        {
            try
            {
                var tasks =
                    await GetAllTasksAsync();

                var dueSoon =
                    tasks.Where(t =>
                        t.Status != "Done" &&
                        !t.ReminderSent &&
                        DateTime.TryParse(
                            t.Deadline,
                            out var deadline) &&
                        deadline.Date <=
                            DateTime.Today
                                .AddDays(1) &&
                        deadline.Date >=
                            DateTime.Today);

                foreach (var task in dueSoon)
                {
                    var notif =
                        new NotificationModel
                        {
                            NotifId =
                                Guid.NewGuid()
                                    .ToString(),

                            Title =
                                "Deadline Approaching",

                            Message =
                                $"\"{task.Title}\" is due on {task.Deadline}.",

                            UserId =
                                task.AssignedTo,

                            IsRead =
                                false
                        };

                    await CreateNotificationAsync(
                        notif);

                    task.ReminderSent = true;

                    // IMPORTANT:
                    // false means this internal reminder update
                    // does NOT notify the Admin.
                    await UpdateTaskAsync(
                        task,
                        false);
                }
            }
            catch
            {
            }
        }

        // ============================================================
        // CALL LOGS
        // ============================================================

        public async Task<List<CallLogModel>>
            GetCallLogsAsync()
        {
            try
            {
                var logs =
                    await _firebase
                        .Child("callLogs")
                        .OnceAsync<
                            CallLogModel>();

                return logs
                    .Where(l =>
                        l.Object != null)
                    .Select(l =>
                    {
                        l.Object.CallID =
                            string.IsNullOrEmpty(
                                l.Object.CallID)
                                ? l.Key
                                : l.Object.CallID;

                        return l.Object;
                    })
                    .ToList();
            }
            catch
            {
                return new List<
                    CallLogModel>();
            }
        }

        public async Task<bool>
            CreateCallLogAsync(
                CallLogModel log)
        {
            try
            {
                await _firebase
                    .Child("callLogs")
                    .Child(log.CallID)
                    .PutAsync(log);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public IObservable<
            FirebaseEvent<CallLogModel>>
            ObserveCallLogs(
                string userId)
        {
            return _firebase
                .Child("callLogs")
                .AsObservable<CallLogModel>()
                .Where(e =>
                    e.Object != null &&
                    e.Object.UserID ==
                    userId);
        }
    }
}