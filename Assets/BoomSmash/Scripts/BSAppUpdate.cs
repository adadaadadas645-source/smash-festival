using System;
using System.Collections;
using UnityEngine;

namespace BoomSmash
{
    /// Is this copy of the game out of date? The server says which version each store has (GET /config/version/ios|android):
    /// it finds `latest` and the store link in the App Store and on Google Play by itself; `min` (and overrides) come from
    /// Firestore smash_festival_config/version_ios and /version_android. On Android, Google Play's versionCode is compared
    /// (`latestCode`), so a renamed release still counts.
    ///   below `min`    the Update card comes with no close: the game cannot be played until it is updated;
    ///   below `latest` the Update card comes once a day and may be closed.
    /// The last answer is kept on the phone, so a required update still holds with no connection; once the phone has the new
    /// version the same answer no longer applies to it.
    public static class BSAppUpdate
    {
        /// Blocks Boom's App Store number, only for when the server gives no link (it finds the app's own by itself).
        /// Empty: the App Store's search for the game. App Store Connect > the app > App Information > Apple ID.
        public const string AppStoreId = "";
        const string StoreName = "Blocks Boom";

        [Serializable] public class Answer { public bool enabled; public string latest = "", min = "", url = ""; public int latestCode; }

        public enum Need { None, Optional, Forced }

        const string AnswerKey = "bs_update_answer", ShownKey = "bs_update_shown_", TestKey = "bs_update_test";
        static readonly TimeSpan OptionalAgain = TimeSpan.FromHours(24);

        static Answer _answer;
        static bool _shownThisLaunch;

        public static Answer Last
        {
            get
            {
                if (_answer != null) return _answer;
                string s = PlayerPrefs.GetString(AnswerKey, "");
                try { _answer = s.Length > 0 ? JsonUtility.FromJson<Answer>(s) : null; }
                catch (ArgumentException) { _answer = null; }
                return _answer ??= new Answer();
            }
        }

        /// The server's answer (null: it did not answer, the last one stands).
        public static void Told(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            Answer a;
            try { a = JsonUtility.FromJson<Answer>(json); }
            catch (ArgumentException) { return; }
            if (a == null) return;
            _answer = a;
            PlayerPrefs.SetString(AnswerKey, JsonUtility.ToJson(a));
            PlayerPrefs.Save();
            BSPerf.Log($"UPDATE told: on {a.enabled}, latest {a.latest} ({a.latestCode}), min {a.min}; this copy {Application.version} ({MyCode}) -> {Current}");
        }

        /// What this copy needs now, whether or not the card is due.
        public static Need Current
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                // A test from the menu (BoomSmash > Update Card > …): "optional" or "forced".
                string test = PlayerPrefs.GetString(TestKey, "");
                if (test == "forced") return Need.Forced;
                if (test == "optional") return Need.Optional;
#endif
                var a = Last;
                if (!a.enabled) return Need.None;
                string mine = Application.version;
                if (a.min.Length > 0 && Compare(mine, a.min) < 0) return Need.Forced;
                if (a.latestCode > 0 && MyCode > 0) return MyCode < a.latestCode ? Need.Optional : Need.None;
                if (a.latest.Length > 0 && Compare(mine, a.latest) < 0) return Need.Optional;
                return Need.None;
            }
        }

        /// The card is to show now: always when the update is required; when it is not, once a launch and once a day for
        /// each new version.
        public static bool Due
        {
            get
            {
                var need = Current;
                if (need == Need.Forced) return true;
                if (need != Need.Optional || _shownThisLaunch) return false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (PlayerPrefs.GetString(TestKey, "").Length > 0) return true;
#endif
                string at = PlayerPrefs.GetString(ShownKey + Last.latest, "");
                return !(long.TryParse(at, out long ticks) && DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) < OptionalAgain);
            }
        }

        public static void Shown()
        {
            _shownThisLaunch = true;
            if (Current != Need.Optional) return;
            PlayerPrefs.SetString(ShownKey + Last.latest, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }

        /// Where the button goes: the server's link if it gave one, else this game's page in this phone's store.
        public static string StoreUrl
        {
            get
            {
                string url = Last.url ?? "";
                if (url.Length > 0) return url;
                if (Application.platform == RuntimePlatform.Android)
                    return "market://details?id=" + Application.identifier;
                if (AppStoreId.Length > 0)
                    return Application.platform == RuntimePlatform.IPhonePlayer ? "itms-apps://apps.apple.com/app/id" + AppStoreId : "https://apps.apple.com/app/id" + AppStoreId;
#if UNITY_EDITOR
                if (UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android)
                    return "https://play.google.com/store/apps/details?id=" + Application.identifier;
#endif
                return "https://apps.apple.com/search?term=" + Uri.EscapeDataString(StoreName);
            }
        }

        public static void OpenStore()
        {
            string url = StoreUrl;
            BSPerf.Log("UPDATE store opened: " + url);
            Application.OpenURL(url);
        }

        static int _myCode = -1;

        /// This copy's versionCode on Android (Player Settings > Bundle Version Code); 0 elsewhere or when it cannot be read.
        static int MyCode
        {
            get
            {
                if (_myCode >= 0) return _myCode;
                _myCode = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using var pm = activity.Call<AndroidJavaObject>("getPackageManager");
                    using var info = pm.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 0);
                    _myCode = info.Get<int>("versionCode");
                }
                catch (Exception e) { BSPerf.Log("UPDATE versionCode not read: " + e.Message); }
#endif
                return _myCode;
            }
        }

        /// "1.0.9" before "1.0.10"; missing parts count as 0, anything but digits in a part is left out.
        public static int Compare(string a, string b)
        {
            var x = (a ?? "").Split('.');
            var y = (b ?? "").Split('.');
            for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++)
            {
                int p = i < x.Length ? Part(x[i]) : 0, q = i < y.Length ? Part(y[i]) : 0;
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        static int Part(string s)
        {
            int n = 0;
            foreach (char c in s)
            {
                if (c < '0' || c > '9') break;
                n = n * 10 + (c - '0');
                if (n > 100_000_000) break;
            }
            return n;
        }
    }

    public partial class BSBackend
    {
        static readonly TimeSpan VersionAgain = TimeSpan.FromMinutes(10);
        DateTime _versionAt;

        /// Which version the store has, at the start and on coming back to the game after ten minutes.
        IEnumerator AskVersion()
        {
            _versionAt = DateTime.UtcNow;
            string json = null;
            yield return Send("GET", "/config/version/" + (Application.platform == RuntimePlatform.Android ? "android" : "ios"), null, null, (code, text) => { if (code == 200) json = text; });
            BSAppUpdate.Told(json);
        }

        void AskVersionAgain()
        {
            if (DateTime.UtcNow - _versionAt >= VersionAgain) StartCoroutine(AskVersion());
        }
    }
}
