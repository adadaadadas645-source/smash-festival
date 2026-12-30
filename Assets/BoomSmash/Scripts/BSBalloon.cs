using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// Captain's Balloon: a three-day event. Every level won lifts the balloon a step up the lighthouse; a level given up
    /// drops it to the last chest it reached. Each stop has a chest, opened once. When the three days are over, a prize
    /// reached and not taken yet is given on the home page; then the new balloon stands on the ground, all its chests closed.
    public static class BSBalloon
    {
        public static readonly int[] Stops =
        {
            3, 6, 10, 15, 21, 28, 35, 42, 50, 58, 66, 74, 82, 91, 100,
            110, 120, 130, 140, 150, 160, 170, 180, 190, 200,
            210, 220, 230, 240, 250, 260, 270, 280, 290, 300
        };
        /// Coins of each chest. The first chests stay about as they were (10 to 15 coins a level won); from there they climb
        /// gently to about 40 to 70 a level, as a level itself brings 25 to 100. They used to reach 200 a level (23,090 in all,
        /// now 11,095): coins piled up, "Continue?" (800) was always paid and the levels' balls went down for it.
        static readonly int[] Prizes =
        {
            30, 35, 45, 55, 65, 75, 90, 100, 110, 125, 140, 155, 170, 190, 240,
            260, 280, 300, 320, 340, 360, 380, 400, 420, 450,
            470, 490, 510, 530, 550, 580, 610, 640, 680, 900
        };
        public static int Last => Stops[Stops.Length - 1];
        const int Days = 3;
        const string IdKey = "bs_balloon_id", StepKey = "bs_balloon_step", ShownKey = "bs_balloon_shown", OpenedKey = "bs_balloon_opened", IntroKey = "bs_balloon_intro", NextKey = "bs_balloon_next", FreshKey = "bs_balloon_new";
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
            // A chest reached but not opened yet (the app was closed at Claim): it is given first, then the new balloon begins.
            int opened = PlayerPrefs.GetInt(OpenedKey, 0);
            if (opened < Stops.Length && Stops[opened] <= PlayerPrefs.GetInt(StepKey, 0)) return;
            PlayerPrefs.SetInt(FreshKey, PlayerPrefs.HasKey(IdKey) ? 1 : 0);
            PlayerPrefs.SetInt(ShownKey, 0);
            PlayerPrefs.SetInt(IdKey, now);
            PlayerPrefs.SetInt(StepKey, PlayerPrefs.GetInt(NextKey, 0));
            PlayerPrefs.SetInt(NextKey, 0);
            PlayerPrefs.SetInt(OpenedKey, 0);
            PlayerPrefs.Save();
        }

        /// The three days are over, but a chest of them still waits to be opened.
        public static bool Over { get { Roll(); return PlayerPrefs.GetInt(IdKey, -1) != Now; } }

        /// A new balloon stands ready and the player has not been shown it yet.
        public static bool Fresh { get { Roll(); return PlayerPrefs.GetInt(FreshKey, 0) == 1; } }
        public static void MarkFresh() => PlayerPrefs.SetInt(FreshKey, 0);

        public static void Won()
        {
            // Won after the end: it belongs to the new balloon.
            if (Over) PlayerPrefs.SetInt(NextKey, PlayerPrefs.GetInt(NextKey, 0) + 1);
            else PlayerPrefs.SetInt(StepKey, Mathf.Min(Step + 1, Last));
        }

        /// It came down and the player has not seen that yet.
        public static bool FallWaits => Shown > Step;

        /// Its page will show it from where it was, also when that was not seen yet.
        public static void Lost()
        {
            if (Over)
            {
                int next = 0;
                foreach (int s in Stops) if (s <= PlayerPrefs.GetInt(NextKey, 0)) next = s;
                PlayerPrefs.SetInt(NextKey, next);
                return;
            }
            int was = Step, floor = Floor;
            if (was <= floor) return;
            PlayerPrefs.SetInt(ShownKey, was);
            PlayerPrefs.SetInt(StepKey, floor);
        }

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

        /// A chest with a rocket in it gives no coins: the rocket, with a heart (the user's wish).
        public static int CoinsOf(int chest) => PowersOf(chest).Exists(p => p.power == BSPower.Rocket) ? 0 : BSEconomy.Balloon(chest, Prizes[chest]);
        public static int LivesOf(int chest) => 1;

        /// One power in the third, the seventh, the eleventh... chest (every fourth; it was every third): each time another one.
        /// The last chest has two kinds.
        static readonly (BSPower power, int n)[] Powers =
        {
            (BSPower.Wand, 1), (BSPower.Rocket, 1), (BSPower.Giant, 1), (BSPower.Unlimited, 1),
        };

        public static List<(BSPower power, int n)> PowersOf(int chest)
        {
            var list = new List<(BSPower power, int n)>();
            if (Stops[chest] == 10) list.Add((BSPower.Rocket, 1));   // the 10th step: one rocket alone
            else if (chest == Stops.Length - 1)
            {
                list.Add((BSPower.Giant, 1));
                list.Add((BSPower.Unlimited, 1));
            }
            else if (chest % 4 == 2) list.Add(Powers[(chest / 4) % Powers.Length]);
            // One the player has not opened yet would be of no use: rockets instead.
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (BSPowers.Open(list[i].power)) continue;
                int n = list[i].n, rockets = list.FindIndex(p => p.power == BSPower.Rocket);
                if (rockets < 0) list[i] = (BSPower.Rocket, n);
                else
                {
                    list[rockets] = (BSPower.Rocket, list[rockets].n + n);
                    list.RemoveAt(i);
                }
            }
            return list;
        }

        /// Marks the waiting chest opened and returns it; -1 when none waits.
        public static int Open()
        {
            int due = Due;
            if (due >= 0) PlayerPrefs.SetInt(OpenedKey, due + 1);
            return due;
        }
    }
}
