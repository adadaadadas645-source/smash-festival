using System;
using UnityEngine;

namespace BoomSmash
{
    /// Captain's Balloon: a three-day event. Every level won lifts the balloon a step up the lighthouse; a level given up
    /// drops it to the last chest it reached. Each stop has a chest, opened once. A new event starts from the ground.
    public static class BSBalloon
    {
        public static readonly int[] Stops = { 3, 6, 10, 15, 21, 28, 35, 42, 50, 58, 66, 74, 82, 91, 100 };
        static readonly int[] Prizes = { 50, 75, 100, 150, 200, 250, 300, 350, 400, 500, 600, 700, 800, 900, 1000 };
        public static int Last => Stops[Stops.Length - 1];
        const int Days = 3;
        const string IdKey = "bs_balloon_id", StepKey = "bs_balloon_step", ShownKey = "bs_balloon_shown", OpenedKey = "bs_balloon_opened", IntroKey = "bs_balloon_intro";
        static readonly DateTime First = new DateTime(2026, 1, 1);

        static int Now => (int)Math.Floor((DateTime.Now - First).TotalDays / Days);
        public static TimeSpan Left => First.AddDays((Now + 1) * (double)Days) - DateTime.Now;

        public static int Step { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(StepKey, 0), 0, Last); } }
        /// The step the page last showed: it moves from there to Step when it opens.
        public static int Shown { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(ShownKey, 0), 0, Last); } }
        /// How many chests were opened: always the lowest ones, as a stop reached is never lost.
        public static int Opened { get { Roll(); return Mathf.Clamp(PlayerPrefs.GetInt(OpenedKey, 0), 0, Stops.Length); } }
        public static bool IntroSeen => PlayerPrefs.GetInt(IntroKey, 0) == 1;

        /// The last stop reached, where a loss leaves the balloon.
        public static int Floor
        {
            get
            {
                int step = Step, floor = 0;
                foreach (int s in Stops) if (s <= step) floor = s;
                return floor;
            }
        }

        public static int NextStop
        {
            get
            {
                int step = Step;
                foreach (int s in Stops) if (s > step) return s;
                return -1;
            }
        }

        /// The chest waiting to be opened, or -1.
        public static int Due => Opened < Stops.Length && Stops[Opened] <= Step ? Opened : -1;

        static void Roll()
        {
            int now = Now;
            if (PlayerPrefs.GetInt(IdKey, -1) == now) return;
            PlayerPrefs.SetInt(IdKey, now);
            PlayerPrefs.SetInt(StepKey, 0);
            PlayerPrefs.SetInt(ShownKey, 0);
            PlayerPrefs.SetInt(OpenedKey, 0);
            PlayerPrefs.Save();
        }

        public static void Won() => PlayerPrefs.SetInt(StepKey, Mathf.Min(Step + 1, Last));
        public static void Lost() => PlayerPrefs.SetInt(StepKey, Floor);

        public static void MarkShown()
        {
            PlayerPrefs.SetInt(ShownKey, Step);
            PlayerPrefs.Save();
        }

        public static void MarkIntro()
        {
            PlayerPrefs.SetInt(IntroKey, 1);
            PlayerPrefs.Save();
        }

        public static int CoinsOf(int chest) => Prizes[chest];
        public static int LivesOf(int chest) => 1;
        public static int RocketsOf(int chest) => chest == Stops.Length - 1 ? 5 : chest % 2 == 1 ? 1 + chest / 5 : 0;

        /// Marks the waiting chest opened and returns it; -1 when none waits.
        public static int Open()
        {
            int due = Due;
            if (due >= 0) PlayerPrefs.SetInt(OpenedKey, due + 1);
            return due;
        }
    }
}
