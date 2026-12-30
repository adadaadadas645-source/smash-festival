using System;
using UnityEngine;

namespace BoomSmash
{
    /// Who decides how many balls a level starts with, as our server says (GET /config/levels, Firestore
    /// smash_festival_config/levels and smash_festival_level_balls). mechanism true (the default, and until the server has
    /// answered once): the game deals each player by how they play (BSGameManager.DealBalls), as always. mechanism false:
    /// every player gets the balls written for the level (past 1000 the old level's own, as its file comes round again), the
    /// same for all; the measure neither changes them nor learns from them (LevelEnd.fixed). A level with nothing written is
    /// dealt by the measure. retryBonus: a level just lost with many pieces standing gives a few balls more next try.
    public static class BSLevelBalls
    {
        [Serializable] class Answer { public bool mechanism = true, retryBonus = true; public int[] balls; }

        const string KeptKey = "bs_level_balls", LostLevelKey = "bs_lost_level", LostLeftKey = "bs_lost_left", LostAimKey = "bs_lost_aim";
        /// The retry's balls: one for about four pieces left standing, from BonusFrom pieces on, at most BonusMax (20 left: 5 more).
        static int BonusFrom => BSEconomy.B.bonusFrom;
        static int BonusPer => BSEconomy.B.bonusPer;
        static int BonusMax => BSEconomy.B.bonusMax;
        /// Only for a level really tried: of its shots at least AimFull met the table for all of them, at least AimHalf for half;
        /// fewer (balls fired away to the sides on purpose) and no balls more at all.
        static float AimFull => BSEconomy.B.aimFull;
        static float AimHalf => BSEconomy.B.aimHalf;

        static Answer _a;

        static Answer Now
        {
            get
            {
                if (_a != null) return _a;
                string kept = PlayerPrefs.GetString(KeptKey, "");
                try { _a = kept.Length > 0 ? JsonUtility.FromJson<Answer>(kept) : null; }
                catch (ArgumentException) { }
                return _a ??= new Answer();
            }
        }

        /// What the server said (null: not reached, the last answer stays).
        public static void Told(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            Answer a = null;
            try { a = JsonUtility.FromJson<Answer>(json); }
            catch (ArgumentException) { }
            if (a == null) return;
            PlayerPrefs.SetString(KeptKey, json);
            _a = a;
            int written = 0;
            if (a.balls != null) foreach (int b in a.balls) if (b > 0) written++;
            BSPerf.Log($"LEVEL BALLS mechanism {a.mechanism}, retry bonus {a.retryBonus}, levels written {written}");
        }

        public static bool Mechanism => Now.mechanism;

        /// The balls written for this level while the mechanism is off; 0: dealt by the measure.
        public static int Written(int level)
        {
            var a = Now;
            if (a.mechanism || a.balls == null) return 0;
            int map = BSLevelLoader.MapLevelNumber(level);
            return map >= 1 && map <= a.balls.Length ? Mathf.Clamp(a.balls[map - 1], 0, 200) : 0;
        }

        /// The level was lost, out of balls, with this many pieces standing; of its shots, so many met the table.
        public static void Lost(int level, int left, int shots, int hits)
        {
            float aim = shots > 0 ? Mathf.Clamp01(hits / (float)shots) : 1f;
            PlayerPrefs.SetInt(LostLevelKey, level);
            PlayerPrefs.SetInt(LostLeftKey, Mathf.Max(0, left));
            PlayerPrefs.SetFloat(LostAimKey, aim);
            PlayerPrefs.Save();
            BSPerf.Log($"RETRY level {level} lost: {left} pieces left, {hits}/{shots} shots met the table, next try +{Bonus(level)}");
        }

        /// The level was won: no balls more owed.
        public static void Won()
        {
            PlayerPrefs.DeleteKey(LostLevelKey);
            PlayerPrefs.DeleteKey(LostLeftKey);
            PlayerPrefs.DeleteKey(LostAimKey);
        }

        /// Balls more on this try of a level just lost with many pieces left (both with the mechanism and without).
        public static int Bonus(int level)
        {
            if (!Now.retryBonus || PlayerPrefs.GetInt(LostLevelKey, 0) != level) return 0;
            int left = PlayerPrefs.GetInt(LostLeftKey, 0);
            float aim = PlayerPrefs.GetFloat(LostAimKey, 1f);
            if (left < BonusFrom || aim < AimHalf) return 0;
            int full = Mathf.Min(BonusMax, Mathf.RoundToInt(left / (float)BonusPer));
            return aim >= AimFull ? full : full / 2;
        }
    }
}
