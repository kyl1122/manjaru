#if ANDROID
using Android.Webkit;
using Microsoft.Maui.Handlers;

namespace ManjaruBranchSync.Platforms.Android
{
    // Android's WebView blocks microphone access (getUserMedia) by default,
    // even if the app itself has RECORD_AUDIO permission - the WebView needs
    // its own explicit grant via WebChromeClient.onPermissionRequest.
    // Without this, the Agora Web SDK call page would load fine but the
    // microphone would silently never activate.
    public class VoiceCallWebChromeClient : WebChromeClient
    {
        public override void OnPermissionRequest(PermissionRequest? request)
        {
            if (request == null) return;
            request.Grant(request.GetResources());
        }
    }

    public static class VoiceCallWebViewSetup
    {
        public static void Register()
        {
            WebViewHandler.Mapper.AppendToMapping("VoiceCallMicPermission", (handler, view) =>
            {
                if (handler.PlatformView is global::Android.Webkit.WebView platformWebView)
                {
                    platformWebView.Settings.MediaPlaybackRequiresUserGesture = false;
                    platformWebView.SetWebChromeClient(new VoiceCallWebChromeClient());
                }
            });
        }
    }
}
#endif
