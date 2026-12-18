using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// The Duck Race: 48 hours, groups of fifty, the same clock for everyone. A level won brings one duck, two when it is
    /// hard, three when super hard, and one more when it was won at the first try. The server keeps the race
    /// (BSBackend.Race); here are its clock, its prizes and the ducks just won.
    public static class BSDuckRace
    {
        public const int Racers = 50, FirstTryBonus = 1;
        const double Hours = 48;
        const string IdKey = "bs_duck_race", DucksKey = "bs_duck_mine";
        static readonly DateTime First = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        static int Now => (int)Math.Floor((DateTime.UtcNow - First).TotalHours / Hours);
        public static string Id => Now.ToString();
        public static TimeSpan Left => First.AddHours((Now + 1) * Hours) - DateTime.UtcNow;

        public static int DucksOf(int difficulty) => 1 + Mathf.Clamp(difficulty, 0, 2);

        /// Coins and nothing else. The same table as the server's (rules.ts): the list shows it.
        public static BSBackend.Prize PrizeOf(int place) =>
            place < 1 || place > 10 ? null
            : place == 1 ? new BSBackend.Prize { coins = 2000 }
            : place == 2 ? new BSBackend.Prize { coins = 1000 }
            : place == 3 ? new BSBackend.Prize { coins = 500 }
            : new BSBackend.Prize { coins = 100 };

        static int Mine => PlayerPrefs.GetInt(IdKey, -1) == Now ? PlayerPrefs.GetInt(DucksKey, 0) : 0;

        /// Returns the ducks this win brought.
        public static int Won(int difficulty, bool firstTry)
        {
            int ducks = DucksOf(difficulty) + (firstTry ? FirstTryBonus : 0);
            PlayerPrefs.SetInt(DucksKey, Mine + ducks);
            PlayerPrefs.SetInt(IdKey, Now);
            return ducks;
        }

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
