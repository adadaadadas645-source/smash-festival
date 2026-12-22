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
    /// The phone's reminders while the game is away, as in Royal Smash: set when it goes to the background, all taken back when it
    /// comes again. Two a day at the player's own 17:30 and 20:30, for a week after the last visit and then none, so a player who
    /// stopped is not chased. Among them, in place of the hour's own: a new Duck Race, a new balloon, the Duck Race or the balloon
    /// about to end while the player is in it, a feature's own (the Jump Race adds its own through FeatureEvents), and the lives
    /// full again.
    /// The phone's permission is asked once, after the first level is won (on the home page), not at the first launch.
    public static class BSNotifications
    {
        const string Channel = "sf_reminders";
        const string AskedKey = "bs_notif_asked";
        public const int AskFrom = 2;
        static readonly (int h, int m)[] Slots = { (17, 30), (20, 30) };
        const int Days = 7;
        /// None sooner than this after leaving (a player who just put the phone down).
        static readonly TimeSpan Gap = TimeSpan.FromMinutes(60);
        /// An event's reminder takes the place of an hour's one this close to it.
        const double Near = 100;

        static readonly (string title, string body)[] Texts =
        {
            ("The Festival is waiting! 🎉", "Level {0} is ready. Smash it!"),
            ("Time to smash! 💥", "Your cannon misses you. Come back for Level {0}!"),
            ("Just one more level? 🎯", "Level {0} is waiting for your best shot."),
            ("The ducks are racing! 🦆", "Win levels to catch up in the Duck Race."),
            ("Your balloon is waiting 🎈", "Win levels and fly it up to the next chest!"),
            ("Sunset smash 🌅", "Relax with a few levels at the Festival."),
            ("Can you beat Level {0}? 🏆", "Show the World who the champion is!"),
            ("Coins are calling! 🪙", "Win levels and fill your pockets."),
        };

        /// A feature that may be left out of the build (the Jump Race) adds its own reminders here: when, title and body.
        public static event Action<DateTime, List<(DateTime when, string title, string body)>> FeatureEvents;

        static bool _ready;
#if UNITY_IOS && !UNITY_EDITOR
        static AuthorizationRequest _asking; // kept until the phone has answered
#endif

        static void Ready()
        {
            if (_ready) return;
            _ready = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.Initialize();
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, "Reminders", "Duck Race, balloon and lives", Importance.Default));
#endif
        }

        /// The phone's own question, asked once (from AskFrom on).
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
            _asking = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound, false);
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

        /// Gone to the background: the week's reminders set (only once the permission was asked).
        public static void OnLeave()
        {
            if (PlayerPrefs.GetInt(AskedKey, 0) != 1) return;
#if UNITY_IOS && !UNITY_EDITOR
            if (iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus != AuthorizationStatus.Authorized) return;
#endif
            var clock = System.Diagnostics.Stopwatch.StartNew();
            OnReturn();
            var list = Plan(DateTime.Now);
            foreach (var (when, title, body) in list) Send(when, title, body);
            BSPerf.Log($"NOTIFICATIONS {list.Count} set in {clock.Elapsed.TotalMilliseconds:0.0} ms, the first at {(list.Count > 0 ? list[0].when.ToString("ddd HH:mm") + " " + list[0].title : "-")}");
        }

        static List<(DateTime when, string title, string body)> Plan(DateTime now)
        {
            var gm = BSGameManager.Instance;
            int level = gm != null ? gm.CurrentLevel : Mathf.Max(1, PlayerPrefs.GetInt("bs_level", 1));
            var list = new List<(DateTime when, string title, string body)>();
            int next = (int)(now.Ticks / TimeSpan.TicksPerHour % Texts.Length);
            for (int d = 0; d < Days; d++)
            {
                foreach (var (h, m) in Slots)
                {
                    var when = now.Date.AddDays(d).AddHours(h).AddMinutes(m);
                    if (when < now + Gap) continue;
                    var t = Texts[next++ % Texts.Length];
                    list.Add((when, string.Format(t.title, level), string.Format(t.body, level)));
                }
            }
            var events = new List<(DateTime when, string title, string body)>();
            // A new Duck Race (every two days) and a new balloon: at the hour after it begins, not in the night.
            if (BSDuckRace.Open) events.Add((Daytime(now + BSDuckRace.Left), "A new Duck Race has started! 🦆", "Win levels, collect ducks and race for 2,000 coins!"));
            events.Add((Daytime(now + BSBalloon.Left), "A new balloon is taking off! 🎈", "Fly it up and open the chests on the way!"));
            // About to end while the player is in it: two hours before the Duck Race's end, three before the balloon lands.
            if (BSDuckRace.Open && BSDuckRace.Step > 0)
                AddIfDay(events, now + BSDuckRace.Left - TimeSpan.FromHours(2), "The Duck Race ends in 2 hours! 🦆", "Win a few more levels to keep your place!");
            if (BSBalloon.Step > 0 && BSBalloon.Opened < BSBalloon.Stops.Length)
                AddIfDay(events, now + BSBalloon.Left - TimeSpan.FromHours(3), "Your balloon lands in 3 hours! 🎈", "Win levels and reach the next chest before it's gone!");
            try { FeatureEvents?.Invoke(now, events); }
            catch (Exception e) { Debug.LogException(e); }
            // The lives full again, at that moment.
            if (gm != null && gm.Lives < BSGameManager.MaxLives && gm.EndlessLivesSeconds == 0)
            {
                int seconds = gm.SecondsToNextLife + (BSGameManager.MaxLives - gm.Lives - 1) * 30 * 60;
                var at = now.AddSeconds(seconds);
                if (at.Hour >= 9 && at.Hour < 22) events.Add((at, "Your lives are full! ❤️", $"Come back and beat Level {level}!"));
            }
            foreach (var e in events)
            {
                if (e.when < now + Gap || e.when > now.AddDays(Days)) continue;
                list.RemoveAll(x => Math.Abs((x.when - e.when).TotalMinutes) < Near);
                list.Add(e);
            }
            list.Sort((a, b) => a.when.CompareTo(b.when));
            return list;
        }

        /// Only when it falls in the day (9:00 to 22:00): a "soon" in the night would come too late in the morning.
        public static void AddIfDay(List<(DateTime when, string title, string body)> events, DateTime at, string title, string body)
        {
            if (at.Hour >= 9 && at.Hour < 22) events.Add((at, title, body));
        }

        /// The same moment, or the morning after when it falls in the night.
        public static DateTime Daytime(DateTime at)
        {
            if (at.Hour < 9) return at.Date.AddHours(10);
            if (at.Hour >= 22) return at.Date.AddDays(1).AddHours(10);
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
