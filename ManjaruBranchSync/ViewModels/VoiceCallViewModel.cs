using System;
using System.Collections.Generic;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ManjaruBranchSync.Models;
using ManjaruBranchSync.Services;
using System.Collections.ObjectModel;

namespace ManjaruBranchSync.ViewModels
{
    [QueryProperty(nameof(PreselectBranchId), "branchId")]
    public partial class VoiceCallViewModel : ObservableObject
    {
        private readonly FirebaseService _firebase;

        private const string AgoraAppId = "4b10f60494684a6a98d8cebb742cc508";

        private static readonly Dictionary<string, string> ChannelTokens = new()
        {
            { "manjaru-main", "007eJxTYFBbcIrfc7JQsjBfm8reo6/28MeXsR29LKMxa+XNCcky12coMJgkGRqkmRmYWJqYWZgkmiVaWqRYJKcmJZmbGCUnmxpYlLT3ZTH4vWWI+vqHmZGBkYEFiEGACUwyg0kWMMnDkJuYl5VYVKqbm5iZx8AAANovIXM=" },
            { "manjaru-colonbranch", "007eJxTYKj6n7vw5lMnwYQw7kufVt4Sa/7RFDyLi3Vjw+bvrz4eOhGqwGCSZGiQZmZgYmliZmGSaJZoaZFikZyalGRuYpScbGpgUdLel8Xg95ZBb8U9FkYGRgYWIAYBJjDJDCZZwKQwQ25iXlZiUalucn5Ofl5SUWJecgYDAwCOKifJ" },
            { "manjaru-cebubranch", "007eJxTYLC8dqT9nFKz9rnfKdGM+9b6nZ69N/OSCn+AmujM8qhb5Q8UGEySDA3SzAxMLE3MLEwSzRItLVIsklOTksxNjJKTTQ0sStr7shj83jJoCGxjZWRgZGABYhBgApPMYJIFTAox5CbmZSUWleoC9ZcmFSXmJWcwMAAAQNokNA==" },
            { "manjaru-smcitybranch", "007eJxTYLjgdrczvEa1TKYx6S3vXw4387/N6b3HI4XTLi27Lfvs31MFBpMkQ4M0MwMTSxMzC5NEs0RLixSL5NSkJHMTo+RkUwOLkva+LAa/twwJRXUsjAyMDCxADAJMYJIZTLKASRGG3MS8rMSiUt3i3OTMksqkosS85AwGBgDcyiZL" },
        };
        [ObservableProperty] private string callHtml = "";
        [ObservableProperty] private ObservableCollection<BranchModel> branches = new();
        [ObservableProperty] private BranchModel? selectedBranch;
        [ObservableProperty] private string preselectBranchId = "";

        public bool IsAdmin => Preferences.Get("userRole", "") == "Admin";
        public string CoordinatorBranchName => Preferences.Get("branchName", "Main");

        public VoiceCallViewModel(FirebaseService firebase)
        {
            _firebase = firebase;

            if (!IsAdmin)
                BuildCallPage(CoordinatorBranchName);
        }

        [RelayCommand]
        public async Task LoadBranchesAsync()
        {
            if (!IsAdmin) return;
            var list = await _firebase.GetAllBranchesAsync();
            Branches = new ObservableCollection<BranchModel>(list);

            if (!string.IsNullOrWhiteSpace(PreselectBranchId))
            {
                var match = list.FirstOrDefault(b => b.BranchId == PreselectBranchId);
                if (match != null) SelectedBranch = match;
            }
        }

        partial void OnSelectedBranchChanged(BranchModel? value)
        {
            if (value == null) return;
            BuildCallPage(value.BranchName);
            _ = NotifyBranchCoordinatorAsync(value);
        }

        private async Task NotifyBranchCoordinatorAsync(BranchModel branch)
        {
            var users = await _firebase.GetAllUsersAsync();
            var branchStaff = users.Where(u =>
                u.IsActive && u.BranchId == branch.BranchId &&
                (u.Role == "Coordinator" || u.Role == "Employee"));

            foreach (var person in branchStaff)
            {
                await _firebase.CreateNotificationAsync(new NotificationModel
                {
                    NotifId = Guid.NewGuid().ToString(),
                    Title = "Incoming Call",
                    Message = $"Admin is calling {branch.BranchName}. Tap to join.",
                    UserId = person.UserId,
                    IsRead = false,
                    NotifType = "Call",
                    LinkedBranchId = branch.BranchId
                });
            }
        }

        private void BuildCallPage(string branchName)
        {
            string channel = "manjaru-" +
                new string(branchName.Where(char.IsLetterOrDigit).ToArray()).ToLower();
            if (string.IsNullOrEmpty(channel.Replace("manjaru-", ""))) channel = "manjaru-main";

            string token = ChannelTokens.TryGetValue(channel, out var t) ? t : "";

            _ = _firebase.CreateCallLogAsync(new CallLogModel
            {
                CallID = Guid.NewGuid().ToString(),
                UserID = Preferences.Get("userId", ""),
                Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Status = "Opened",
                Duration = ""
            });

            CallHtml = $$"""
            <!DOCTYPE html>
            <html>
            <head>
            <meta name="viewport" content="width=device-width, initial-scale=1.0">
            <script src="https://download.agora.io/sdk/release/AgoraRTC_N-4.20.0.js"></script>
            <style>
                * { box-sizing: border-box; }
                body {
                    margin: 0; padding: 32px 24px; font-family: -apple-system, Roboto, sans-serif;
                    background: #F3F4F6; text-align: center;
                }
                .avatar-ring {
                    width: 128px; height: 128px; margin: 12px auto 22px;
                    display: flex; align-items: center; justify-content: center;
                    border-radius: 64px;
                }
                .avatar-ring.calling .avatar { animation: pulse-ring 1.6s ease-out infinite; }
                @keyframes pulse-ring {
                    0%   { box-shadow: 0 0 0 0 rgba(255,68,68,0.35); }
                    70%  { box-shadow: 0 0 0 22px rgba(255,68,68,0); }
                    100% { box-shadow: 0 0 0 0 rgba(255,68,68,0); }
                }
                .avatar {
                    width: 96px; height: 96px; border-radius: 48px;
                    background: #FF4444; color: white; font-size: 34px; font-weight: bold;
                    display: flex; align-items: center; justify-content: center;
                }
                h2 { color: #1F2937; margin: 0 0 6px; font-size: 20px; }
                p.status { color: #6B7280; font-size: 13.5px; margin: 0; min-height: 18px; }
                p.timer { color: #1F2937; font-size: 15px; font-weight: 600; letter-spacing: 1px; margin: 4px 0 0; }
                .controls { margin-top: 40px; }
                .btn-join {
                    border: none; border-radius: 27px; padding: 15px 38px;
                    font-size: 15px; font-weight: bold; cursor: pointer;
                    background: #FF4444; color: white;
                    box-shadow: 0 8px 20px rgba(255,68,68,0.30);
                }
                .active-controls {
                    display: none; align-items: center; justify-content: center; gap: 22px;
                }
                .btn-circle {
                    border: none; width: 58px; height: 58px; border-radius: 29px;
                    cursor: pointer; display: inline-flex; align-items: center; justify-content: center;
                }
                .btn-mute { background: #E5E7EB; }
                .btn-mute.active { background: #1F2937; }
                .btn-mute svg { stroke: #1F2937; }
                .btn-mute.active svg { stroke: white; }
                .btn-end { background: #FF4444; box-shadow: 0 8px 20px rgba(255,68,68,0.30); }
                .btn-label { display: block; font-size: 10.5px; color: #6B7280; margin-top: 8px; font-weight: 600; }
            </style>
            </head>
            <body>
                <div class="avatar-ring" id="avatarRing">
                    <div class="avatar">{{(branchName.Length > 0 ? branchName.Substring(0, 1) : "M")}}</div>
                </div>
                <h2>{{branchName}}</h2>
                <p class="status" id="status">Ready to call</p>
                <p class="timer" id="timer" style="display:none;">00:00</p>

                <div class="controls">
                    <button id="joinBtn" class="btn-join" onclick="joinCall()">Join Call</button>

                    <div id="activeControls" class="active-controls">
                        <div>
                            <button id="muteBtn" class="btn-circle btn-mute" onclick="toggleMute()">
                                <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#1F2937" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                    <rect x="9" y="2" width="6" height="12" rx="3" ry="3"></rect>
                                    <path d="M5 10a7 7 0 0 0 14 0"></path>
                                    <line x1="12" y1="19" x2="12" y2="22"></line>
                                    <line id="muteSlash" x1="3" y1="3" x2="21" y2="21" style="display:none"></line>
                                </svg>
                            </button>
                            <span class="btn-label" id="muteLabel">Mute</span>
                        </div>
                        <div>
                            <button id="leaveBtn" class="btn-circle btn-end" onclick="leaveCall()">
                                <svg width="24" height="24" viewBox="0 0 24 24" fill="white">
                                    <path d="M6.6 10.8c1.4 2.8 3.8 5.2 6.6 6.6l2.2-2.2c.3-.3.7-.4 1-.2 1.1.4 2.3.6 3.6.6.6 0 1 .4 1 1V20c0 .6-.4 1-1 1C10.9 21 3 13.1 3 3.6c0-.6.4-1 1-1h3.4c.6 0 1 .4 1 1 0 1.3.2 2.5.6 3.6.1.3 0 .7-.2 1z"></path>
                                </svg>
                            </button>
                            <span class="btn-label">End</span>
                        </div>
                    </div>
                </div>

            <script>
                const APP_ID = "{{AgoraAppId}}";
                const TOKEN = "{{token}}";
                const CHANNEL = "{{channel}}";
                const client = AgoraRTC.createClient({ mode: "rtc", codec: "vp8" });
                let localAudioTrack = null;
                let muted = false;
                let callSeconds = 0;
                let timerHandle = null;

                function setStatus(text) { document.getElementById("status").innerText = text; }

                function setCalling(isCalling) {
                    document.getElementById("avatarRing").classList.toggle("calling", isCalling);
                }

                function startTimer() {
                    callSeconds = 0;
                    const timerEl = document.getElementById("timer");
                    timerEl.style.display = "block";
                    updateTimerText();
                    timerHandle = setInterval(() => {
                        callSeconds++;
                        updateTimerText();
                    }, 1000);
                }

                function stopTimer() {
                    if (timerHandle) { clearInterval(timerHandle); timerHandle = null; }
                    document.getElementById("timer").style.display = "none";
                }

                function updateTimerText() {
                    const m = Math.floor(callSeconds / 60).toString().padStart(2, "0");
                    const s = (callSeconds % 60).toString().padStart(2, "0");
                    document.getElementById("timer").innerText = m + ":" + s;
                }

                client.on("user-published", async (user, mediaType) => {
                    await client.subscribe(user, mediaType);
                    if (mediaType === "audio") {
                        user.audioTrack.play();
                        setCalling(false);
                        setStatus("Connected");
                        startTimer();
                    }
                });

                client.on("user-left", () => {
                    stopTimer();
                    setCalling(true);
                    setStatus("Ringing - waiting for the other side...");
                });

                async function joinCall() {
                    try {
                        setCalling(true);
                        setStatus("Calling...");
                        await client.join(APP_ID, CHANNEL, TOKEN, null);
                        localAudioTrack = await AgoraRTC.createMicrophoneAudioTrack();
                        await client.publish([localAudioTrack]);
                        setStatus("Ringing - waiting for the other side...");
                        document.getElementById("joinBtn").style.display = "none";
                        document.getElementById("activeControls").style.display = "flex";
                    } catch (e) {
                        setCalling(false);
                        setStatus("Failed to connect: " + e.message);
                    }
                }

                async function leaveCall() {
                    if (localAudioTrack) { localAudioTrack.close(); }
                    await client.leave();
                    stopTimer();
                    setCalling(false);
                    setStatus("Ready to call");
                    document.getElementById("joinBtn").style.display = "inline-block";
                    document.getElementById("activeControls").style.display = "none";
                    muted = false;
                    document.getElementById("muteSlash").style.display = "none";
                    document.getElementById("muteBtn").classList.remove("active");
                    document.getElementById("muteLabel").innerText = "Mute";
                }

                function toggleMute() {
                    muted = !muted;
                    if (localAudioTrack) localAudioTrack.setEnabled(!muted);
                    document.getElementById("muteSlash").style.display = muted ? "block" : "none";
                    document.getElementById("muteBtn").classList.toggle("active", muted);
                    document.getElementById("muteLabel").innerText = muted ? "Unmute" : "Mute";
                }
            </script>
            </body>
            </html>
            """;
        }
    }
}