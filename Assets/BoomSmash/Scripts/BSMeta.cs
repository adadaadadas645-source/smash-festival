using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace BoomSmash
{
    /// Meta's SDK (Plugins/iOS/BSMeta.m, Plugins/Android/BSMeta.androidlib), only to measure our own ads on Facebook and Instagram:
    /// the install, each opening of the game, a purchase our server has checked, and a few levels reached. Its own automatic
    /// events are off, so that a purchase is never counted twice. It starts once the terms are accepted and, where the law asks
    /// for it, only with the player's yes (BSConsent),
    /// never in the editor, on the simulator or in a build put on a phone by hand, and not at all while the two ids are empty.
    public static class BSMeta
    {
        // From developers.facebook.com, the game's app: Settings > Basic (App ID) and Settings > Advanced (Client token).
        // Never the App Secret: that one must not be in the game.
        public const string AppId = "2380785579405620";
        public const string ClientToken = "d3110d598a06fde3050604be43e89cbd";

        public static bool Ready => AppId.Length > 0 && ClientToken.Length > 0;

        /// The levels told to Meta when they are passed for the first time.
        static readonly int[] Levels = { 5, 10, 20, 36, 50, 78, 100, 150, 200, 300, 500, 1000 };

        static bool _begun;

        public static void Begin()
        {
            if (_begun || !Ready || BSAds.Test) return;
            _begun = true;
            Safely(() => BSMetaStart(AppId, ClientToken));
        }

        /// The player has said no, or taken a yes back: nothing more is told.
        public static void End()
        {
            if (!_begun) return;
            _begun = false;
            Safely(() => BSMetaStop());
        }

        public static void LevelWon(int level)
        {
            if (_begun && Array.IndexOf(Levels, level) >= 0) Safely(() => BSMetaLevel(level.ToString()));
        }

        /// In the money the player paid with (ISO code), as the store told it.
        public static void Bought(string id, decimal price, string currency)
        {
            if (_begun && price > 0 && !string.IsNullOrEmpty(currency)) Safely(() => BSMetaPurchase((double)price, currency, id));
        }

        /// Measuring must never stand in the way of the game, least of all of a purchase.
        static void Safely(Action tell)
        {
            try { tell(); }
            catch (Exception e) { Debug.LogWarning($"META {e.Message}"); }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BSMetaStart(string appId, string clientToken);
        [DllImport("__Internal")] static extern void BSMetaStop();
        [DllImport("__Internal")] static extern void BSMetaLevel(string level);
        [DllImport("__Internal")] static extern void BSMetaPurchase(double price, string currency, string id);
#elif UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaClass _java;

        static void BSMetaStart(string appId, string clientToken)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            _java = new AndroidJavaClass("com.blocks.boom.meta.BSMeta");
            _java.CallStatic("start", activity, appId, clientToken);
        }

        static void BSMetaStop() => _java?.CallStatic("stop");
        static void BSMetaLevel(string level) => _java?.CallStatic("level", level);
        static void BSMetaPurchase(double price, string currency, string id) => _java?.CallStatic("purchase", price, currency, id);
#else
        static void BSMetaStart(string appId, string clientToken) { }
        static void BSMetaStop() { }
        static void BSMetaLevel(string level) { }
        static void BSMetaPurchase(double price, string currency, string id) { }
#endif
    }
}
