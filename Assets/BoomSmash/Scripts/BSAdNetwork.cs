using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BoomSmash
{
    /// Unity LevelPlay (Plugins/iOS/BSAds.mm, Plugins/Android/BSAds.androidlib) and the three ad units each kind of ad has: "high" (only with a price floor, when the
    /// server says so), "normal", and "fallback", asked for three seconds later when neither of the others has come.
    /// The first of them that is ready is shown: high, normal, fallback. Its settings come from our server (BSBackend.AskAds).
    public class BSAdNetwork : MonoBehaviour
    {
        [Serializable] public class Units { public string normal, high, fallback; }

        [Serializable]
        public class Settings
        {
            public bool enabled, highFloor;
            public string appKey;
            public Units interstitial, rewarded;
            public int interFrequency = 120, interFromLevel = 20, continueBalls = 3;
            public bool interOnEveryTry, continueVideo = true, moreLivesVideo = true, shopVideos;
            /// When an ad between levels may come (our server's /admin/ads scenarios): after a level won, lost, left in the
            /// middle; one in every interEvery of those moments; none in the first interGraceSeconds of a launch.
            public bool interOnWin = true, interOnLose = true, interOnQuit = true;
            public int interEvery = 1, interGraceSeconds;
            public string interScenario = "standart";
            // The offers (BSCampaign, the Remove Ads card after the day's ads, the shop's badges, the first offer under
            // "Continue?"): sent with the ads' settings, so they too change without a new version.
            public bool campaignOn = true, noAdsAsk = true, failPick = true;
            public int campaignFromLevel = 10, campaignHours = 24, campaignFirstHours = 48, campaignGapHours = 18, campaignEveryWins = 8;
            public int noAdsAskAfter = 2;
            /// The shop's bundles a campaign takes in turn (empty: BSCampaign's own order), and those marked "Most Popular".
            public string[] campaignPacks, popular;
            public bool Ready => enabled && !string.IsNullOrEmpty(appKey);
        }

        class Slot
        {
            public string Id;
            public bool Interstitial, Fallback, Asked, Loaded;
            public float AskAt;
            public int Fails;
        }

        const float FallbackAfter = 3f;
        static BSAdNetwork _it;
        static readonly ConcurrentQueue<(string ev, string unit, string detail)> Heard = new ConcurrentQueue<(string, string, string)>();
        readonly List<Slot> _slots = new List<Slot>(); // in the order they are shown
        bool _started, _earned;
        Slot _showing;
        Action<bool> _done;
        float _shownAt;

        public static bool Busy => _it != null && _it._showing != null;

        public static void Begin(Settings s)
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            if (_it != null || !s.Ready) return;
            var go = new GameObject("Ads");
            DontDestroyOnLoad(go);
            _it = go.AddComponent<BSAdNetwork>();
            foreach (bool inter in new[] { true, false })
            {
                var u = (inter ? s.interstitial : s.rewarded) ?? new Units();
                if (s.highFloor) _it.Add(u.high, inter, false);
                _it.Add(u.normal, inter, false);
                _it.Add(u.fallback, inter, true);
            }
            BSAdsInit(OnHeard, s.appKey);
#endif
        }

        /// Where the law asks for a consent form: whether ads may be made personal (BSConsent), before the start or later.
        public static void Consent(bool personal)
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            BSAdsConsent(personal);
#endif
        }

        void Add(string id, bool inter, bool fallback)
        {
            if (!string.IsNullOrEmpty(id)) _slots.Add(new Slot { Id = id, Interstitial = inter, Fallback = fallback, AskAt = Time.realtimeSinceStartup });
        }

        static Slot Best(bool inter)
        {
            if (_it == null || !_it._started) return null;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            foreach (var s in _it._slots) if (s.Interstitial == inter && s.Loaded && BSAdsReady(s.Id)) return s;
#endif
            return null;
        }

        public static bool Has(bool inter) => Best(inter) != null;

        /// Shows the best one there is. `done` hears whether it was seen (a rewarded one: to its reward).
        public static void Show(bool inter, Action<bool> done)
        {
            var s = Best(inter);
            if (s == null || Busy) { done(false); return; }
            _it._showing = s;
            _it._done = done;
            _it._earned = false;
            _it._shownAt = -1f;
            _it._waitFrom = Time.realtimeSinceStartup;
            s.Loaded = false;
            AudioListener.pause = true;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            BSAdsShow(s.Id, inter);
#endif
        }

        float _waitFrom;

        void Update()
        {
            while (Heard.TryDequeue(out var e)) Take(e.ev, e.unit, e.detail);
            float now = Time.realtimeSinceStartup;
            // Should it never come up, the game is not kept waiting.
            if (_showing != null && _shownAt < 0f && now - _waitFrom > 6f) End(false);
            if (!_started || _showing != null) return;
            foreach (var s in _slots)
            {
                if (s.Loaded || s.Asked || now < s.AskAt) continue;
                if (s.Fallback && Best(s.Interstitial) != null) continue; // one is there: the spare is not needed
                s.Asked = true;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
                BSAdsLoad(s.Id, s.Interstitial);
#endif
            }
        }

        void Take(string ev, string unit, string detail)
        {
            BSPerf.Log($"ADS {ev} {unit} {detail}");
            float now = Time.realtimeSinceStartup;
            if (ev == "started")
            {
                _started = true;
                foreach (var s in _slots) s.AskAt = now + (s.Fallback ? FallbackAfter : 0f);
                return;
            }
            var slot = _slots.Find(s => s.Id == unit);
            if (slot == null) return;
            if (ev == "loaded") { slot.Asked = false; slot.Loaded = true; slot.Fails = 0; }
            else if (ev == "failed")
            {
                // Asked again later and later: 10 s, 20 s, 40 s ... five minutes at most.
                slot.Asked = slot.Loaded = false;
                slot.AskAt = now + Mathf.Min(300f, 10f * Mathf.Pow(2f, slot.Fails++));
            }
            else if (slot != _showing) return;
            else if (ev == "shown") _shownAt = now;
            else if (ev == "reward")
            {
                _earned = true;
                if (_closed) End(true);
            }
            else if (ev == "notshown") End(false);
            else if (ev == "closed")
            {
                if (slot.Interstitial || _earned) End(true);
                else { _closed = true; StartCoroutine(LateReward()); }
            }
        }

        bool _closed;

        /// Some networks tell of the reward a moment after the video has closed.
        System.Collections.IEnumerator LateReward()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            if (_closed) End(false);
        }

        void End(bool seen)
        {
            float now = Time.realtimeSinceStartup;
            if (_showing != null)
                foreach (var s in _slots)
                    if (s.Interstitial == _showing.Interstitial && !s.Loaded && !s.Asked) s.AskAt = now + (s.Fallback ? FallbackAfter : 0f);
            var done = _done;
            _showing = null;
            _done = null;
            _closed = false;
            AudioListener.pause = false;
            done?.Invoke(seen);
        }

#if UNITY_IOS && !UNITY_EDITOR
        delegate void Told(string ev, string unit, string detail);
        [DllImport("__Internal")] static extern void BSAdsInit(Told told, string appKey);
        [DllImport("__Internal")] static extern void BSAdsConsent(bool personal);
        [DllImport("__Internal")] static extern void BSAdsLoad(string unit, bool interstitial);
        [DllImport("__Internal")] static extern bool BSAdsReady(string unit);
        [DllImport("__Internal")] static extern void BSAdsShow(string unit, bool interstitial);

        [AOT.MonoPInvokeCallback(typeof(Told))]
        static void OnHeard(string ev, string unit, string detail) => Heard.Enqueue((ev, unit ?? "", detail ?? ""));
#elif UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaClass _java;

        /// Called on Android's UI thread, by name.
        sealed class Ear : AndroidJavaProxy
        {
            public Ear() : base("com.blocks.boom.ads.BSAds$Listener") { }
            [UnityEngine.Scripting.Preserve]
            public void onEvent(string ev, string unit, string detail) => OnHeard(ev, unit, detail);
        }

        static void OnHeard(string ev, string unit, string detail) => Heard.Enqueue((ev, unit ?? "", detail ?? ""));

        static void BSAdsInit(Action<string, string, string> told, string appKey)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _java = new AndroidJavaClass("com.blocks.boom.ads.BSAds");
                _java.CallStatic("init", activity, new Ear(), appKey);
            }
            catch (Exception e) { Debug.LogWarning($"ADS could not start: {e.Message}"); }
        }

        static void BSAdsConsent(bool personal)
        {
            try
            {
                using var ads = new AndroidJavaClass("com.blocks.boom.ads.BSAds");
                ads.CallStatic("consent", personal);
            }
            catch (Exception e) { Debug.LogWarning($"ADS consent not told: {e.Message}"); }
        }

        static void BSAdsLoad(string unit, bool interstitial) => _java?.CallStatic("load", unit, interstitial);
        static bool BSAdsReady(string unit) => _java != null && _java.CallStatic<bool>("ready", unit);
        static void BSAdsShow(string unit, bool interstitial) => _java?.CallStatic("show", unit, interstitial);
#endif
    }
}
