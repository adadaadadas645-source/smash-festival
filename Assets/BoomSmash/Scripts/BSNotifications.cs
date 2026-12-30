using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#elif UNITY_IOS
using Unity.Notifications.iOS;
#endif

namespace BoomSmash
{
    /// The phone's reminders while the game is away: set when it goes to the background (or quits), all taken back when it
    /// comes again, so the plan is always made from the latest state. For a week after the last visit, then none, so a player
    /// who stopped is not chased.
    ///  - The events, only for a player who has them open: a new Duck Race (every two days, from level 36), a new balloon
    ///    (every three days), the Duck Race or the balloon about to end while the player is in it, a feature's own (the Jump
    ///    Race adds its own through FeatureEvents), and the lives full again.
    ///  - At least two a day: where the events leave a day with fewer, the hours' own reminders fill it (17:30 and 20:30 first).
    ///  - Only in the player's own day (9:00 to 22:00), at least 90 minutes apart and at most four a day: when two fall
    ///    together (the races begin at the same midnight), the less urgent one moves to the next free moment that day.
    /// The phone's permission is asked once, after the first level is won (on the home page), not at the first launch.
    public static class BSNotifications
    {
        const string Channel = "sf_reminders";
        const string AskedKey = "bs_notif_asked";
        public const int AskFrom = 2;
        /// The hours' own reminders, in the order they are used to bring a day up to PerDay.
        static readonly (int h, int m)[] Slots = { (17, 30), (20, 30), (12, 30), (15, 0), (10, 30) };
        const int PerDay = 3, MaxPerDay = 4; // at least three a day while away (owner's word, Dec 26 2026; it was two)
        const int Days = 7;
        const int DayFrom = 9, DayTo = 22;
        /// None sooner than this after leaving (a player who just put the phone down).
        static readonly TimeSpan Gap = TimeSpan.FromMinutes(60);
        /// No two closer than this.
        static readonly TimeSpan Apart = TimeSpan.FromMinutes(90);
        /// How far one moves at a time to find a free moment.
        static readonly TimeSpan Nudge = TimeSpan.FromMinutes(30);

        public enum Rank { EndsSoon = 0, Ready = 1, NewEvent = 2 }

        /// One reminder wished for. An "ends soon" one keeps its moment (or an earlier free one) and its title's {0} becomes
        /// the time left then; the others may move later the same day.
        public struct Note
        {
            public DateTime When, End;
            public string Title, Body;
            public Rank Rank;
        }

        /// Texts of the hours' own reminders ({0} is the level); a Duck Race one only for a player who has the race open.
        static readonly (string title, string body, bool duck)[] Texts =
        {
            ("The Festival is waiting! 🎉", "Level {0} is ready. Smash it!", false),
            ("Time to smash! 💥", "Your cannon misses you. Come back for Level {0}!", false),
            ("Just one more level? 🎯", "Level {0} is waiting for your best shot.", false),
            ("The ducks are racing! 🦆", "Win levels to catch up in the Duck Race.", true),
            ("Your balloon is waiting 🎈", "Win levels and fly it up to the next chest!", false),
            ("Sunset smash 🌅", "Relax with a few levels at the Festival.", false),
            ("Can you beat Level {0}? 🏆", "Show the World who the champion is!", false),
            ("Coins are calling! 🪙", "Win levels and fill your pockets.", false),
        };

        /// A feature that may be left out of the build (the Jump Race) adds its own reminders here.
        public static event Action<DateTime, List<Note>> FeatureEvents;

        static bool _ready;
#if UNITY_IOS && !UNITY_EDITOR
#endif

        static void Ready()
        {
            if (_ready) return;
            _ready = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.Initialize();
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, BSLoc.T("Reminders"), BSLoc.T("Duck Race, balloon, Jump Race and lives"), Importance.Default));
#endif
        }

        /// The phone's own question, asked once (from AskFrom on). On Android 13 and later this is the system's
        /// "Allow notifications?"; before 13 nothing is shown, as the permission comes with the install.
        public static void AskIfDue(int level)
        {
            if (level < AskFrom || PlayerPrefs.GetInt(AskedKey, 0) == 1) return;
            PlayerPrefs.SetInt(AskedKey, 1);
            PlayerPrefs.Save();
            Ready();
            BSPerf.Log($"NOTIFICATIONS permission asked at level {level}");
#if UNITY_ANDROID && !UNITY_EDITOR
            new PermissionRequest();
#elif UNITY_IOS && !UNITY_EDITOR
            // With Apple's push token too (BSPush): the owner's pushes reach the phone while the game is closed.
            BSBackend.Run(BSPush.Ask());
#endif
        }

        /// Back in the game: the ones set are taken back, and those shown cleared away.
        public static void OnReturn()
        {
            if (PlayerPrefs.GetInt(AskedKey, 0) != 1) return;
            Ready();
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllNotifications();
#elif UNITY_IOS && !UNITY_EDITOR
            iOSNotificationCenter.RemoveAllScheduledNotifications();
            iOSNotificationCenter.RemoveAllDeliveredNotifications();
            iOSNotificationCenter.ApplicationBadge = 0;
#endif
        }

        /// Gone to the background (or quitting): the week's reminders set anew (only once the permission was asked).
        public static void OnLeave()
        {
            if (PlayerPrefs.GetInt(AskedKey, 0) != 1) return;
#if UNITY_IOS && !UNITY_EDITOR
            var status = iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus;
            if (status == AuthorizationStatus.Denied || status == AuthorizationStatus.NotDetermined) return;
#endif
            var clock = System.Diagnostics.Stopwatch.StartNew();
            OnReturn();
            List<(DateTime when, string title, string body)> list;
            try { list = Plan(DateTime.Now); }
            catch (Exception e) { Debug.LogException(e); return; }
            foreach (var (when, title, body) in list) Send(when, BSLoc.T(title), BSLoc.T(body));
            BSPerf.Log($"NOTIFICATIONS {list.Count} set in {clock.Elapsed.TotalMilliseconds:0.0} ms, the first at {(list.Count > 0 ? list[0].when.ToString("ddd HH:mm") + " " + list[0].title : "-")}");
        }

        static List<(DateTime when, string title, string body)> Plan(DateTime now)
        {
            var gm = BSGameManager.Instance;
            int level = gm != null ? gm.CurrentLevel : Mathf.Max(1, PlayerPrefs.GetInt("bs_level", 1));
            var end = now.AddDays(Days);
            var notes = new List<Note>();

            // The Duck Race: each new one in the week, and two hours before the end of the one the player is in.
            if (BSDuckRace.Open)
            {
                var next = now + BSDuckRace.Left;
                for (var at = next; at < end; at = at.AddHours(48))
                    NewEvent(notes, at, "A new Duck Race has started! 🦆", "Win levels, collect ducks and race for 2,000 coins!");
                if (BSDuckRace.InRace)
                    EndsSoon(notes, now, next, 2, "The Duck Race ends in {0}! 🦆", "Win a few more levels to keep your place!");
            }
            // The balloon: each new one in the week, and three hours before the one the player is lifting lands.
            {
                var next = now + BSBalloon.Left;
                for (var at = next; at < end; at = at.AddDays(3))
                    NewEvent(notes, at, "A new balloon is taking off! 🎈", "Fly it up and open the chests on the way!");
                if (BSBalloon.Step > 0 && BSBalloon.Opened < BSBalloon.Stops.Length)
                    EndsSoon(notes, now, next, 3, "Your balloon lands in {0}! 🎈", "Win levels and reach the next chest before it's gone!");
            }
            try { FeatureEvents?.Invoke(now, notes); }
            catch (Exception e) { Debug.LogException(e); }
            // The lives full again: at that moment, or the next morning when it falls in the night.
            if (gm != null && gm.Lives < BSGameManager.MaxLives && gm.EndlessLivesSeconds == 0)
            {
                int seconds = gm.SecondsToNextLife + (BSGameManager.MaxLives - gm.Lives - 1) * BSEconomy.LifeSeconds;
                Soon(notes, now.AddSeconds(seconds), "Your lives are full! ❤️", $"Come back and beat Level {level}!");
            }

            // The most urgent first; each takes the first free moment it may.
            notes.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : a.When.CompareTo(b.When));
            var list = new List<(DateTime when, string title, string body)>();
            var told = new HashSet<string>();
            foreach (var n in notes)
            {
                var at = Place(n, now, end, list);
                if (at == null) continue;
                string title = n.Rank == Rank.EndsSoon ? string.Format(n.Title, Hours(n.End - at.Value)) : n.Title;
                // The same news twice the same day goes once.
                if (!told.Add(at.Value.ToString("yyyyMMdd") + title)) continue;
                list.Add((at.Value, title, n.Body));
            }

            // Then each day brought up to PerDay with the hours' own.
            var texts = new List<(string title, string body)>();
            foreach (var t in Texts) if (!t.duck || BSDuckRace.Open) texts.Add((t.title, t.body));
            int pick = (int)(now.Ticks / TimeSpan.TicksPerHour % texts.Count);
            for (int d = 0; d <= Days; d++)
            {
                var day = now.Date.AddDays(d);
                int count = CountOn(list, day);
                foreach (var (h, m) in Slots)
                {
                    if (count >= PerDay) break;
                    var at = day.AddHours(h).AddMinutes(m);
                    if (at < now + Gap || at > end || !Free(list, at)) continue;
                    var t = texts[pick++ % texts.Count];
                    list.Add((at, string.Format(t.title, level), string.Format(t.body, level)));
                    count++;
                }
            }
            list.Sort((a, b) => a.when.CompareTo(b.when));
            return list;
        }

        /// Where a note may go: its own moment if free, else (an "ends soon") a little earlier, or (the others) a little
        /// later the same day (the lives: or the next morning); none when there is no room.
        static DateTime? Place(Note n, DateTime now, DateTime end, List<(DateTime when, string title, string body)> list)
        {
            var first = now + Gap;
            if (n.Rank == Rank.EndsSoon)
            {
                for (var at = n.When; at >= first && n.End - at <= TimeSpan.FromHours(12); at -= Nudge)
                {
                    if (!InDay(at) || at.Date != n.When.Date) break;
                    if (Free(list, at) && CountOn(list, at) < MaxPerDay) return at;
                }
                return null;
            }
            var from = n.When < first ? first : n.When;
            if (!InDay(from)) from = Daytime(from);
            // Something ready (the lives) may wait for the next morning; a new event is not told a day late.
            for (int day = 0; day < (n.Rank == Rank.Ready ? 2 : 1); day++, from = from.Date.AddDays(1).AddHours(10))
                for (var at = from; at.Date == from.Date && InDay(at) && at <= end; at += Nudge)
                    if (Free(list, at) && CountOn(list, at) < MaxPerDay) return at;
            return null;
        }

        static bool InDay(DateTime at) => at.Hour >= DayFrom && at.Hour < DayTo;

        static bool Free(List<(DateTime when, string title, string body)> list, DateTime at)
        {
            foreach (var x in list) if ((x.when - at).Duration() < Apart) return false;
            return true;
        }

        static int CountOn(List<(DateTime when, string title, string body)> list, DateTime day)
        {
            int c = 0;
            foreach (var x in list) if (x.when.Date == day.Date) c++;
            return c;
        }

        static string Hours(TimeSpan left)
        {
            int h = Math.Max(1, (int)Math.Round(left.TotalHours));
            return h == 1 ? "1 hour" : h + " hours";
        }

        /// A new event that begins at "start": told then, or the next morning when it begins in the night.
        public static void NewEvent(List<Note> notes, DateTime start, string title, string body) =>
            notes.Add(new Note { When = Daytime(start), Title = title, Body = body, Rank = Rank.NewEvent });

        /// Something ready again at "at" (the lives, a race to join again): then, or the next morning.
        public static void Soon(List<Note> notes, DateTime at, string title, string body) =>
            notes.Add(new Note { When = Daytime(at), Title = title, Body = body, Rank = Rank.Ready });

        /// An event the player is in, ending at "end": "hours" before it; when that falls in the night, at 9:00 if the end
        /// comes later that morning, or else the evening before (21:00). The title's {0} becomes the time left.
        public static void EndsSoon(List<Note> notes, DateTime now, DateTime end, int hours, string title, string body)
        {
            var at = end - TimeSpan.FromHours(hours);
            if (!InDay(at))
            {
                var morning = at.Date.AddHours(DayFrom);
                var evening = (at.Hour >= DayTo ? at.Date : at.Date.AddDays(-1)).AddHours(DayTo - 1);
                if (at.Hour < DayFrom && end - morning >= TimeSpan.FromMinutes(45)) at = morning;
                else if (end - evening <= TimeSpan.FromHours(12)) at = evening;
                else return;
            }
            if (at < now + Gap) return;
            notes.Add(new Note { When = at, End = end, Title = title, Body = body, Rank = Rank.EndsSoon });
        }

        /// The same moment, or the morning after when it falls in the night.
        public static DateTime Daytime(DateTime at)
        {
            if (at.Hour < DayFrom) return at.Date.AddHours(10);
            if (at.Hour >= DayTo) return at.Date.AddDays(1).AddHours(10);
            return at;
        }

        static void Send(DateTime when, string title, string body)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.SendNotification(new AndroidNotification
            {
                Title = title,
                Text = body,
                FireTime = when,
                SmallIcon = "icon_small",
                LargeIcon = "icon_large",
                Color = new Color32(0xF2, 0xB6, 0x30, 255),
                ShowTimestamp = true,
            }, Channel);
#elif UNITY_IOS && !UNITY_EDITOR
            iOSNotificationCenter.ScheduleNotification(new iOSNotification
            {
                Title = title,
                Body = body,
                ShowInForeground = false,
                ThreadIdentifier = Channel,
                Trigger = new iOSNotificationCalendarTrigger
                {
                    Year = when.Year, Month = when.Month, Day = when.Day, Hour = when.Hour, Minute = when.Minute, Second = when.Second, Repeats = false,
                },
            });
#endif
        }
    }
}
