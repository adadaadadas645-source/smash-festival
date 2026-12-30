using System.Collections;
using UnityEngine;
#if UNITY_IOS
using Unity.Notifications.iOS;
#endif

namespace BoomSmash
{
    /// The phone's push token for our server (POST /me/push), so the owner can reach players while the game is closed
    /// (/admin/push: one player, a list, or everyone). iPhone: Apple's token (APNs), asked with the notifications'
    /// permission and again at every launch once it is allowed. Android: Firebase Cloud Messaging (Plugins/Android/
    /// BSPush.androidlib), only once Assets/Firebase/google-services.json has the app. Sent once per token.
    public static class BSPush
    {
        const string SentKey = "bs_push_sent";

        /// At every launch (BSBackend.Begin): the token, once the phone allows notifications. No question asked here.
        public static IEnumerator Register()
        {
            yield return new WaitForSecondsRealtime(3f); // after the player's own sign-in at the server
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidJavaClass bridge = null;
            try
            {
                bridge = new AndroidJavaClass("com.blocks.boom.push.BSPush");
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                bridge.CallStatic("start", activity);
            }
            catch (System.Exception e) { Debug.LogWarning($"PUSH android: {e.Message}"); yield break; }
            for (int i = 0; i < 30; i++)
            {
                yield return new WaitForSecondsRealtime(1f);
                string t = bridge.CallStatic<string>("token");
                if (!string.IsNullOrEmpty(t)) { Send(t, "fcm"); yield break; }
            }
            BSPerf.Log("PUSH android: no token (google-services.json for com.blocks.boom missing?)");
#elif UNITY_IOS && !UNITY_EDITOR
            if (iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus != AuthorizationStatus.Authorized) yield break;
            yield return Ask();
#else
            yield break;
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        /// The phone's answer, and with it Apple's token (also used for the permission's own question).
        public static IEnumerator Ask()
        {
            using var request = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound, true);
            float until = Time.realtimeSinceStartup + 120f;
            while (!request.IsFinished && Time.realtimeSinceStartup < until) yield return null;
            BSPerf.Log($"PUSH ios: granted {request.Granted}, token {(string.IsNullOrEmpty(request.DeviceToken) ? "none" : "yes")} {request.Error}");
            if (request.Granted && !string.IsNullOrEmpty(request.DeviceToken)) Send(request.DeviceToken, Env);
        }

        /// Apple's test server for builds from Xcode and the cable, its real one for the App Store and TestFlight.
#if SF_STORE
        const string Env = "production";
#else
        const string Env = "sandbox";
#endif
#endif

        static void Send(string token, string env)
        {
            string key = env + ":" + token;
            if (PlayerPrefs.GetString(SentKey, "") == key) return;
            BSBackend.PushToken(token, env, ok =>
            {
                if (!ok) return;
                PlayerPrefs.SetString(SentKey, key);
                PlayerPrefs.Save();
                BSPerf.Log($"PUSH token sent ({env})");
            });
        }
    }
}
