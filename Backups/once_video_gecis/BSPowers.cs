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
            new Info { Key = "rocket", Name = "Rocket", Hint = "Blast the stack with fireworks!", Icon = "icon_rockets", Title = "title_power_rocket", Unlock = 1, Price = 1800, Pack = 3 },
            new Info { Key = "wand", Name = "Magic Wand", Hint = "Sprinkle magic and clear the topmost pieces!", Icon = "icon_power_wand", Title = "title_power_wand", Unlock = 13, Gift = 2, Price = 800 },
            new Info { Key = "giant", Name = "Giant Ball", Hint = "Fire a big, powerful ball!", Icon = "icon_power_giant", Title = "title_power_giant", Unlock = 19, Gift = 2, Price = 1000 },
            new Info { Key = "unlimited", Name = "Unlimited Balls", Hint = "Unlimited balls for 3 seconds!", Icon = "icon_power_unlimited", Title = "title_power_unlimited", Unlock = 23, Gift = 2, Price = 1500 },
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
            PlayerPrefs.SetInt("bs_met_" + Of(p).Key, 1);
            Add(p, Mathf.Max(0, Of(p).Gift - Count(p)));
        }
    }

    /// Rewarded videos. There is no ad network in the game yet: in the editor and on the simulator a short test screen stands in
    /// for the video; on a phone there is none to show, and nothing is given.
    public static class BSAds
    {
        public static bool Test => Application.isEditor || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SIMULATOR_UDID"));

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
            public string Tag => BSPurchases.Price(Id) ?? Price;
            public int Coins, LifeMinutes, Balls;
            public int Rocket, Wand, Giant, Unlimited;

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
            new Pack { Id = "coins_1000", Title = "1,000", Pile = "coins_small", Coins = 1000, Price = "TRY 119.99" },
            new Pack { Id = "coins_5000", Title = "5,000", Pile = "coins_small", Coins = 5000, Price = "TRY 499.99" },
            new Pack { Id = "coins_10000", Title = "10,000", Pile = "coins_medium", Coins = 10000, Price = "TRY 999.99" },
            new Pack { Id = "coins_25000", Title = "25,000", Pile = "coins_medium", Coins = 25000, Price = "TRY 1999.99" },
            new Pack { Id = "coins_50000", Title = "50,000", Pile = "coins_large", Coins = 50000, Price = "TRY 3499.99" },
            new Pack { Id = "coins_100000", Title = "100,000", Pile = "coins_large", Coins = 100000, Price = "TRY 5999.99" },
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
        public static string NoAdsPrice => BSPurchases.Price(NoAdsId) ?? "TRY 599.99";
        public static bool NoAds => PlayerPrefs.GetInt("bs_no_ads", 0) == 1;

        public static void GiveNoAds()
        {
            PlayerPrefs.SetInt("bs_no_ads", 1);
            PlayerPrefs.Save();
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
            BSGameManager.Instance.ClaimChest(p.Coins, 0, p.Rocket);
            foreach (var power in new[] { BSPower.Wand, BSPower.Giant, BSPower.Unlimited })
                if (p.Of(power) > 0) BSPowers.Add(power, p.Of(power));
            if (p.LifeMinutes > 0) BSGameManager.Instance.AddEndlessLives(p.LifeMinutes);
        }
    }
}
