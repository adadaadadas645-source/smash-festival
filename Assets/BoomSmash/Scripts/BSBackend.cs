using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BoomSmash
{
    /// The game's talk with its server (KingdomBackend, /api/v1/smash-festival). The game never waits for it: levels
    /// passed, a new name and prizes taken are kept on the phone and sent when there is a connection, in the order below.
    /// The server counts every point itself; the game only says which level it has passed.
    public partial class BSBackend : MonoBehaviour
    {
        [Serializable] public class Row { public int rank, points; public string name, avatar; public bool me; }
        [Serializable] public class Place { public int rank, points; }
        [Serializable] public class Prize { public int coins, rockets, lifeMinutes; public bool cup; }
        [Serializable] public class Cups { public int first, second, third; }
        [Serializable] public class Board { public Row[] rows; public Place me; public string country; public double endsInMs; [NonSerialized] public float At; [NonSerialized] public DateTime Ends; }
        [Serializable] public class Month { public string month; public Row[] rows; }
        [Serializable] public class ChampionList { public string country; public Month[] months; [NonSerialized] public float At; }
        /// A prize waiting: `kind` "week" or "month", `period` which one, `scope` "world" or "country".
        [Serializable] public class Waiting { public string kind, period, scope; public int place, points; public Prize prize; }
        [Serializable] public class DuckResult { public string race; public int place, points; public Prize prize; public Row[] rows; }
        [Serializable] public class Duck { public string race; public Row[] rows; public DuckResult result; }
        [Serializable] class Player { public string playerId, country, username, name, avatar; public int passed; public Cups cups; }
        [Serializable] class Signed { public string token; public Player player; }
        [Serializable] class Me { public Player player; public Waiting[] prizes; }
        [Serializable] class Won { public int passed, week, month; }
        /// How a level won moved the player up one list: from which place to which, and the points before it.
        public class Climb { public string kind; public bool country; public Board board; public int from, to, was; }
        [Serializable] class RegisterBody { public string deviceSecret, name, avatar, locale; public int passed; }
        [Serializable] class TokenBody { public string playerId, deviceSecret; }
        [Serializable] class ProfileBody { public string name, avatar; }
        [Serializable] class WinsBody { public int passed; public int[] firstTry; }
        [Serializable] class AccountBody { public string username, password, deviceSecret; }
        [Serializable] class Made { public Player player; }
        [Serializable] class ClaimBody { public string kind, period, race; }

        const string Live = "https://smash-backend-3056.onrender.com/api/v1/smash-festival";
        const string SecretKey = "bs_sf_secret", IdKey = "bs_sf_id", TokenKey = "bs_sf_token", PassedKey = "bs_sf_passed", FirstKey = "bs_sf_first",
            ProfileKey = "bs_sf_profile", CountryKey = "bs_sf_country", CupsKey = "bs_sf_cups", DuckKey = "bs_sf_duck", TakenKey = "bs_sf_taken", ClaimsKey = "bs_sf_claims", MarkKey = "bs_sf_mark2_";
        const float Fresh = 15f;

        static BSBackend _it;
        static readonly Dictionary<string, Board> Boards = new Dictionary<string, Board>();
        static readonly Dictionary<string, ChampionList> Lists = new Dictionary<string, ChampionList>();
        static readonly List<Waiting> Prizes = new List<Waiting>();
        static Duck _duck;
        static Won _won; // the player's points as the server last counted them
        static DateTime _wonAt;

        /// In the editor the real server is never called: only one named in the "bs_server" pref, while testing.
        static string Root
        {
            get
            {
#if UNITY_EDITOR
                return PlayerPrefs.GetString("bs_server", "");
#else
                return Live;
#endif
            }
        }

        /// Two letters, or "" while the server has not said.
        public static string Country => PlayerPrefs.GetString(CountryKey, "");
        public static Cups MyCups => Read<Cups>(CupsKey);
        /// The race as last heard; null before the first answer.
        public static Duck Race => _duck ??= Read<Duck>(DuckKey);

        static T Read<T>(string key) where T : class
        {
            string s = PlayerPrefs.GetString(key, "");
            try { return s.Length > 0 ? JsonUtility.FromJson<T>(s) : null; }
            catch (ArgumentException) { return null; }
        }

        bool _signing, _syncing, _again;
        float _meAt = -9999f;
        string _raceAsked;

        public static void Begin()
        {
            // Levels passed before the server was there count on the lasting list, not as this week's points.
            if (!PlayerPrefs.HasKey(PassedKey)) PlayerPrefs.SetInt(PassedKey, Passed);
            BSUIController.NameNewPlayer();
            BSConsent.Begin();
            if (_it != null || Root.Length == 0) return;
            var go = new GameObject("Backend");
            DontDestroyOnLoad(go);
            _it = go.AddComponent<BSBackend>();
            _it.Sync();
            _it.StartCoroutine(_it.AskAds());
            _it.StartCoroutine(_it.AskVersion());
            _it.StartCoroutine(_it.AskLevelBalls());
            _it.StartCoroutine(BSLevelPatches.Loop());
            BSEconomy.Ask(true);
            BSCoinLog.Send(true);
            _it.StartCoroutine(BSHomeEvents.Loop());
            _it.StartCoroutine(BSPush.Register());
            TellLeft();
        }

        /// The ads' ids and numbers, once a launch; until they come nothing is shown.
        IEnumerator AskAds()
        {
            string json = null;
            yield return Send("GET", "/config/ads/" + (Application.platform == RuntimePlatform.Android ? "android" : "ios"), null, null, (code, text) => { if (code == 200) json = text; });
            BSAds.Told(json);
        }

        /// A coroutine of something without a game object of its own (BSPush).
        public static void Run(IEnumerator e)
        {
            if (_it != null) _it.StartCoroutine(e);
        }

        /// The phone's push token to our server (BSPush); `done` says whether it was kept.
        /// A GET to our server, with the player's token when there is one (the answer may differ for testers).
        public static IEnumerator Fetch(string path, Action<long, string> done)
        {
            if (_it == null) { done(0, null); yield break; }
            string token = PlayerPrefs.GetString(TokenKey, "");
            yield return _it.Send("GET", path, null, token.Length > 0 ? token : null, done);
        }

        /// A POST to our server with the player's token; true when it took it.
        public static IEnumerator PostJson(string path, string body, Action<bool> done)
        {
            if (_it == null) { done(false); yield break; }
            yield return _it.Call("POST", path, body, _ => done(true), _ => done(false));
        }

        /// The coins' ledger (BSCoinLog): true when our server has it.
        public static IEnumerator PostCoins(string body, Action<bool> done)
        {
            if (_it == null) { done(false); yield break; }
            yield return _it.Call("POST", "/me/coins", body, _ => done(true), _ => done(false));
        }

        public static void PushToken(string token, string env, Action<bool> done)
        {
            if (_it == null) { done(false); return; }
            string body = "{\"token\":\"" + token + "\",\"env\":\"" + env + "\"}";
            _it.StartCoroutine(_it.Call("POST", "/me/push", body, _ => done(true), _ => done(false)));
        }

        float _levelBallsAt = -9999f;

        /// Who decides a level's balls, and with the mechanism off every level's (BSLevelBalls): at every launch and every
        /// return to the game, five minutes apart at most.
        IEnumerator AskLevelBalls()
        {
            if (Time.realtimeSinceStartup - _levelBallsAt < 300f) yield break;
            _levelBallsAt = Time.realtimeSinceStartup;
            string json = null;
            yield return Send("GET", "/config/levels", null, null, (code, text) => { if (code == 200) json = text; });
            if (json == null) _levelBallsAt = -9999f;
            BSLevelBalls.Told(json);
        }

        static int Passed => Mathf.Max(0, PlayerPrefs.GetInt("bs_level", 1) - 1);

        /// Closed from the game itself: the reminders are set as when it goes to the background.
        void OnApplicationQuit() => BSNotifications.OnLeave();

        void OnApplicationPause(bool away)
        {
            if (away) BSNotifications.OnLeave();
            else BSNotifications.OnReturn();
            // Was the account opened on another phone meanwhile?
            if (!away && Username.Length > 0) _meAt = -9999f;
            if (!away) AskVersionAgain();
            if (!away) StartCoroutine(AskLevelBalls());
            if (!away) BSLevelPatches.Soon();
            if (!away) BSEconomy.Ask();
            if (!away) BSHomeEvents.Soon();
            if (away) BSCoinLog.Send(true);
            Sync();
        }

        // ------------------------------------------------------------------ What the game tells

        /// The player's own level was passed (it is saved already).
        public static void LevelWon(int level, bool firstTry)
        {
            if (firstTry)
            {
                string was = PlayerPrefs.GetString(FirstKey, "");
                PlayerPrefs.SetString(FirstKey, was.Length == 0 ? level.ToString() : was + "," + level);
                PlayerPrefs.Save();
            }
            if (_it != null) _it.Sync();
        }

        public static void ProfileChanged()
        {
            if (_it != null) _it.Sync();
        }

        // ------------------------------------------------------------------ How the player plays (our server's skill.ts)

        [Serializable] public class PowersUsed { public int rocket, wand, giant, unlimited; }
        [Serializable] public class LevelEnd
        {
            /// Balls given on top as a present (the first levels): not counted as part of the deal when the player is measured.
            [NonSerialized] public int gift;
            public int level, ballsGiven, ballsLeft, extraBalls, shots, hits, blocksTotal, blocksLeft, videoContinues, coinContinues, tryNo, difficulty, coins;
            public bool won, quit;
            /// Dealt from our server's written table with the mechanism off (BSLevelBalls): no measure of how they play.
            public bool @fixed;
            public PowersUsed powers;
            public float seconds, factor;
        }
        [Serializable] class Plan { public float factor = 1f, rate; public int n; }
        [Serializable] class PlanAnswer { public Plan plan; }

        const string FactorKey = "bs_ball_factor", RateKey = "bs_shot_rate";

        /// The balls of the next levels are their own times this (0.6 to 1.15), learnt after every level; 1 at first.
        public static float BallFactor => Mathf.Clamp(PlayerPrefs.GetFloat(FactorKey, 1f), MinFactor, MaxFactor);
        // Our server may set these and the ones below (BSEconomy.Balls); the game's own: 0.6 to 1.15.
        public static float MinFactor => BSEconomy.B.minFactor;
        public static float MaxFactor => BSEconomy.B.maxFactor;
        /// Blocks a shot of this player clears, on average; 0 until known.
        public static float ShotRate => Mathf.Max(0f, PlayerPrefs.GetFloat(RateKey, 0f));

        /// Wins with this share of the balls in hand are just right: a ball or two to spare, "I nearly had it".
        static float TargetSpare => Mathf.Clamp(BSEconomy.B.targetSpare, 0f, 0.5f);
        /// A loss teaches the factor only when at least this share of its shots met the table (BSGameManager.CountHit).
        static float AimLearn => Mathf.Clamp01(BSEconomy.B.aimLearn);

        /// A level finished (won, or given up out of balls). The very next level is dealt from it at once, here on the phone and also
        /// without a connection: the balls this player really needed on the last levels, plus a little to spare. Our server keeps every
        /// result too (to look at), and its average of the blocks a shot.
        public static void LevelResult(LevelEnd end)
        {
            float began = BSPerf.Now;
            BSCoinLog.Send();
            Learn(end);
            BSPerf.Took("learn balls", began);
            if (_it == null) return;
            _it.StartCoroutine(_it.Call("POST", "/levels/result", JsonUtility.ToJson(end), json =>
            {
                var plan = JsonUtility.FromJson<PlanAnswer>(json)?.plan;
                if (plan == null || plan.rate <= 0f) return;
                PlayerPrefs.SetFloat(RateKey, plan.rate);
                PlayerPrefs.Save();
            }, _ => { }));
        }

        const string LeftKey = "bs_left_level";

        /// The level being played, noted down when the app goes to the background: should it never come back, that is where the
        /// player left (null: nothing is open). Told by TellLeft at the next start.
        public static void NoteLeft(LevelEnd end)
        {
            if (end == null) { PlayerPrefs.DeleteKey(LeftKey); return; }
            end.quit = true;
            PlayerPrefs.SetString(LeftKey, JsonUtility.ToJson(end));
        }

        /// A level left in the middle: only for our own page of where players get stuck. It teaches nothing (Learn) and nobody
        /// waits for it; without a connection it is kept and told at the next start.
        public static void LeftLevel(LevelEnd end)
        {
            NoteLeft(end);
            TellLeft();
        }

        static void TellLeft()
        {
            string left = PlayerPrefs.GetString(LeftKey, "");
            if (_it == null || left.Length == 0) return;
            _it.StartCoroutine(_it.Call("POST", "/levels/result", left, _ => Told(), code => { if (code == 400) Told(); }));

            // Not one noted down since.
            void Told() { if (PlayerPrefs.GetString(LeftKey, "") == left) PlayerPrefs.DeleteKey(LeftKey); }
        }

        /// The factor of the next level: the balls this level would have needed to be won with about 8% to spare, as a share of
        /// the level's own, and the factor goes most of the way there (half a step after a single loss, so that one bad level
        /// does not undo what came before). Balls added after running out and powers used (two balls each) count as needed.
        static void Learn(LevelEnd e)
        {
            if (e.@fixed)
            {
                BSPerf.Log($"SKILL level {e.level} {(e.won ? "won" : "lost")}: balls written by our server, nothing learnt");
                return;
            }
            // Lost with balls fired away from the table (fewer than AimLearn of the shots met a piece or an obstacle): the
            // pieces left say nothing of how hard the level was for them, so the balls of the next levels are not raised for it.
            if (!e.won && e.shots > 0 && e.hits / (float)e.shots < AimLearn)
            {
                BSPerf.Log($"SKILL level {e.level} lost: only {e.hits}/{e.shots} shots met the table, nothing learnt");
                return;
            }
            float given = Mathf.Max(1, e.ballsGiven - e.gift), dealt = e.factor > 0f ? e.factor : 1f;
            int powers = e.powers == null ? 0 : e.powers.rocket + e.powers.wand + e.powers.giant + e.powers.unlimited;
            float aim;
            if (e.won)
            {
                float used = e.ballsGiven - e.ballsLeft + e.extraBalls + BSEconomy.B.powerBalls * powers;
                aim = dealt * Mathf.Max(1f, used) / given / (1f - TargetSpare);
            }
            else
            {
                // Lost: by how much of the table was left, more balls.
                float left = Mathf.Clamp01(e.blocksLeft / (float)Mathf.Max(1, e.blocksTotal));
                aim = dealt * (1f + left + BSEconomy.B.loseExtra);
            }
            aim = Mathf.Clamp(aim, MinFactor, MaxFactor);
            float was = BallFactor, now = was + (aim - was) * Mathf.Clamp01(e.won ? BSEconomy.B.learnWin : BSEconomy.B.learnLose);
            now = Mathf.Round(Mathf.Clamp(now, MinFactor, MaxFactor) * 100f) / 100f;
            // Learnt from the very first level on (Dec 23 2026): the first ten too are dealt by it (BSGameManager.DealBalls).
            PlayerPrefs.SetFloat(FactorKey, now);
            if (e.shots > 0)
            {
                float rate = (e.blocksTotal - e.blocksLeft) / (float)e.shots, known = ShotRate;
                PlayerPrefs.SetFloat(RateKey, Mathf.Round((known > 0f ? known + 0.2f * (rate - known) : rate) * 100f) / 100f);
            }
            PlayerPrefs.Save();
            BSPerf.Log($"SKILL level {e.level} {(e.won ? "won" : "lost")}: {e.ballsLeft}/{e.ballsGiven} left, aim x{aim:0.00}, balls x{was:0.00} -> x{now:0.00}");
        }

        // ------------------------------------------------------------------ Prizes

        static bool IsTaken(string id) => Array.IndexOf(PlayerPrefs.GetString(TakenKey, "").Split(' '), id) >= 0;

        /// The ended race whose result was not looked at yet, or null.
        public static DuckResult RaceEnded
        {
            get
            {
                var r = Race?.result;
                return r == null || string.IsNullOrEmpty(r.race) || r.rows == null || r.rows.Length == 0 || IsTaken("duck:" + r.race) ? null : r;
            }
        }

        public static Waiting NextPrize
        {
            get
            {
                foreach (var p in Prizes) if (!IsTaken(p.kind + ":" + p.period)) return p;
                return null;
            }
        }

        public static void Take(DuckResult r) => Take("duck", r.race);

        public static void Take(Waiting w)
        {
            if (w.prize.cup)
            {
                var c = MyCups ?? new Cups();
                if (w.place == 1) c.first++;
                else if (w.place == 2) c.second++;
                else c.third++;
                PlayerPrefs.SetString(CupsKey, JsonUtility.ToJson(c));
            }
            Take(w.kind, w.period);
        }

        /// Marked here at once, so it is never given twice; the server hears of it when it can.
        static void Take(string kind, string period)
        {
            string id = kind + ":" + period;
            var taken = new List<string>(PlayerPrefs.GetString(TakenKey, "").Split(' ')) { id };
            if (taken.Count > 30) taken.RemoveRange(0, taken.Count - 30);
            PlayerPrefs.SetString(TakenKey, string.Join(" ", taken).Trim());
            PlayerPrefs.SetString(ClaimsKey, (PlayerPrefs.GetString(ClaimsKey, "") + " " + id).Trim());
            PlayerPrefs.Save();
            if (_it != null) _it.Sync();
        }

        // ------------------------------------------------------------------ Sending, one thing after another

        void Sync()
        {
            if (_held) return;
            if (_syncing) { _again = true; return; }
            StartCoroutine(SyncRoutine());
        }

        IEnumerator SyncRoutine()
        {
            _syncing = true;
            float wait = 15f;
            while (true)
            {
                _again = false;
                bool ok = true, more = false;

                string profile = BSUIController.MyName + "\n" + BSUIController.MyAvatar;
                if (HasPlayer && PlayerPrefs.GetString(ProfileKey, "") != profile)
                    yield return Call("PATCH", "/me", JsonUtility.ToJson(new ProfileBody { name = BSUIController.MyName, avatar = BSUIController.MyAvatar }), _ =>
                    {
                        PlayerPrefs.SetString(ProfileKey, profile);
                        Stale();
                    }, code => ok = code != 0 && code < 500);

                int passed = Passed;
                if (ok && passed > PlayerPrefs.GetInt(PassedKey, 0))
                    yield return Call("POST", "/wins", JsonUtility.ToJson(new WinsBody { passed = passed, firstTry = FirstTries().ToArray() }), json =>
                    {
                        _won = JsonUtility.FromJson<Won>(json);
                        _wonAt = DateTime.UtcNow;
                        int taken = _won.passed;
                        PlayerPrefs.SetInt(PassedKey, taken);
                        PlayerPrefs.SetString(FirstKey, string.Join(",", FirstTries().FindAll(n => n > taken)));
                        // Levels won offline are taken little by little.
                        more = taken < passed;
                        Stale();
                    }, _ => ok = false);

                while (ok && PlayerPrefs.GetString(ClaimsKey, "").Length > 0)
                {
                    string id = PlayerPrefs.GetString(ClaimsKey, "").Split(' ')[0];
                    var part = id.Split(':');
                    var body = new ClaimBody { kind = part[0], period = part[1], race = part[1] };
                    bool told = false;
                    yield return Call("POST", part[0] == "duck" ? "/duck/claim" : "/prizes/claim", JsonUtility.ToJson(body), _ => told = true, code => told = code >= 400 && code < 429);
                    if (!told) { ok = false; break; }
                    string all = PlayerPrefs.GetString(ClaimsKey, "");
                    PlayerPrefs.SetString(ClaimsKey, all.Length > id.Length ? all.Substring(id.Length + 1) : "");
                }

                if (ok) yield return SendSave(good => ok = good);

                string race = BSDuckRace.Id;
                if (ok && (Time.realtimeSinceStartup - _meAt > 600f || _raceAsked != race))
                {
                    yield return Call("GET", "/me", null, json =>
                    {
                        var me = JsonUtility.FromJson<Me>(json);
                        Keep(me.player);
                        Prizes.Clear();
                        if (me.prizes != null) Prizes.AddRange(me.prizes);
                        _meAt = Time.realtimeSinceStartup;
                    }, _ => ok = false);
                    if (ok) yield return AskRace(good => ok = good);
                    if (ok) _raceAsked = race;
                }
                PlayerPrefs.Save();

                if (_held) break;
                if (_again) continue;
                if (ok && !more) break;
                if (ok) wait = 15f;
                for (float t = 0f; t < wait && !_again; t += Time.unscaledDeltaTime) yield return null;
                if (!ok) wait = Mathf.Min(wait * 2f, 300f);
            }
            _syncing = false;
        }

        static List<int> FirstTries()
        {
            var list = new List<int>();
            foreach (var s in PlayerPrefs.GetString(FirstKey, "").Split(',')) if (int.TryParse(s, out int n)) list.Add(n);
            if (list.Count > 900) list.RemoveRange(0, list.Count - 900);
            return list;
        }

        static void Stale()
        {
            foreach (var b in Boards.Values) b.At = -9999f;
        }

        static void Keep(Player p)
        {
            if (p == null) return;
            if (!string.IsNullOrEmpty(p.country)) PlayerPrefs.SetString(CountryKey, p.country);
            if (!string.IsNullOrEmpty(p.username)) TakeName(p.username);
            // While a prize taken is still to be told, the cups here are ahead of the server's.
            if (p.cups != null && PlayerPrefs.GetString(ClaimsKey, "").Length == 0) PlayerPrefs.SetString(CupsKey, JsonUtility.ToJson(p.cups));
        }

        // ------------------------------------------------------------------ Asking

        /// The list if it was heard before (null otherwise); `heard` is called when a newer one comes, with false when none could.
        public static Board BoardOf(string kind, bool country, Action<bool> heard)
        {
            string key = kind + "&scope=" + (country ? "country" : "world");
            Boards.TryGetValue(key, out var b);
            // Last week's or last month's list is not shown as the new one's.
            if (b != null && DateTime.UtcNow >= b.Ends) b = null;
            if (_it == null) heard(false);
            else if (b == null || Time.realtimeSinceStartup - b.At > Fresh)
                _it.StartCoroutine(_it.Call("GET", "/boards?kind=" + key, null, json =>
                {
                    var got = JsonUtility.FromJson<Board>(json);
                    got.At = Time.realtimeSinceStartup;
                    got.Ends = kind == "all" ? DateTime.MaxValue : DateTime.UtcNow.AddMilliseconds(Math.Max(1000.0, got.endsInMs));
                    if (kind == "all")
                    {
                        // Levels passed, shown as the stars they gave.
                        if (got.rows != null) foreach (var r in got.rows) r.points = BSStars.Of(r.points);
                        if (got.me != null) got.me.points = BSStars.Of(got.me.points);
                    }
                    Settle(got, kind);
                    Boards[key] = got;
                    if (got.me != null && got.me.rank > 0) PlayerPrefs.SetString(MarkKey + key, got.Ends.Ticks + " " + got.me.rank + " " + got.me.points);
                    if (!string.IsNullOrEmpty(got.country)) PlayerPrefs.SetString(CountryKey, got.country);
                    heard(true);
                }, _ => heard(false)));
            return b;
        }

        /// The server's lists may be some seconds old: the player's row is put where the points just won take it.
        static void Settle(Board b, string kind)
        {
            if (_won == null || b.rows == null || b.me == null || b.me.rank <= 0) return;
            if (kind == "week" && (b.Ends - _wonAt).TotalDays > 7.0) return;
            if (kind == "month" && b.Ends.AddHours(-1).Month != _wonAt.Month) return;
            int points = kind == "all" ? BSStars.Of(_won.passed) : kind == "week" ? _won.week : _won.month;
            var rows = new List<Row>(b.rows);
            int at = rows.FindIndex(r => r.me);
            if (at < 0 || rows[at].points >= points) return;
            var me = rows[at];
            rows.RemoveAt(at);
            me.points = points;
            int to = rows.FindIndex(r => r.points < points);
            rows.Insert(to < 0 ? rows.Count : to, me);
            for (int i = 0; i < rows.Count; i++) rows[i].rank = i + 1;
            b.rows = rows.ToArray();
            b.me = new Place { rank = me.rank, points = points };
        }

        /// After a level won: `done` gets the list in which the player rose the most, or null when in none (or nothing was heard).
        public static void AfterWin(bool country, int stars, Action<Climb> done)
        {
            if (_it == null || Application.internetReachability == NetworkReachability.NotReachable) done(null);
            else _it.StartCoroutine(_it.AskClimb(country && Country.Length > 0, stars, done));
        }

        IEnumerator AskClimb(bool country, int stars, Action<Climb> done)
        {
            // The server has to have the win first.
            for (float t = 0f; t < 12f && PlayerPrefs.GetInt(PassedKey, 0) < Passed; t += Time.unscaledDeltaTime) yield return null;
            if (PlayerPrefs.GetInt(PassedKey, 0) < Passed) { done(null); yield break; }
            string[] kinds = { "week", "month", "all" };
            var found = new Climb[3];
            int waiting = 3;
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                string key = kinds[n] + "&scope=" + (country ? "country" : "world"), mark = PlayerPrefs.GetString(MarkKey + key, "");
                if (Boards.TryGetValue(key, out var old)) old.At = -9999f;
                BoardOf(kinds[n], country, ok =>
                {
                    waiting--;
                    if (ok) found[n] = ClimbIn(Boards[key], mark, stars);
                    if (found[n] == null) return;
                    found[n].kind = kinds[n];
                    found[n].country = country;
                });
            }
            for (float t = 0f; t < 12f && waiting > 0; t += Time.unscaledDeltaTime) yield return null;
            Climb best = null;
            foreach (var c in found) if (c != null && (best == null || c.from - c.to > best.from - best.to)) best = c;
            done(best);
        }

        /// `mark`: the place and points of the list as heard before ("ends rank points"); `gain`: what the level gave.
        static Climb ClimbIn(Board b, string mark, int gain)
        {
            if (b?.rows == null || b.me == null || b.me.rank <= 0) return null;
            int was = Mathf.Max(0, b.me.points - gain), from = 0;
            var part = mark.Split(' ');
            // A mark of another week or month says nothing about this one.
            if (part.Length == 3 && long.TryParse(part[0], out long ends) && Math.Abs(ends - b.Ends.Ticks) < TimeSpan.TicksPerHour)
            {
                from = int.Parse(part[1]);
                was = int.Parse(part[2]);
            }
            if (was >= b.me.points) return null;
            // Others may have passed the player since: the place is also counted from the list itself.
            if (Array.Exists(b.rows, r => r.me))
            {
                int above = 1;
                foreach (var r in b.rows) if (!r.me && (was == 0 || r.points > was)) above++;
                from = Mathf.Max(from, above);
            }
            return from > b.me.rank ? new Climb { board = b, from = from, to = b.me.rank, was = was } : null;
        }

        public static ChampionList ChampionsOf(bool country, Action<bool> heard)
        {
            string key = country ? "country" : "world";
            Lists.TryGetValue(key, out var c);
            if (_it == null) heard(false);
            else if (c == null || Time.realtimeSinceStartup - c.At > 600f)
                _it.StartCoroutine(_it.Call("GET", "/champions?scope=" + key, null, json =>
                {
                    var got = JsonUtility.FromJson<ChampionList>(json);
                    got.At = Time.realtimeSinceStartup;
                    Lists[key] = got;
                    heard(true);
                }, _ => heard(false)));
            return c;
        }

        public static void RefreshRace(Action<bool> heard)
        {
            if (_it == null) heard(false);
            else _it.StartCoroutine(_it.AskRace(heard));
        }

        /// The race on the phone is over: how it ended is asked for.
        public static void RaceChanged()
        {
            if (_it != null && _it._raceAsked != null && _it._raceAsked != BSDuckRace.Id) _it.Sync();
        }

        IEnumerator AskRace(Action<bool> heard) => Call("GET", "/duck", null, json =>
        {
            _duck = JsonUtility.FromJson<Duck>(json);
            PlayerPrefs.SetString(DuckKey, json);
            heard(true);
        }, _ => heard(false));

        /// A purchase's receipt looked at by the server; `bad` hears 0 when it could not be reached.
        public static IEnumerator Verify(string body, bool apple, Action<string> good, Action<long> bad)
        {
            if (_it == null) bad(0);
            else yield return _it.Call("POST", apple ? "/purchases/ios/verify" : "/purchases/verify", body, good, bad);
        }

        // ------------------------------------------------------------------ The wire

        static bool HasPlayer => PlayerPrefs.GetString(IdKey, "").Length > 0;

        IEnumerator Call(string method, string path, string body, Action<string> good, Action<long> bad)
        {
            for (int turn = 0; ; turn++)
            {
                if (PlayerPrefs.GetString(TokenKey, "").Length == 0)
                {
                    long no = 0;
                    yield return SignIn(code => no = code);
                    if (PlayerPrefs.GetString(TokenKey, "").Length == 0) { _answer = null; bad(no); yield break; }
                }
                string text = null;
                long status = 0;
                yield return Send(method, path, body, PlayerPrefs.GetString(TokenKey, ""), (s, t) => { status = s; text = t; });
                if (status == 401 && CodeOf(text) == "session_replaced") { Moved(); bad(status); yield break; }
                if (status == 401 && turn == 0) { PlayerPrefs.DeleteKey(TokenKey); continue; }
                if (status >= 200 && status < 300) good(text);
                else { _answer = text; bad(status); }
                yield break;
            }
        }

        /// A new player the first time; after that the same one, by the secret only this phone has.
        IEnumerator SignIn(Action<long> bad)
        {
            while (_signing) yield return null;
            if (PlayerPrefs.GetString(TokenKey, "").Length > 0) yield break;
            _signing = true;
            string secret = PlayerPrefs.GetString(SecretKey, "");
            if (secret.Length != 64)
            {
                secret = NewSecret();
                PlayerPrefs.SetString(SecretKey, secret);
                PlayerPrefs.Save();
            }
            for (int turn = 0; turn < 2; turn++)
            {
                bool known = HasPlayer;
                string profile = BSUIController.MyName + "\n" + BSUIController.MyAvatar;
                string body = known
                    ? JsonUtility.ToJson(new TokenBody { playerId = PlayerPrefs.GetString(IdKey), deviceSecret = secret })
                    : JsonUtility.ToJson(new RegisterBody { deviceSecret = secret, name = BSUIController.MyName, avatar = BSUIController.MyAvatar, passed = PlayerPrefs.GetInt(PassedKey, 0), locale = System.Globalization.CultureInfo.CurrentCulture.Name });
                long status = 0;
                string text = null;
                yield return Send("POST", known ? "/auth/token" : "/auth/register", body, null, (s, t) => { status = s; text = t; });
                if (status >= 200 && status < 300)
                {
                    var got = JsonUtility.FromJson<Signed>(text);
                    PlayerPrefs.SetString(IdKey, got.player.playerId);
                    PlayerPrefs.SetString(TokenKey, got.token);
                    if (!known) PlayerPrefs.SetString(ProfileKey, profile);
                    Keep(got.player);
                    PlayerPrefs.Save();
                    break;
                }
                // The server does not know this player any more: a new one, with what was passed so far.
                if (known && status == 401)
                {
                    if (CodeOf(text) == "session_replaced") { Moved(); bad(status); break; }
                    ForgetPlayer();
                    continue;
                }
                bad(status);
                break;
            }
            _signing = false;
        }

        static string NewSecret()
        {
            var bytes = new byte[32];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        IEnumerator Send(string method, string path, string body, string token, Action<long, string> done)
        {
            using var r = new UnityWebRequest(Root + path, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 40 };
            if (body != null)
            {
                r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                r.SetRequestHeader("Content-Type", "application/json");
            }
            if (token != null) r.SetRequestHeader("Authorization", "Bearer " + token);
            r.SetRequestHeader("X-App-Version", Application.version);
            r.SetRequestHeader("X-Platform", Application.platform == RuntimePlatform.IPhonePlayer ? "iOS" : Application.platform.ToString());
            float asked = Time.realtimeSinceStartup;
            yield return r.SendWebRequest();
            bool heard = r.result == UnityWebRequest.Result.Success || r.result == UnityWebRequest.Result.ProtocolError;
            BSPerf.Log($"NET {method} {path.Split('?')[0]} {r.responseCode} {(Time.realtimeSinceStartup - asked) * 1000f:0} ms {r.downloadedBytes} B{(r.result == UnityWebRequest.Result.Success ? "" : " " + r.error)}");
            done(heard ? r.responseCode : 0, heard ? r.downloadHandler.text : null);
        }
    }
}
