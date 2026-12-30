using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public enum BSPower { Rocket, Wand, Giant, Unlimited }

    /// The four powers of the game screen: their names, levels, gifts and prices (Royal Smash's), and how many the player has.
    public static class BSPowers
    {
        public class Info
        {
            public string Key, Name, Hint, Icon, Title;
            public int Unlock, Gift, Price, Pack = 1;
        }

        public static readonly Info[] All =
        {
            new Info { Key = "rocket", Name = "Rocket", Hint = "Blast the stack with fireworks!", Icon = "icon_rockets", Title = "title_power_rocket", Unlock = 5, Gift = 1, Price = 1800, Pack = 3 },
            new Info { Key = "wand", Name = "Magic Wand", Hint = "Sprinkle magic and clear the topmost pieces!", Icon = "icon_power_wand", Title = "title_power_wand", Unlock = 16, Gift = 1, Price = 800 },
            new Info { Key = "giant", Name = "Giant Ball", Hint = "Fire a big, powerful ball!", Icon = "icon_power_giant", Title = "title_power_giant", Unlock = 22, Gift = 1, Price = 1000 },
            new Info { Key = "unlimited", Name = "Unlimited Balls", Hint = "Unlimited balls for 3 seconds!", Icon = "icon_power_unlimited", Title = "title_power_unlimited", Unlock = 26, Gift = 1, Price = 1500 },
        };

        public static Info Of(BSPower p) => All[(int)p];

        public static bool Open(BSPower p) => BSGameManager.Instance.CurrentLevel >= Of(p).Unlock;

        public static int Count(BSPower p) => p == BSPower.Rocket ? BSGameManager.Instance.RocketCount : Mathf.Max(0, PlayerPrefs.GetInt("bs_power_" + Of(p).Key, 0));

        public static void Add(BSPower p, int n)
        {
            if (p == BSPower.Rocket)
            {
                BSGameManager.Instance.ClaimChest(0, 0, n);
                return;
            }
            PlayerPrefs.SetInt("bs_power_" + Of(p).Key, Mathf.Max(0, Count(p) + n));
            PlayerPrefs.Save();
        }

        /// Whether the player has been shown it.
        public static bool Met(BSPower p) => Of(p).Gift == 0 || PlayerPrefs.GetInt("bs_met_" + Of(p).Key, 0) == 1;

        /// Shown for the first time: at least its gift is there to try it with.
        public static void Meet(BSPower p)
        {
            BSPerf.Log($"POWER {Of(p).Key} shown at level {BSGameManager.Instance.CurrentLevel}, gift {Mathf.Max(0, Of(p).Gift - Count(p))}");
            PlayerPrefs.SetInt("bs_met_" + Of(p).Key, 1);
            Add(p, Mathf.Max(0, Of(p).Gift - Count(p)));
        }
    }

    /// The game's ads, and when one comes: a rewarded video only where the player asks for it (three balls under "Continue?", a life
    /// under "More Lives!"), one between levels only after a level won, lost or left. The network is Unity LevelPlay (BSAdNetwork);
    /// its ids and all the numbers here come from our server, so they change without a new version. In the editor and on the
    /// simulator a short test screen stands in for both; on a phone without ids there are no ads.
    public static class BSAds
    {
        const string KeptKey = "bs_ads_settings";
        static BSAdNetwork.Settings _set;
        static float _lastBetween = -99999f;
        static int _moments; // moments that might have had an ad since the last one (interEvery)

        public static BSAdNetwork.Settings Set
        {
            get
            {
                if (_set != null) return _set;
                string kept = PlayerPrefs.GetString(KeptKey, "");
                try { _set = kept.Length > 0 ? JsonUtility.FromJson<BSAdNetwork.Settings>(kept) : null; }
                catch (ArgumentException) { }
                // A server that has no ids yet says so with an empty key: not the same as ads switched off.
                if (_set == null || string.IsNullOrEmpty(_set.appKey)) _set = Own();
                return _set;
            }
        }

        /// This app's own ids on the LevelPlay platform, used until the server has answered once.
        static BSAdNetwork.Settings Own()
        {
            bool android = Application.platform == RuntimePlatform.Android;
            return new BSAdNetwork.Settings
            {
                enabled = true,
                appKey = android ? "2aa98a79d" : "2aa97c17d",
                interstitial = new BSAdNetwork.Units { normal = android ? "ki7xcdngm4fe57c5" : "lvwrpj0x5jap2gfd" },
                rewarded = new BSAdNetwork.Units { normal = android ? "tvyesph8nwu5pu4d" : "dvvrc0oowgpk3yjx" },
            };
        }

        /// What the server said (null: not reached, the last answer stays).
        public static void Told(string json)
        {
            if (!string.IsNullOrEmpty(json))
            {
                PlayerPrefs.SetString(KeptKey, json);
                _set = null;
            }
            if (!Test) BSConsent.Then(() => BSAdNetwork.Begin(Set));
        }

        public static int ContinueBalls => Mathf.Clamp(Set.continueBalls, 1, 10);
        /// "+3" under "Continue?": only with a video that is there to be seen.
        public static bool Offered => Set.continueVideo && (Test || BSAdNetwork.Has(false));
        public static bool LifeVideo => Set.moreLivesVideo && (Test || Set.Ready);
        /// Gifts for videos on the shop's shelves and on a power's card: off unless the server turns them on.
        public static bool ShopVideos => Set.shopVideos && (Test || Set.Ready);

        /// An ad between levels was seen just now (the store's rating card is not asked right after one).
        public static bool JustShown => Time.realtimeSinceStartup - _lastBetween < 20f;

        /// After a level: an ad, when one is due and ready; `then` comes at once when not. Never waits for one to load.
        public static void Between(string where, int level, Action then)
        {
            float since = Time.realtimeSinceStartup - _lastBetween;
            var s = Set;
            bool wanted = where == "win" ? s.interOnWin : where == "lose" ? s.interOnLose : s.interOnQuit;
            string skip = BSStore.NoAds ? "no ads" : level < s.interFromLevel ? "early level"
                : !s.interOnEveryTry && !wanted ? "not in this scenario"
                : !s.interOnEveryTry && Time.realtimeSinceStartup < s.interGraceSeconds ? "launch grace"
                : null;
            // One in every interEvery moments that may have one: the others are counted and let go.
            if (skip == null && !s.interOnEveryTry && s.interEvery > 1 && ++_moments < s.interEvery) skip = $"moment {_moments}/{s.interEvery}";
            if (skip == null) skip = !s.interOnEveryTry && since < s.interFrequency ? "too soon"
                : !Test && !BSAdNetwork.Has(true) ? "not loaded" : null;
            Debug.Log($"ADS between {where} {level} ({s.interScenario}): {skip ?? "shown"}");
            if (skip != null) { then?.Invoke(); return; }
            _moments = 0;
            void Over(bool seen)
            {
                if (seen)
                {
                    _lastBetween = Time.realtimeSinceStartup;
                    CountSeen();
                }
                then?.Invoke();
            }
            if (Test) BSGameManager.Instance.UI.ShowTestAd(false, () => Over(true));
            else BSAdNetwork.Show(true, Over);
        }

        const string SeenDayKey = "bs_inter_day", SeenKey = "bs_inter_seen", AskedKey = "bs_noads_asked";

        /// Ads between levels seen to their end today.
        public static int SeenToday => PlayerPrefs.GetInt(SeenDayKey, 0) == Today ? PlayerPrefs.GetInt(SeenKey, 0) : 0;

        static void CountSeen()
        {
            int n = SeenToday + 1;
            PlayerPrefs.SetInt(SeenDayKey, Today);
            PlayerPrefs.SetInt(SeenKey, n);
            PlayerPrefs.Save();
        }

        /// "Tired of Ads?": the Remove Ads card opens by itself on the home page after the day's second ad between levels
        /// (the server's noAdsAskAfter), once a day at most, never once ads are removed.
        public static bool NoAdsAskDue => Set.noAdsAsk && !BSStore.NoAds && PlayerPrefs.GetInt(AskedKey, 0) != Today
            && SeenToday >= Mathf.Clamp(Set.noAdsAskAfter, 1, 20);

        public static void NoAdsAsked()
        {
            PlayerPrefs.SetInt(AskedKey, Today);
            PlayerPrefs.Save();
        }

        /// The game's own pretend ad in place of real ones; the ad networks are not even started.
        public static bool Test => Application.isEditor || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SIMULATOR_UDID")) || ByHand;

        static bool? _byHand;

        /// Players have the game from Google Play. A build put on an Android phone by hand is ours: it must never ask for real ads
        /// (Unity Ads' own test mode still brought a real game's ad through LevelPlay). The store build always has the real ones.
        static bool ByHand
        {
            get
            {
                if (_byHand.HasValue) return _byHand.Value;
                _byHand = false;
#if UNITY_ANDROID && !UNITY_EDITOR && !SF_STORE
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using var packages = activity.Call<AndroidJavaObject>("getPackageManager");
                    _byHand = packages.Call<string>("getInstallerPackageName", Application.identifier) != "com.android.vending";
                }
                catch (Exception e) { Debug.LogWarning($"ADS installer: {e.Message}"); }
                if (_byHand.Value) BSPerf.Log("ADS installed by hand: pretend ads only, the networks are not started");
#endif
#if UNITY_IOS && SF_HAND_ADS
                // An iPhone build put on our own phone with a cable: pretend ads only, never real ones.
                _byHand = true;
#endif
                return _byHand.Value;
            }
        }

        public const int MysteryPerDay = 3, VideosForPower = 2, PowerGift = 2;

        static int Today => int.Parse(DateTime.Now.ToString("yyyyMMdd"));

        static string Key(string what)
        {
            if (PlayerPrefs.GetInt("bs_ads_day", 0) != Today)
            {
                PlayerPrefs.SetInt("bs_ads_day", Today);
                foreach (var k in new[] { "mystery", "rocket", "wand", "giant", "unlimited" }) PlayerPrefs.DeleteKey("bs_ads_" + k);
            }
            return "bs_ads_" + what;
        }

        public static int Watched(string what) => PlayerPrefs.GetInt(Key(what), 0);

        public static void Watch(string what)
        {
            PlayerPrefs.SetInt(Key(what), Watched(what) + 1);
            PlayerPrefs.Save();
        }

        /// The two powers that can be won today, in turn among those the player has opened.
        public static List<BSPower> TodaysPowers()
        {
            var open = new List<BSPower>();
            foreach (BSPower p in Enum.GetValues(typeof(BSPower))) if (BSPowers.Open(p)) open.Add(p);
            if (open.Count <= 2) return open;
            int first = (int)(DateTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays % open.Count;
            if (first < 0) first += open.Count;
            return new List<BSPower> { open[first], open[(first + 1) % open.Count] };
        }
    }

    /// What the shop sells for money, with the ids the products have in Play Console (app com.blocks.boom; App Store Connect has
    /// them with "com.blocks.boom." before) and on our server
    /// (KingdomBackend, src/smashfestival/catalog.ts). In the editor and on the simulator a purchase is only played out
    /// (nothing is charged, the contents are given); on a phone it goes through Google Play or the App Store (BSPurchases).
    public static class BSStore
    {
        public class Pack
        {
            public string Id, Title, Pile;
            /// Shown until the store has told its own, in the player's money.
            public string Price;
            public string Tag => BSPurchases.Price(Id) ?? BSPurchases.Money(Price);
            public int Coins, LifeMinutes, Balls;
            public int Rocket, Wand, Giant, Unlimited;
            /// Only on a deal of the home page (BSCampaign.Deals): its key and its name there. It is sold as the shelf's pack of the
            /// same Id, at that one's price.
            public string Deal, DealName;
            /// How many coins the shelf's pack has, and how many percent more this deal has (0: not a deal).
            public int ShelfCoins => Deal != null ? Find(Id).Coins : Coins;
            public int Bonus => Deal != null ? (Coins * 100 / ShelfCoins) - 100 : 0;

            public int Of(BSPower p) => p switch { BSPower.Rocket => Rocket, BSPower.Wand => Wand, BSPower.Giant => Giant, _ => Unlimited };

            /// A pack is on show once everything in it has been opened.
            public bool OnShow
            {
                get
                {
                    foreach (BSPower p in Enum.GetValues(typeof(BSPower))) if (Of(p) > 0 && !BSPowers.Open(p)) return false;
                    return true;
                }
            }
        }

        public static bool Test => BSAds.Test;

        public static readonly Pack[] Packs =
        {
            new Pack { Id = "pack_starter", Title = "Starter Pack", Pile = "coins_small", Coins = 1000, LifeMinutes = 60, Rocket = 2, Price = "TRY 149.99" },
            new Pack { Id = "pack_power", Title = "Power Pack", Pile = "coins_small", Coins = 2000, Rocket = 2, Wand = 3, Giant = 2, Unlimited = 2, Price = "TRY 399.99" },
            new Pack { Id = "pack_small", Title = "Small Bundle", Pile = "coins_small", Coins = 5000, LifeMinutes = 60, Wand = 2, Giant = 1, Price = "TRY 599.99" },
            new Pack { Id = "pack_medium", Title = "Medium Bundle", Pile = "coins_medium", Coins = 10000, LifeMinutes = 360, Wand = 4, Giant = 3, Unlimited = 2, Price = "TRY 1299.99" },
            new Pack { Id = "pack_large", Title = "Large Bundle", Pile = "coins_large", Coins = 25000, LifeMinutes = 1440, Rocket = 7, Wand = 7, Giant = 7, Unlimited = 7, Price = "TRY 2499.99" },
        };

        public static readonly Pack[] CoinPacks =
        {
            new Pack { Id = "coins_1000", Title = "1000", Pile = "coins_small", Coins = 1000, Price = "TRY 119.99" },
            new Pack { Id = "coins_5000", Title = "5000", Pile = "coins_small", Coins = 5000, Price = "TRY 499.99" },
            new Pack { Id = "coins_10000", Title = "10000", Pile = "coins_medium", Coins = 10000, Price = "TRY 999.99" },
            new Pack { Id = "coins_25000", Title = "25000", Pile = "coins_medium", Coins = 25000, Price = "TRY 1999.99" },
            new Pack { Id = "coins_50000", Title = "50000", Pile = "coins_large", Coins = 50000, Price = "TRY 3499.99" },
            new Pack { Id = "coins_100000", Title = "100000", Pile = "coins_large", Coins = 100000, Price = "TRY 5999.99" },
        };

        /// Offered under "Continue?" when the balls are gone: each brings five more at once. Like the shop's, one is on
        /// show only when every power in it has been opened.
        public static readonly Pack[] Offers =
        {
            new Pack { Id = "pack_comeback", Title = "Comeback Offer", Pile = "coins_small", Coins = 2500, Rocket = 3, Balls = 5, Price = "TRY 299.99" },
            new Pack { Id = "offer_coins", Title = "Coin Offer", Pile = "coins_small", Coins = 1000, Balls = 5, Price = "TRY 149.99" },
            new Pack { Id = "offer_wand", Title = "Magic Offer", Pile = "coins_small", Coins = 2500, Wand = 3, Balls = 5, Price = "TRY 329.99" },
            new Pack { Id = "offer_giant", Title = "Giant Offer", Pile = "coins_small", Coins = 2500, Giant = 3, Balls = 5, Price = "TRY 349.99" },
            new Pack { Id = "offer_unlimited", Title = "Unlimited Offer", Pile = "coins_small", Coins = 2500, Unlimited = 2, Balls = 5, Price = "TRY 349.99" },
            new Pack { Id = "offer_power", Title = "Power Pack", Pile = "coins_small", Coins = 2000, Rocket = 2, Wand = 3, Giant = 2, Unlimited = 2, Balls = 5, Price = "TRY 399.99" },
        };

        /// No videos between levels, for good. Gift videos the player asks for stay.
        public const string NoAdsId = "remove_ads";
        public static string NoAdsPrice => BSPurchases.Price(NoAdsId) ?? BSPurchases.Money("TRY 599.99");
        public static bool NoAds => PlayerPrefs.GetInt("bs_no_ads", 0) == 1;

        public static void GiveNoAds()
        {
            PlayerPrefs.SetInt("bs_no_ads", 1);
            PlayerPrefs.Save();
        }

        /// What a pack holds, counted in coins: its coins, and each power at the price the shop asks for it in coins (a rocket
        /// is a third of its three). Unlimited lives are not counted, so the figure is never more than the truth.
        public static int Worth(Pack p)
        {
            int worth = p.Coins;
            foreach (BSPower power in Enum.GetValues(typeof(BSPower)))
            {
                var info = BSPowers.Of(power);
                worth += p.Of(power) * info.Price / Mathf.Max(1, info.Pack);
            }
            return worth;
        }

        /// The price in money, as the store tells it (or as written here until it has), with its money's code.
        public static bool Amount(Pack p, out decimal amount, out string code) => BSPurchases.Amount(p.Id, p.Price, out amount, out code);

        /// How much more a pack gives than the same money spent on coins, in whole percents rounded down to 5 (0: not more,
        /// or the prices are not known in one money). Coins are counted at the best coin pack the pack's money would buy.
        public static int MoreValue(Pack p)
        {
            if (!Amount(p, out var price, out var code) || price <= 0) return 0;
            decimal best = 0;
            foreach (var c in CoinPacks)
            {
                if (!Amount(c, out var cp, out var cc) || cc != code || cp <= 0 || cp > price) continue;
                best = Math.Max(best, c.Coins / cp);
            }
            if (best <= 0) return 0;
            decimal more = Worth(p) / (price * best) - 1m;
            int pct = (int)Math.Floor(more * 100m / 5m) * 5;
            return pct >= 10 ? pct : 0;
        }

        /// Coins per money of a coin pack against the smallest one's, in percents rounded down to 5 (0: none more).
        public static int CoinBonus(Pack c)
        {
            var small = CoinPacks[0];
            if (c == small || !Amount(c, out var cp, out var code) || !Amount(small, out var sp, out var sc) || sc != code || cp <= 0 || sp <= 0) return 0;
            decimal more = (c.Coins / cp) / (small.Coins / sp) - 1m;
            int pct = (int)Math.Floor(more * 100m / 5m) * 5;
            return pct >= 10 ? pct : 0;
        }

        /// Marked "Most Popular" in the shop: the server's list, or the Medium Bundle and the 10000 coins until it has one.
        public static bool Popular(Pack p)
        {
            var list = BSAds.Set.popular;
            if (list == null || list.Length == 0) return p.Id == "pack_medium" || p.Id == "coins_10000";
            return Array.IndexOf(list, p.Id) >= 0;
        }

        public static IEnumerable<Pack> All
        {
            get
            {
                foreach (var list in new[] { Packs, CoinPacks, Offers }) foreach (var p in list) yield return p;
            }
        }

        public static Pack Find(string id)
        {
            foreach (var p in All) if (p.Id == id) return p;
            return null;
        }

        /// A long store token, short enough for a key.
        public static string Short(string token)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token))).Replace("-", "").ToLowerInvariant();
        }

        /// Takes the money: the one place the app store is joined to.
        public static void Charge(string id, System.Action<bool> done)
        {
            if (Test) done(Application.internetReachability != NetworkReachability.NotReachable);
            else BSPurchases.Buy(id, done);
        }

        /// What is in the pack, but for its five balls: those come once its coins are in the counter (BSUIShop.Buy).
        public static void Give(Pack p)
        {
            BSGameManager.Instance.ClaimChest(p.Coins, 0, p.Rocket, p.Deal != null ? "deal_" + p.Deal : "purchase_" + p.Id);
            foreach (var power in new[] { BSPower.Wand, BSPower.Giant, BSPower.Unlimited })
                if (p.Of(power) > 0) BSPowers.Add(power, p.Of(power));
            if (p.LifeMinutes > 0) BSGameManager.Instance.AddEndlessLives(p.LifeMinutes);
        }
    }
}
