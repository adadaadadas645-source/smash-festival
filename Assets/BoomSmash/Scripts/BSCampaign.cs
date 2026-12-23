using System;
using UnityEngine;

namespace BoomSmash
{
    /// The home page's campaign: one of the shop's own bundles (no product of its own), shown for a while under a name of its
    /// own with a clock, bought once at most while it runs. It starts by itself at a few moments: the first time the player runs
    /// out of balls from level 10 on (the first one is always the Starter Pack, as the "Welcome Deal", for 48 hours), on a
    /// later loss, after a run of levels won, or on the first visit of a new day. Never two at once, and a rest of some hours
    /// after one ends or is bought. Every number and the order of the bundles come from our server with the ads' settings
    /// (GET /config/ads/:platform, Firestore smash_festival_config/ads_ios and /ads_android), so they change without a version.
    public static class BSCampaign
    {
        const string PackKey = "bs_camp_pack", EndsKey = "bs_camp_ends", BoughtKey = "bs_camp_bought", NextKey = "bs_camp_next",
            TurnKey = "bs_camp_turn", SeenKey = "bs_camp_seen", LevelKey = "bs_camp_level", DayKey = "bs_camp_day";

        static readonly string[] DefaultPacks = { "pack_starter", "pack_power", "pack_small", "pack_medium", "pack_power", "pack_large" };

        static BSAdNetwork.Settings Set => BSAds.Set;
        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        static long Read(string key) => long.TryParse(PlayerPrefs.GetString(key, "0"), out var v) ? v : 0;
        static void Write(string key, long v) => PlayerPrefs.SetString(key, v.ToString(System.Globalization.CultureInfo.InvariantCulture));
        static int Level => BSGameManager.Instance != null ? BSGameManager.Instance.CurrentLevel : 1;
        static int Today => int.Parse(DateTime.Now.ToString("yyyyMMdd"));

        /// The bundle of the campaign running now (not bought yet, its clock not run out), or null.
        public static BSStore.Pack Current
        {
            get
            {
                if (!Set.campaignOn) return null;
                string id = PlayerPrefs.GetString(PackKey, "");
                if (id.Length == 0 || PlayerPrefs.GetInt(BoughtKey, 0) == 1 || Now >= Read(EndsKey)) return null;
                var pack = BSStore.Find(id);
                return pack != null && pack.OnShow ? pack : null;
            }
        }

        public static bool On(string id) => Current?.Id == id;

        public static TimeSpan Left => TimeSpan.FromSeconds(Math.Max(0, Read(EndsKey) - Now));

        /// Its name on the card and the badge: the Starter Pack is the welcome; at a weekend any other is the weekend's.
        public static string Title(BSStore.Pack p)
        {
            if (p.Id == "pack_starter") return "Welcome Deal";
            var day = DateTime.Now.DayOfWeek;
            if (day == DayOfWeek.Saturday || day == DayOfWeek.Sunday) return "Weekend Deal";
            return p.Id switch
            {
                "pack_power" => "Power Rush",
                "pack_small" => "Lucky Deal",
                "pack_medium" => "Mega Deal",
                "pack_large" => "Treasure Deal",
                _ => "Special Deal",
            };
        }

        /// Shown by itself once when it starts; the badge opens it any time after.
        public static bool Unseen => Current != null && PlayerPrefs.GetInt(SeenKey, 0) == 0;

        public static void Seen()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }

        /// Bought (from its card or from the shop's shelf, the same bundle): the badge goes, the rest begins.
        public static void Bought(string id)
        {
            if (!On(id)) return;
            PlayerPrefs.SetInt(BoughtKey, 1);
            Write(NextKey, Now + Mathf.Max(1, Set.campaignGapHours) * 3600L);
            Write(LevelKey, Level);
            PlayerPrefs.Save();
            BSPerf.Log("CAMPAIGN bought " + id);
        }

        /// Out of balls in a level (not a replay).
        public static void Lost() => TryStart("loss");

        /// The home page is there: a run of wins since the last one, or the day's first visit.
        public static void Home()
        {
            if (!Set.campaignOn || Current != null) return;
            int wins = Level - PlayerPrefs.GetInt(LevelKey, 0);
            if (PlayerPrefs.GetInt(LevelKey, 0) > 0 && wins >= Mathf.Max(1, Set.campaignEveryWins)) { TryStart("wins"); return; }
            if (PlayerPrefs.GetInt(DayKey, 0) != Today && Read(EndsKey) > 0) { TryStart("day"); return; }
            // Never out of balls since level 10: the welcome comes by level 15 all the same.
            if (Read(EndsKey) == 0 && Level >= Set.campaignFromLevel + 5) TryStart("welcome");
        }

        static void TryStart(string why)
        {
            if (!Set.campaignOn || Level < Set.campaignFromLevel || Current != null) return;
            long ends = Read(EndsKey);
            // One that ran out without being bought: its rest counts from its end.
            if (ends > 0 && PlayerPrefs.GetInt(BoughtKey, 0) == 0) Write(NextKey, Math.Max(Read(NextKey), ends + Mathf.Max(1, Set.campaignGapHours) * 3600L));
            if (Now < Read(NextKey)) return;

            bool first = ends == 0;
            var pack = first ? Usable("pack_starter") : null;
            if (pack == null)
            {
                var list = Set.campaignPacks != null && Set.campaignPacks.Length > 0 ? Set.campaignPacks : DefaultPacks;
                int turn = PlayerPrefs.GetInt(TurnKey, 0);
                for (int i = 0; i < list.Length && pack == null; i++)
                {
                    var p = Usable(list[(turn + i) % list.Length]);
                    if (p == null) continue;
                    pack = p;
                    PlayerPrefs.SetInt(TurnKey, (turn + i + 1) % list.Length);
                }
            }
            if (pack == null) return;

            int hours = Mathf.Max(1, pack.Id == "pack_starter" && first ? Set.campaignFirstHours : Set.campaignHours);
            PlayerPrefs.SetString(PackKey, pack.Id);
            Write(EndsKey, Now + hours * 3600L);
            Write(NextKey, Now + hours * 3600L);
            PlayerPrefs.SetInt(BoughtKey, 0);
            PlayerPrefs.SetInt(SeenKey, 0);
            PlayerPrefs.SetInt(LevelKey, Level);
            PlayerPrefs.SetInt(DayKey, Today);
            PlayerPrefs.Save();
            BSPerf.Log($"CAMPAIGN {pack.Id} started ({why}) at level {Level}, {hours} h");
        }

        /// One of the shop's bundles that the player may see (every power in it opened).
        static BSStore.Pack Usable(string id)
        {
            foreach (var p in BSStore.Packs) if (p.Id == id && p.OnShow) return p;
            return null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// For a test (BoomSmash > Campaign): the next bundle starts now, its rest forgotten (from level 10 on).
        public static void TestStart()
        {
            Write(NextKey, 0);
            PlayerPrefs.SetInt(BoughtKey, 1);
            TryStart("test");
        }
#endif
    }
}
