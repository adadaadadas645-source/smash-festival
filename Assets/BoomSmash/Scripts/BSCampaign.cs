using System;
using UnityEngine;

namespace BoomSmash
{
    /// The home page's campaign: one deal at a time, for a while, under a name of its own with a clock, bought once at most while
    /// it runs. Every deal is sold as the shop's Starter Pack (one product, one price), with more coins than the shelf's, more
    /// hours of unlimited lives and another power each time. It starts by itself at a few moments: the first time the player runs
    /// out of balls from level 10 on (the first one is always the "Welcome Deal", for 48 hours), on a later loss, after a run of
    /// levels won, or on the first visit of a new day. Never two at once, and a rest of some hours after one ends or is bought.
    /// The hours and the order come from our server with the ads' settings (GET /config/ads/:platform, Firestore
    /// smash_festival_config/ads_ios and /ads_android; campaignPacks names deals by their keys below), so they change without a version.
    public static class BSCampaign
    {
        const string PackKey = "bs_camp_pack", EndsKey = "bs_camp_ends", BoughtKey = "bs_camp_bought", NextKey = "bs_camp_next",
            TurnKey = "bs_camp_turn", SeenKey = "bs_camp_seen", LevelKey = "bs_camp_level", DayKey = "bs_camp_day";

        static BSStore.Pack Make(string key, string name, int coins, int hours, int rocket = 0, int wand = 0, int giant = 0, int unlimited = 0) =>
            new BSStore.Pack { Id = "pack_starter", Title = "Special Pack", Pile = "coins_small", Price = "TRY 149.99", Deal = key, DealName = name,
                Coins = coins, LifeMinutes = hours * 60, Rocket = rocket, Wand = wand, Giant = giant, Unlimited = unlimited };

        /// The first is the welcome and comes once; the others go round in this order. One whose power the player has not opened
        /// yet is passed over, so there are several with rockets, which are open to all. Never above 1500 coins, and in steps of
        /// 50: each percentage has its golden picture on the card (deal_value_20, _25 ... _50).
        public static readonly BSStore.Pack[] Deals =
        {
            Make("welcome", "Welcome Deal", 1500, 1, rocket: 2),
            Make("rush_wand", "Power Rush", 1500, 3, wand: 3),
            Make("special_rocket", "Special Deal", 1200, 2, rocket: 3),
            Make("lucky_giant", "Lucky Deal", 1300, 2, giant: 2),
            Make("mega_unlimited", "Mega Deal", 1400, 4, unlimited: 2),
            Make("lucky_rocket", "Lucky Deal", 1250, 3, rocket: 2),
            Make("treasure_giant", "Treasure Deal", 1350, 5, giant: 2),
            Make("rush_rocket", "Power Rush", 1400, 1, rocket: 3),
            Make("mega_wand", "Mega Deal", 1450, 2, wand: 2),
            Make("special_unlimited", "Special Deal", 1300, 1, unlimited: 2),
            Make("treasure_rocket", "Treasure Deal", 1450, 4, rocket: 2),
        };

        static BSStore.Pack Deal(string key)
        {
            foreach (var d in Deals) if (d.Deal == key) return d;
            return null;
        }

        /// The order they go round in: the server's, when it names deals of this version, else as above.
        static System.Collections.Generic.List<BSStore.Pack> Round()
        {
            var list = new System.Collections.Generic.List<BSStore.Pack>();
            if (Set.campaignPacks != null)
                foreach (string key in Set.campaignPacks) if (Deal(key) != null) list.Add(Deal(key));
            if (list.Count == 0) for (int i = 1; i < Deals.Length; i++) list.Add(Deals[i]);
            return list;
        }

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
                if (id == "pack_starter") id = "welcome"; // begun by the version before the deals
                var pack = Deal(id);
                return pack != null && pack.OnShow ? pack : null;
            }
        }

        public static bool On(BSStore.Pack p) => p.Deal != null && Current == p;

        public static TimeSpan Left => TimeSpan.FromSeconds(Math.Max(0, Read(EndsKey) - Now));

        /// Its name on the card and the shelf; at a weekend any but the welcome is the weekend's.
        public static string Title(BSStore.Pack p)
        {
            var day = DateTime.Now.DayOfWeek;
            return p != Deals[0] && (day == DayOfWeek.Saturday || day == DayOfWeek.Sunday) ? "Weekend Deal" : p.DealName;
        }

        /// Shown by itself once when it starts; the badge opens it any time after.
        public static bool Unseen => Current != null && PlayerPrefs.GetInt(SeenKey, 0) == 0;

        public static void Seen()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }

        /// Bought (from its card or from the shop's shelf): the badge goes, the rest begins.
        public static void Bought(BSStore.Pack p)
        {
            if (!On(p)) return;
            PlayerPrefs.SetInt(BoughtKey, 1);
            Write(NextKey, Now + Mathf.Max(1, Set.campaignGapHours) * 3600L);
            Write(LevelKey, Level);
            PlayerPrefs.Save();
            BSPerf.Log("CAMPAIGN bought " + p.Deal);
        }

        const string OwedKey = "bs_camp_owed_deal";

        /// The player goes to pay for `pack`. The store knows only the product, which the deals and the shelf share, so which one
        /// it was is written down: a payment that comes through late still brings what was promised.
        public static void Buying(BSStore.Pack pack)
        {
            if (pack.Id != Deals[0].Id) return;
            PlayerPrefs.SetString(OwedKey, pack.Deal ?? "");
            PlayerPrefs.Save();
        }

        /// What a payment for `id` brings; asked once, when it is handed over.
        public static BSStore.Pack Paid(string id)
        {
            var deal = id == Deals[0].Id ? Deal(PlayerPrefs.GetString(OwedKey, "")) : null;
            if (deal == null) return BSStore.Find(id);
            PlayerPrefs.DeleteKey(OwedKey);
            return deal;
        }

        /// Our server's home page event (BSHomeEvents): this deal begins now for `hours`, whatever the rest or the round says.
        /// False when there is no such deal in this version, or a power in it is not opened yet.
        public static bool Force(string key, int hours)
        {
            var pack = Deal(key);
            if (pack == null || !pack.OnShow) return false;
            PlayerPrefs.SetString(PackKey, pack.Deal);
            Write(EndsKey, Now + Mathf.Clamp(hours, 1, 24 * 14) * 3600L);
            Write(NextKey, Now + Mathf.Clamp(hours, 1, 24 * 14) * 3600L);
            PlayerPrefs.SetInt(BoughtKey, 0);
            PlayerPrefs.SetInt(SeenKey, 0);
            PlayerPrefs.SetInt(LevelKey, Level);
            PlayerPrefs.SetInt(DayKey, Today);
            PlayerPrefs.Save();
            BSPerf.Log($"CAMPAIGN {pack.Deal} started by our server, {hours} h");
            return true;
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
            var pack = first ? Deals[0] : null;
            if (pack == null)
            {
                var round = Round();
                int turn = PlayerPrefs.GetInt(TurnKey, 0);
                for (int i = 0; i < round.Count && pack == null; i++)
                {
                    var p = round[(turn + i) % round.Count];
                    if (!p.OnShow) continue;
                    pack = p;
                    PlayerPrefs.SetInt(TurnKey, (turn + i + 1) % round.Count);
                }
            }
            if (pack == null) return;

            int hours = Mathf.Max(1, first ? Set.campaignFirstHours : Set.campaignHours);
            PlayerPrefs.SetString(PackKey, pack.Deal);
            Write(EndsKey, Now + hours * 3600L);
            Write(NextKey, Now + hours * 3600L);
            PlayerPrefs.SetInt(BoughtKey, 0);
            PlayerPrefs.SetInt(SeenKey, 0);
            PlayerPrefs.SetInt(LevelKey, Level);
            PlayerPrefs.SetInt(DayKey, Today);
            PlayerPrefs.Save();
            BSPerf.Log($"CAMPAIGN {pack.Deal} started ({why}) at level {Level}, {hours} h");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// For a test (BoomSmash > Campaign): the next deal starts now, its rest forgotten (from level 10 on).
        public static void TestStart()
        {
            Write(NextKey, 0);
            PlayerPrefs.SetInt(BoughtKey, 1);
            TryStart("test");
        }
#endif
    }
}
