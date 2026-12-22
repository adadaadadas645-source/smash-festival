using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// The Duck Race: 48 hours, groups of fifty, the same clock for everyone. A level won brings one duck, two when it is
    /// hard, three when super hard, times the multiplier of that moment and nothing more. The multiplier goes up a step with every
    /// level won and back to x1 when one is lost; a new race begins with no ducks and at x1. The server keeps the race
    /// (BSBackend.Race); here are its clock, its prizes and the ducks just won.
    public static class BSDuckRace
    {
        public const int Racers = 50;
        const double Hours = 48;
        /// The same steps as the server's (rules.ts).
        public static readonly int[] Multipliers = { 1, 10, 50, 100 };
        const string IdKey = "bs_duck_race", HeldKey = "bs_duck_held", DucksKey = "bs_duck_mine", StepKey = "bs_duck_step", UnseenKey = "bs_duck_unseen", LostKey = "bs_duck_lost";
        static readonly DateTime First = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        static int Now => (int)Math.Floor((DateTime.UtcNow - First).TotalHours / Hours);
        public static string Id => Now.ToString();
        public static TimeSpan Left => First.AddHours((Now + 1) * Hours) - DateTime.UtcNow;

        /// The race opens at this level (as on our server, rules.ts DUCK_FROM): locked on the home page till then, no ducks.
        public const int OpensAt = 36;
        public static bool Open => Mathf.Max(1, PlayerPrefs.GetInt("bs_level", 1)) >= OpensAt;

        public static int DucksOf(int difficulty) => 1 + Mathf.Clamp(difficulty, 0, 2);

        /// Coins and nothing else. The same table as the server's (rules.ts), by the coins held when this race was joined
        /// (BSPrizeScale; not joined yet: those of now): the list shows it.
        public static BSBackend.Prize PrizeOf(int place) =>
            place < 1 || place > 10 ? null
            : new BSBackend.Prize { coins = BSPrizeScale.Scale(place == 1 ? 2000 : place == 2 ? 1000 : place == 3 ? 500 : 100, Held) };

        /// The coins held when this race was joined (its first level won), or those of now.
        static int Held => Joined ? PlayerPrefs.GetInt(HeldKey, BSPrizeScale.CoinsNow) : BSPrizeScale.CoinsNow;

        /// Something was won in the race of now: what is kept of an earlier one does not count any more.
        static bool Joined => PlayerPrefs.GetInt(IdKey, -1) == Now;
        static int Mine => Joined ? PlayerPrefs.GetInt(DucksKey, 0) : 0;

        /// The step of the multiplier the next level won is counted with.
        public static int Step => Joined ? Mathf.Clamp(PlayerPrefs.GetInt(StepKey, 0), 0, Multipliers.Length - 1) : 0;
        public static int Multiplier => Multipliers[Step];

        public static void Lost()
        {
            if (Step > 0) PlayerPrefs.SetInt(LostKey, Step);
            PlayerPrefs.SetInt(StepKey, 0);
        }

        /// The step the multiplier fell from and the player has not seen it fall yet; 0: none. Kept, so that it is still shown
        /// when the app was closed in between.
        public static int LostFrom => Joined ? Mathf.Clamp(PlayerPrefs.GetInt(LostKey, 0), 0, Multipliers.Length - 1) : 0;
        public static void LossSeen()
        {
            PlayerPrefs.SetInt(LostKey, 0);
            PlayerPrefs.Save();
        }

        /// Returns the ducks this win brought. A level not won at the first try was lost before: it counts x1.
        /// `step`: the multiplier's step it was counted with.
        public static int Won(int difficulty, bool firstTry, out int step)
        {
            step = 0;
            if (!Open) return 0;
            if (!firstTry) Lost();
            step = Step;
            int ducks = DucksOf(difficulty) * Multiplier;
            PlayerPrefs.SetInt(LostKey, 0);
            PlayerPrefs.SetInt(StepKey, Mathf.Min(Step + 1, Multipliers.Length - 1));
            if (!Joined) PlayerPrefs.SetInt(HeldKey, BSPrizeScale.CoinsNow);
            PlayerPrefs.SetInt(DucksKey, Mine + ducks);
            PlayerPrefs.SetInt(IdKey, Now);
            PlayerPrefs.SetInt(UnseenKey, PlayerPrefs.GetInt(UnseenKey, 0) + ducks);
            return ducks;
        }

        /// The ducks won since the player last saw the race's list, and that it was seen.
        public static int Unseen => Mathf.Min(PlayerPrefs.GetInt(UnseenKey, 0), Mine);
        public static void Seen() => PlayerPrefs.SetInt(UnseenKey, 0);

        /// The race as last heard, with the ducks won since; null when nothing was heard of this race.
        /// `less`: as it was that many of the player's ducks ago.
        public static List<BSBackend.Row> Board(int less = 0)
        {
            var race = BSBackend.Race;
            if (race?.rows == null || race.rows.Length == 0 || race.race != Id) return null;
            var list = new List<BSBackend.Row>();
            foreach (var r in race.rows) list.Add(new BSBackend.Row { rank = r.rank, points = r.points, name = r.name, avatar = r.avatar, me = r.me });
            int at = list.FindIndex(r => r.me);
            if (at < 0) return list;
            var me = list[at];
            int points = Mathf.Max(0, Mathf.Max(Mine, me.points) - less);
            if (points == me.points) return list;
            me.points = points;
            list.RemoveAt(at);
            int to = points == 0 ? -1 : list.FindIndex(r => r.points < points);
            list.Insert(to < 0 ? list.Count : to, me);
            for (int i = 0; i < list.Count; i++) list[i].rank = i + 1;
            return list;
        }
    }
}
