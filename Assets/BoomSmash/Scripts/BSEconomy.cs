using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// The economy as our server says (GET /config/economy; the owner's page /admin/economy): lives, the measure's cuts,
    /// "Continue?", what each shop product and home page deal gives, the balloon's chests and the Duck Race's prizes. Every
    /// value below is what the game had written in it, kept until the server has answered once, and whenever an answer is
    /// missing or unreadable. The last answer is kept on the phone. Asked at opening and on coming back (once a minute).
    public static class BSEconomy
    {
        [Serializable] public class Lives { public int max = 5, minutes = 30; }
        [Serializable] public class Cut { public float maxPower = 0.10f, maxCoin = 0.10f, max = 0.14f, buyer = 0.5f; }
        [Serializable] public class Cont { public int coinBalls = 5, coinCost = 900, coinCostAgain = 1900; public bool video; public int videoBalls = 3; }
        [Serializable] public class Goods { public string id, key; public int coins, lifeMinutes, balls, rocket, wand, giant, unlimited; }
        [Serializable] public class Kind { public int type, notches, notchesBig; public float mass = 1f; }
        [Serializable] public class Pieces { public float sturdiness = 1.12f, notchStep = 0.10f, jarBreak = 20f; public Kind[] types; }
        [Serializable] public class Extra { public int level, balls; }
        /// Every setting of the measure that deals a level's balls (BSGameManager.DealBalls, BSBackend.Learn, BSLevelBalls.Bonus);
        /// the values here are the game's own (1.10).
        [Serializable]
        public class Balls
        {
            public float minFactor = 0.6f, maxFactor = 1.15f, targetSpare = 0.08f, learnWin = 0.6f, learnLose = 0.5f, loseExtra = 0.1f, aimLearn = 0.6f;
            public int powerBalls = 2, minBalls = 5;
            public bool capToFile = true;
            public int[] firstBalls = { 6, 6, 6, 8, 9, 11, 8, 12, 12, 15 };
            public float firstFloor = 0.85f;
            public int firstLostBalls = 3, giftLevels = 6, giftBalls = 5, earlyLevels = 15, earlyBalls = 16;
            public Extra[] extra = { new Extra { level = 15, balls = 4 } };
            public float lost2Factor = 1f, lost3Factor = 1.1f;
            public float powerCutPer = 0.03f, coinCutBase = 0.03f, coinCutPer1000 = 0.02f;
            public int powerCutFree = 2;
            public int bonusFrom = 8, bonusPer = 4, bonusMax = 6;
            public float aimFull = 0.8f, aimHalf = 0.6f;
        }

        [Serializable] class Answer
        {
            public bool success;
            public Lives lives = new Lives();
            public Cut cut = new Cut();
            public Cont @continue = new Cont();
            public Goods[] packs, deals;
            public int[] balloon, duck;
            public Pieces pieces;
            public string music = "music_game";
            public Balls balls;
            public string continueFirst = "", favorite = "";
        }

        const string KeptKey = "bs_economy";
        static Answer _a;
        static float _askedAt = -9999f;
        static bool _asking;

        static Answer Now
        {
            get
            {
                if (_a != null) return _a;
                _a = Read(PlayerPrefs.GetString(KeptKey, "")) ?? new Answer();
                Apply(_a);
                return _a;
            }
        }

        static Answer Read(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var a = JsonUtility.FromJson<Answer>(json);
                return a != null && a.success ? a : null;
            }
            catch (ArgumentException) { return null; }
        }

        static readonly Balls OwnBalls = new Balls();

        /// The measure's settings: our server's, each kept within sense, or the game's own.
        public static Balls B
        {
            get
            {
                var b = Now.balls;
                if (b == null) return OwnBalls;
                if (_checked == b) return b;
                b.minFactor = Mathf.Clamp(b.minFactor, 0.2f, 1f);
                b.maxFactor = Mathf.Clamp(b.maxFactor, b.minFactor, 3f);
                b.minBalls = Mathf.Clamp(b.minBalls, 1, 50);
                if (b.firstBalls == null || b.firstBalls.Length == 0) b.firstBalls = OwnBalls.firstBalls;
                b.extra ??= new Extra[0];
                b.bonusPer = Mathf.Max(1, b.bonusPer);
                _checked = b;
                return b;
            }
        }
        static Balls _checked;

        public static int ExtraBalls(int level)
        {
            foreach (var e in B.extra) if (e != null && e.level == level) return Mathf.Clamp(e.balls, 0, 50);
            return 0;
        }

        /// "Continue?"'s first offer our server chose for this player ("" : by what is left on the table, as always).
        public static string ContinueFirst => Now.continueFirst ?? "";

        /// The game's music our server chose: music_game (as always), music_game2 or music_game3, when the game has it.
        public static string Music => string.IsNullOrEmpty(Now.music) ? "music_game" : Now.music;

        public static int MaxLives => Mathf.Clamp(Now.lives?.max ?? 5, 1, 20);
        public static int LifeSeconds => Mathf.Clamp(Now.lives?.minutes ?? 30, 1, 1440) * 60;

        public static float MaxPowerCut => Mathf.Clamp(Now.cut?.maxPower ?? 0.10f, 0f, 0.5f);
        public static float MaxCoinCut => Mathf.Clamp(Now.cut?.maxCoin ?? 0.10f, 0f, 0.5f);
        public static float MaxCut => Mathf.Clamp(Now.cut?.max ?? 0.14f, 0f, 0.5f);
        public static float BuyerCut => Mathf.Clamp01(Now.cut?.buyer ?? 0.5f);

        public static int CoinBalls => Mathf.Clamp(Now.@continue?.coinBalls ?? 5, 1, 20);
        public static int CoinCost => Mathf.Max(0, Now.@continue?.coinCost ?? 900);
        public static int CoinCostAgain => Mathf.Max(0, Now.@continue?.coinCostAgain ?? 1900);
        /// "Continue?" offers a video too (off: coins only, as in 1.10).
        public static bool Video => Now.@continue != null && Now.@continue.video;
        /// The video's balls; 0: by what is left on the table, three or five.
        public static int VideoBalls => Mathf.Clamp(Now.@continue?.videoBalls ?? 3, 0, 20);

        /// A chest's coins, or the game's own when the server has none.
        public static int Balloon(int chest, int own)
        {
            var b = Now.balloon;
            return b != null && b.Length == BSBalloon.Stops.Length && chest >= 0 && chest < b.Length ? Mathf.Max(0, b[chest]) : own;
        }

        /// The Duck Race's coins for a place (1st, 2nd, 3rd, 4th to 10th), or the game's own.
        public static int Duck(int place, int own)
        {
            var d = Now.duck;
            if (d == null || d.Length != 4 || place < 1 || place > 10) return own;
            return Mathf.Max(0, d[Mathf.Min(place, 4) - 1]);
        }

        // ------------------------------------------------------------------ The pieces (BSSmashObject)

        static Dictionary<int, Kind> _kinds;

        public static float Sturdiness(float own) => Now.pieces != null ? Mathf.Clamp(Now.pieces.sturdiness, 0.5f, 3f) : own;
        public static float NotchStep(float own) => Now.pieces != null ? Mathf.Clamp(Now.pieces.notchStep, 0f, 0.5f) : own;
        public static float JarBreak(float own) => Now.pieces != null ? Mathf.Clamp(Now.pieces.jarBreak, 5f, 60f) : own;

        static Kind KindOf(int type)
        {
            if (_kinds == null)
            {
                _kinds = new Dictionary<int, Kind>();
                if (Now.pieces?.types != null) foreach (var k in Now.pieces.types) _kinds[k.type] = k;
            }
            return _kinds.TryGetValue(type, out var kind) ? kind : null;
        }

        public static bool Notches(int type, bool big, out int notches)
        {
            var k = KindOf(type);
            notches = k == null ? 0 : Mathf.Clamp(big ? k.notchesBig : k.notches, 0, 20);
            return k != null;
        }

        public static float Mass(int type)
        {
            var k = KindOf(type);
            return k == null ? 1f : Mathf.Clamp(k.mass, 0.2f, 5f);
        }

        // ------------------------------------------------------------------ The shop's contents

        struct Own { public int Coins, LifeMinutes, Balls, Rocket, Wand, Giant, Unlimited; }
        static Dictionary<BSStore.Pack, Own> _own;

        static IEnumerable<BSStore.Pack> Every()
        {
            foreach (var p in BSStore.All) yield return p;
            foreach (var d in BSCampaign.Deals) yield return d;
        }

        /// Each pack gets what the server says it gives, else what the game had written for it.
        static void Apply(Answer a)
        {
            if (_own == null)
            {
                _own = new Dictionary<BSStore.Pack, Own>();
                foreach (var p in Every())
                    _own[p] = new Own { Coins = p.Coins, LifeMinutes = p.LifeMinutes, Balls = p.Balls, Rocket = p.Rocket, Wand = p.Wand, Giant = p.Giant, Unlimited = p.Unlimited };
            }
            var packs = new Dictionary<string, Goods>();
            var deals = new Dictionary<string, Goods>();
            if (a.packs != null) foreach (var g in a.packs) if (!string.IsNullOrEmpty(g.id)) packs[g.id] = g;
            if (a.deals != null) foreach (var g in a.deals) if (!string.IsNullOrEmpty(g.key)) deals[g.key] = g;
            foreach (var kv in _own)
            {
                var p = kv.Key;
                Goods g = null;
                if (p.Deal != null) deals.TryGetValue(p.Deal, out g);
                else packs.TryGetValue(p.Id, out g);
                var o = kv.Value;
                p.Coins = g != null ? Mathf.Max(0, g.coins) : o.Coins;
                p.LifeMinutes = g != null ? Mathf.Max(0, g.lifeMinutes) : o.LifeMinutes;
                // A "Continue?" offer always brings balls (that is what it is for).
                p.Balls = g != null ? (o.Balls > 0 ? Mathf.Clamp(g.balls, 1, 50) : 0) : o.Balls;
                p.Rocket = g != null ? Mathf.Max(0, g.rocket) : o.Rocket;
                p.Wand = g != null ? Mathf.Max(0, g.wand) : o.Wand;
                p.Giant = g != null ? Mathf.Max(0, g.giant) : o.Giant;
                p.Unlimited = g != null ? Mathf.Max(0, g.unlimited) : o.Unlimited;
            }
        }

        // ------------------------------------------------------------------ Asking

        public static void Ask(bool force = false)
        {
            if (_asking || (!force && Time.realtimeSinceStartup - _askedAt < 60f)) return;
            BSBackend.Run(AskNow());
        }

        static IEnumerator AskNow()
        {
            _asking = true;
            _askedAt = Time.realtimeSinceStartup;
            string text = null;
            yield return BSBackend.Fetch("/config/economy", (code, t) => { if (code == 200) text = t; });
            _asking = false;
            var a = Read(text);
            // Not reached: asked again on the next chance, after ten seconds at least.
            if (a == null) { _askedAt = Time.realtimeSinceStartup - 50f; yield break; }
            PlayerPrefs.SetString(KeptKey, text);
            _a = a;
            _kinds = null;
            Apply(a);
            BSPerf.Log($"ECONOMY lives {MaxLives}/{LifeSeconds / 60}m, continue {CoinBalls} balls {CoinCost}/{CoinCostAgain}, video {(Video ? "+" + VideoBalls : "off")}, cut {MaxCut:0.00}");
            BSGameManager.Instance?.EconomyChanged();
        }
    }
}
