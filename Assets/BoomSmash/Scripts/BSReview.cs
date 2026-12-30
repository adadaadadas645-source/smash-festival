using System;
using System.Collections;
using UnityEngine;

namespace BoomSmash
{
    /// The store's own "Do you like Smash Festival?" card (StoreKit on iOS, Google Play's on Android), asked only at a happy
    /// moment: a level won on its first try that was hard, or that made a streak of three, from level FromLevel on, and never
    /// right after an ad between levels. It comes on the home page in a quiet moment: once the coins, ducks, balloon
    /// and every card that opens by itself are over and the page has stayed still for a moment. At most
    /// MaxAsks times, at least DaysBetween days and LevelsBetween levels apart. The stores keep their own limits on top
    /// (Apple: three times a year) and never say whether the player rated.
    public static class BSReview
    {
        public const int FromLevel = 15, MaxAsks = 3, DaysBetween = 30, LevelsBetween = 40;
        const string AsksKey = "bs_review_asks", DayKey = "bs_review_day", LevelKey = "bs_review_level";

        static bool _happy;
        /// This win will ask for a rating at its quiet moment (then nothing else is shown at that moment).
        public static bool Pending => _happy;

        static int Today => (int)(DateTime.UtcNow - new DateTime(2026, 1, 1)).TotalDays;

        static bool Due(int level)
        {
            int asks = PlayerPrefs.GetInt(AsksKey, 0);
            if (level < FromLevel || asks >= MaxAsks) return false;
            if (asks == 0) return true;
            return Today - PlayerPrefs.GetInt(DayKey, 0) >= DaysBetween && level - PlayerPrefs.GetInt(LevelKey, 0) >= LevelsBetween;
        }

        /// A level was just won (before the film): was it a happy win?
        public static void Won(int level, bool firstTry, int streak, int difficulty)
        {
            _happy = firstTry && (difficulty >= 1 || streak >= 3) && Due(level);
            if (_happy) BSPerf.Log($"REVIEW happy win at level {level} (difficulty {difficulty}, streak {streak})");
        }

        /// The home page must stay quiet this long before the card comes: longer than every card that opens by itself waits.
        const float QuietFor = 2.5f;
        /// After this long with the page never quiet (the balloon's climb, a race result, a prize...) the moment is let go.
        const float Longest = 45f;

        /// On the home page after that win: waits until everything that shows itself is over (coins, ducks, "+1"s, the
        /// balloon and its climb, race results, prizes, losses, the update card, an ad) and the page has stayed still for
        /// QuietFor, then asks. A player who starts the next level meanwhile is not asked.
        public static IEnumerator AskWhenCalm(BSGameManager gm, BSUIController ui, int level)
        {
            if (!_happy) yield break;
            _happy = false;
            if (BSAds.JustShown)
            {
                BSPerf.Log("REVIEW not asked: an ad was just shown");
                yield break;
            }
            yield return new WaitForSecondsRealtime(2.5f);
            float began = Time.realtimeSinceStartup, still = 0f;
            while (Time.realtimeSinceStartup - began < Longest)
            {
                if (gm == null || ui == null || gm.State != BSGameState.Menu)
                {
                    BSPerf.Log("REVIEW not asked: the player went on");
                    yield break;
                }
                still = ui.FreeForReview ? still + Time.unscaledDeltaTime : 0f;
                if (still >= QuietFor)
                {
                    Ask(level);
                    yield break;
                }
                yield return null;
            }
            BSPerf.Log("REVIEW not asked: the home page never went quiet");
        }

        static void Ask(int level)
        {
            PlayerPrefs.SetInt(AsksKey, PlayerPrefs.GetInt(AsksKey, 0) + 1);
            PlayerPrefs.SetInt(DayKey, Today);
            PlayerPrefs.SetInt(LevelKey, level);
            PlayerPrefs.Save();
            BSPerf.Log($"REVIEW asked at level {level}, time {PlayerPrefs.GetInt(AsksKey, 0)}");
#if UNITY_IOS && !UNITY_EDITOR
            UnityEngine.iOS.Device.RequestStoreReview();
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var review = new AndroidJavaClass("com.blocks.boom.review.BSReview");
                review.CallStatic("ask", activity);
            }
            catch (Exception e) { Debug.LogWarning($"REVIEW: {e.Message}"); }
#endif
        }
    }

    public partial class BSUIController
    {
        /// The home page, with nothing open on it, nothing moving or about to open by itself (the same test the update card
        /// waits for), and no update card on its way.
        public bool FreeForReview => HomeIsFree() && HomeQuiet() && !BSAppUpdate.Due;
    }
}
