using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public class BSRankEntry
    {
        public string Name;
        public string Avatar;
        public int Score;
        public bool IsMe;
    }

    /// Where the leaderboard gets its numbers. The player's own stars are real; every other name is a SAMPLE
    /// until a server is connected: replace Board and Champions with its answers.
    public static class BSRankData
    {
        public const int StarsPerLevel = 10;
        public const int BoardSize = 50;
        const string MonthKey = "bs_rank_month", BaseKey = "bs_rank_base";

        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        internal static readonly string[] Avatars = { "starfish", "seagull", "flamingo", "coconut", "beach_ball", "crab", "sandcastle", "lifebuoy" };
        static readonly string[] Turkish = { "Deniz", "Mertcan", "Elif", "Caner", "Ece", "Burak", "Ayşe", "Kerem", "Zeynep", "Emre", "Selin", "Ozan", "Derya", "Yiğit", "İrem", "Tuna", "Melis", "Kaan", "Nehir", "Barış" };
        internal static readonly string[] World = { "Mia", "Lucas", "Sofia", "Noah", "Yuki", "Emma", "Deniz", "Leo", "Chloe", "Mateo", "Hana", "Oscar", "Elif", "Nina", "Diego", "Ivy", "Marco", "Lena", "Sam", "Aria" };

        /// Stars won this month: ten for every level passed since the month began.
        public static int MyStars(int level)
        {
            int month = DateTime.Now.Year * 100 + DateTime.Now.Month;
            int seen = PlayerPrefs.GetInt(MonthKey, 0);
            if (seen != month)
            {
                PlayerPrefs.SetInt(MonthKey, month);
                PlayerPrefs.SetInt(BaseKey, seen == 0 ? 1 : level);
                PlayerPrefs.Save();
            }
            return Mathf.Max(0, level - PlayerPrefs.GetInt(BaseKey, 1)) * StarsPerLevel;
        }

        public static TimeSpan MonthLeft()
        {
            var now = DateTime.Now;
            return new DateTime(now.Year, now.Month, 1).AddMonths(1) - now;
        }

        public static string MonthName(int back)
        {
            var d = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-back);
            return Months[d.Month - 1] + " " + d.Year;
        }

        static List<BSRankEntry> Sample(bool turkey, int back, int count, int top)
        {
            var d = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddMonths(-back);
            var r = new System.Random(d.Year * 100 + d.Month + (turkey ? 7000000 : 0));
            var pool = turkey ? Turkish : World;
            var used = new HashSet<string>();
            var list = new List<BSRankEntry>();
            int score = top - r.Next(top / 12);
            while (list.Count < count)
            {
                string n = pool[r.Next(pool.Length)] + (r.Next(3) == 0 ? "" : r.Next(1, 99).ToString("00"));
                if (!used.Add(n)) continue;
                list.Add(new BSRankEntry { Name = n, Avatar = Avatars[r.Next(Avatars.Length)], Score = score });
                score -= r.Next(1, Mathf.Max(2, top / 70)) * StarsPerLevel / 10 + 1;
            }
            return list;
        }

        /// The month's best, the player among them when their stars reach that far.
        public static List<BSRankEntry> Board(bool turkey, BSRankEntry me)
        {
            var list = Sample(turkey, 0, BoardSize, turkey ? 7800 : 9600);
            list.Add(me);
            list.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.IsMe ? -1 : b.IsMe ? 1 : string.CompareOrdinal(a.Name, b.Name));
            list.RemoveAt(BoardSize);
            return list;
        }

        public static List<BSRankEntry> Champions(bool turkey, int back) => Sample(turkey, back, 3, turkey ? 15400 : 22300);
    }
}
