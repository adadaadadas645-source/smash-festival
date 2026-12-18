using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// The Duck Race: a three-day event. Each level won brings ducks times the multiplier, which grows with every win in
    /// a row and falls back to x1 when a level is given up. The player's ducks are real; the rivals are SAMPLES until a
    /// server is connected: replace Board with its answer.
    public static class BSDuckRace
    {
        public static readonly int[] Steps = { 1, 5, 10, 25, 100 };
        public const int Racers = 20, Days = 3;
        const string IdKey = "bs_duck_id", DucksKey = "bs_duck_ducks", StepKey = "bs_duck_step", PlaceKey = "bs_duck_place", EndIdKey = "bs_duck_end_id", EndDucksKey = "bs_duck_end_ducks";
        static readonly DateTime First = new DateTime(2026, 1, 1);

        static int Now => (int)Math.Floor((DateTime.Now - First).TotalDays / Days);
        static DateTime StartOf(int id) => First.AddDays(id * (double)Days);
        public static TimeSpan Left => StartOf(Now + 1) - DateTime.Now;

        public static int Ducks { get { Roll(); return PlayerPrefs.GetInt(DucksKey, 0); } }
        public static int Step { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(StepKey, 0), 0, Steps.Length - 1); } }
        public static int Multiplier => Steps[Step];

        /// The place the last race ended in while its results wait to be seen (and its prize, if any, taken); 0 when none do.
        public static int PrizePlace { get { Roll(); return PlayerPrefs.GetInt(PlaceKey, 0); } }

        public static int PrizeOf(int place) => place == 1 ? 2000 : place == 2 ? 1000 : place == 3 ? 500 : place <= 10 ? 100 : 0;

        /// When a race is over, the player's place is kept for its prize and a new race starts from zero.
        static void Roll()
        {
            int now = Now, id = PlayerPrefs.GetInt(IdKey, -1);
            if (id == now) return;
            int ducks = PlayerPrefs.GetInt(DucksKey, 0);
            if (id >= 0 && ducks > 0)
            {
                var me = new BSRankEntry { Name = "", Score = ducks, IsMe = true };
                int place = Race(id, 1f, me).IndexOf(me) + 1;
                PlayerPrefs.SetInt(PlaceKey, place);
                PlayerPrefs.SetInt(EndIdKey, id);
                PlayerPrefs.SetInt(EndDucksKey, ducks);
            }
            PlayerPrefs.SetInt(IdKey, now);
            PlayerPrefs.SetInt(DucksKey, 0);
            PlayerPrefs.SetInt(StepKey, 0);
            PlayerPrefs.Save();
        }

        /// Returns the ducks this win brought.
        public static int Won()
        {
            int ducks = Multiplier;
            PlayerPrefs.SetInt(DucksKey, Ducks + ducks);
            PlayerPrefs.SetInt(StepKey, Mathf.Min(Step + 1, Steps.Length - 1));
            return ducks;
        }

        public static void Lost()
        {
            Roll();
            PlayerPrefs.SetInt(StepKey, 0);
        }

        public static int TakePrize()
        {
            int coins = PrizeOf(PrizePlace);
            if (PrizePlace == 0) return 0;
            PlayerPrefs.DeleteKey(PlaceKey);
            PlayerPrefs.Save();
            return coins;
        }

        /// The race that ended, as it finished.
        public static List<BSRankEntry> FinalBoard(BSRankEntry me)
        {
            me.Score = PlayerPrefs.GetInt(EndDucksKey, 0);
            return Race(PlayerPrefs.GetInt(EndIdKey, 0), 1f, me);
        }

        public static List<BSRankEntry> Board(BSRankEntry me)
        {
            me.Score = Ducks;
            return Race(Now, Mathf.Clamp01((float)((DateTime.Now - StartOf(Now)).TotalDays / Days)), me);
        }

        /// The rivals gather their ducks little by little through the race.
        static List<BSRankEntry> Race(int id, float gone, BSRankEntry me)
        {
            var r = new System.Random(id * 7919 + 17);
            var used = new HashSet<string>();
            var list = new List<BSRankEntry> { me };
            float score = 3600 + r.Next(1800);
            while (list.Count < Racers)
            {
                string n = BSRankData.World[r.Next(BSRankData.World.Length)] + (r.Next(3) == 0 ? "" : r.Next(1, 99).ToString("00"));
                if (!used.Add(n)) continue;
                list.Add(new BSRankEntry { Name = n, Avatar = BSRankData.Avatars[r.Next(BSRankData.Avatars.Length)], Score = Mathf.FloorToInt(score * gone) });
                score *= 0.72f + (float)r.NextDouble() * 0.16f;
            }
            list.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.IsMe ? -1 : b.IsMe ? 1 : string.CompareOrdinal(a.Name, b.Name));
            return list;
        }
    }
}
