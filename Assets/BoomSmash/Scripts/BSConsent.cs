using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BoomSmash
{
    /// Google's consent form (UMP), as in Royal Smash: where the law asks for it (the EU, the UK, Switzerland) the player is asked
    /// once, before any ad and before Meta's SDK; elsewhere nothing is shown. The form itself is made on admob.com (Privacy &
    /// messaging) for the game's AdMob apps, whose ids are below; no AdMob ad is ever asked for.
    /// While an id is empty, or Google cannot be reached, a phone set to one of those countries counts as "no": its ads are not
    /// personal and Meta's SDK stays off.
    public class BSConsent : MonoBehaviour
    {
        /// admob.com > Apps > Smash Festival > App settings > App ID ("ca-app-pub-...~..."). iOS: Editor/BSIosAds.cs writes it into
        /// Info.plist. Android: the same id must stand in Plugins/Android/BSAds.androidlib/AndroidManifest.xml.
        public static readonly string AdMobIos = "ca-app-pub-6404138706630697~7844916440",
            AdMobAndroid = "ca-app-pub-6404138706630697~5330433740";

        // What the phone's side answers, in bits (BSConsent.mm, BSConsent.java).
        const int Showing = 1, Failed = 2, NotNeeded = 4, Answered = 8, Personal = 16, Measure = 32;
        const float LongestWait = 15f;

        static BSConsent _it;
        static Action _then;
        static bool _known;
        int _last;
        float _from, _next;

        // The simulator's build made to see the form (Design/Araclar/izin_testi.sh): the ads and Meta stay off there.
#if SF_CONSENT_TEST
        const bool FormTest = true;
#else
        const bool FormTest = false;
#endif

        /// After the terms are accepted, once a launch.
        public static void Begin()
        {
            if (_it != null || (BSAds.Test && !FormTest)) return;
            var go = new GameObject("Consent");
            DontDestroyOnLoad(go);
            _it = go.AddComponent<BSConsent>();
            _it._from = Time.realtimeSinceStartup;
            string id = Application.platform == RuntimePlatform.Android ? AdMobAndroid : AdMobIos;
            if (id.Length > 0) Safely(() => BSConsentAsk());
            else _it.Take(Failed);
        }

        /// `then` comes once the player's answer is known, or at once when it is.
        public static void Then(Action then)
        {
            if (_known) then();
            else _then += then;
        }

        /// "Privacy Choices" on the privacy page: only where the form applies.
        public static bool ChoicesShown
        {
            get
            {
                bool shown = false;
                if (_it != null) Safely(() => shown = BSConsentChoices());
                return shown;
            }
        }

        /// The form again; a changed answer counts at once.
        public static void Choices() => Safely(() => BSConsentAgain());

        void Update()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 0.25f;
            int now = 0;
            Safely(() => now = BSConsentState());
            if ((now & Showing) != 0) { _from = Time.realtimeSinceStartup; return; }
            if (now != 0) Take(now);
            // No word at all: the game's ads are not kept waiting. The answer still counts when it comes.
            else if (!_known && Time.realtimeSinceStartup - _from > LongestWait) Take(Failed);
        }

        void Take(int said)
        {
            if (said == _last) return;
            _last = said;
            bool asks = (said & Answered) != 0, personal = (said & Personal) != 0, measure = (said & Measure) != 0;
            if ((said & NotNeeded) != 0) measure = true;
            else if (!asks)
            {
                // Not known: by the country the phone is set to.
                Safely(() => asks = BSConsentRegion());
                measure = !asks;
            }
            BSPerf.Log($"CONSENT {said}: asks {asks} personal {personal} measure {measure}");
            if (asks) BSAdNetwork.Consent(personal);
            if (measure) BSMeta.Begin();
            else BSMeta.End();
            _known = true;
            var then = _then;
            _then = null;
            then?.Invoke();
        }

        static void Safely(Action what)
        {
            try { what(); }
            catch (Exception e) { Debug.LogWarning($"CONSENT {e.Message}"); }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BSConsentAsk();
        [DllImport("__Internal")] static extern int BSConsentState();
        [DllImport("__Internal")] static extern bool BSConsentRegion();
        [DllImport("__Internal")] static extern bool BSConsentChoices();
        [DllImport("__Internal")] static extern void BSConsentAgain();
#elif UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaClass _java;
        static AndroidJavaClass Java => _java ??= new AndroidJavaClass("com.blocks.boom.ads.BSConsent");

        static void BSConsentAsk()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            Java.CallStatic("ask", activity);
        }

        static int BSConsentState() => Java.CallStatic<int>("state");
        static bool BSConsentRegion() => Java.CallStatic<bool>("region");
        static bool BSConsentChoices() => Java.CallStatic<bool>("choices");
        static void BSConsentAgain() => Java.CallStatic("again");
#else
        static void BSConsentAsk() { }
        static int BSConsentState() => 0;
        static bool BSConsentRegion() => false;
        static bool BSConsentChoices() => false;
        static void BSConsentAgain() { }
#endif
    }
}
