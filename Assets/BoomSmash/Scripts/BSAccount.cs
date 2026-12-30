using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoomSmash
{
    /// The player's account and the save in the cloud, the way Royal Smash does it: some seconds after anything below
    /// changes, all of it goes to the server; with a username and a password it opens on another phone, and the old phone,
    /// told that its account went there, starts over as a new player.
    public partial class BSBackend
    {
        /// What travels with the player. Sound settings stay with the phone.
        static readonly string[] Numbers =
        {
            "bs_level", "bs_coins", "bs_lives", "bs_streak", "bs_rockets", "bs_no_ads", "bs_buyer",
            "bs_power_wand", "bs_power_giant", "bs_power_unlimited", "bs_met_rocket", "bs_met_wand", "bs_met_giant", "bs_met_unlimited",
            "bs_balloon_id", "bs_balloon_step", "bs_balloon_shown", "bs_balloon_opened", "bs_balloon_intro", "bs_balloon_next", "bs_balloon_new",
            "bs_duck_race", "bs_duck_mine", "bs_duck_step", "bs_duck_unseen", "bs_duck_lost",
            "bs_try_level", "bs_tries", "bs_rise_wins", "bs_rise_turn", "bs_name_ask",
            "bs_ads_day", "bs_ads_mystery", "bs_ads_rocket", "bs_ads_wand", "bs_ads_giant", "bs_ads_unlimited",
            "bs_seen_RankInfo", "bs_seen_CupMultiplierInfo", "bs_seen_BalloonInfo",
        };
        static readonly string[] Words = { "bs_life_timer", "bs_endless_lives", "bs_player_name", "bs_player_avatar", TakenKey };
        const string UsernameKey = "bs_sf_username", RevKey = "bs_sf_save_rev", SentKey = "bs_sf_save_sent";
        const float SaveEvery = 6f;

        /// "" until the player has made an account.
        public static string Username => PlayerPrefs.GetString(UsernameKey, "");
        public static bool Here => _it != null;

        static bool _held; // the save was changed under the running game: nothing goes out until it has started again
        static string _answer; // the last refusal's body
        float _saveIn = SaveEvery;

        static string CodeOf(string answer) => Regex.Match(answer ?? "", "\"error\":\"(\\w+)\"").Groups[1].Value;

        static void TakeName(string username)
        {
            if (Username == username && BSUIController.MyName == username) return;
            PlayerPrefs.SetString(UsernameKey, username);
            PlayerPrefs.SetString("bs_player_name", username);
        }

        // ------------------------------------------------------------------ The save

        void Update()
        {
            if (_held || (_saveIn -= Time.unscaledDeltaTime) > 0f) return;
            _saveIn = SaveEvery;
            if (!_syncing && HasPlayer && Snapshot() != PlayerPrefs.GetString(SentKey, "")) Sync();
        }

        /// {"bs_coins":"1200",…}
        static string Snapshot()
        {
            var s = new StringBuilder("{", 1024);
            void Add(string key, string value)
            {
                if (s.Length > 1) s.Append(',');
                s.Append('"').Append(key).Append("\":\"");
                foreach (char c in value)
                    if (c == '"' || c == '\\') s.Append('\\').Append(c);
                    else if (c < ' ') s.Append("\\u").Append(((int)c).ToString("x4"));
                    else s.Append(c);
                s.Append('"');
            }
            foreach (var k in Numbers) if (PlayerPrefs.HasKey(k)) Add(k, PlayerPrefs.GetInt(k).ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var k in Words) if (PlayerPrefs.HasKey(k)) Add(k, PlayerPrefs.GetString(k));
            return s.Append('}').ToString();
        }

        static long Rev => long.TryParse(PlayerPrefs.GetString(RevKey, "0"), out long n) ? n : 0;

        IEnumerator SendSave(Action<bool> done)
        {
            string keys = Snapshot();
            if (keys == PlayerPrefs.GetString(SentKey, "")) yield break;
            long rev = Rev + 1;
            yield return Call("PUT", "/me/save", "{\"rev\":" + rev + ",\"keys\":" + keys + "}", _ =>
            {
                PlayerPrefs.SetString(RevKey, rev.ToString());
                PlayerPrefs.SetString(SentKey, keys);
            }, code =>
            {
                if (_held) return;
                if (code == 409)
                {
                    // The server has a later one (this phone's count was lost): on from there.
                    var m = Regex.Match(_answer ?? "", "\"rev\":(\\d+)");
                    if (m.Success) PlayerPrefs.SetString(RevKey, m.Groups[1].Value);
                    done(false);
                }
                else if (code == 0 || code == 401 || code == 429 || code >= 500) done(false);
                else PlayerPrefs.SetString(SentKey, keys); // refused as it is: not sent again until it changes
            });
        }

        // ------------------------------------------------------------------ The account

        /// `done` hears null when it is made, or the server's word for what is wrong ("offline" when there was no answer).
        public static void CreateAccount(string username, string password, Action<string> done)
        {
            if (_it == null) { done("offline"); return; }
            _it.StartCoroutine(_it.Call("POST", "/me/account", JsonUtility.ToJson(new AccountBody { username = username, password = password }), json =>
            {
                TakeName(JsonUtility.FromJson<Made>(json).player.username);
                PlayerPrefs.SetString(ProfileKey, BSUIController.MyName + "\n" + BSUIController.MyAvatar);
                PlayerPrefs.Save();
                Stale();
                _it.Sync();
                done(null);
            }, code => done(Why(code))));
        }

        static string Why(long status)
        {
            if (status == 0) return "offline";
            string code = CodeOf(_answer);
            return code.Length > 0 ? code : "failed";
        }

        /// The account opened here, in place of what this phone has; after `done(null)` the game has to Restart.
        public static void RecoverAccount(string username, string password, Action<string> done)
        {
            if (_it == null) { done("offline"); return; }
            _it.StartCoroutine(_it.Recover(username, password, done));
        }

        IEnumerator Recover(string username, string password, Action<string> done)
        {
            // What is being sent now is let through first: it belongs to the player this phone still has.
            for (float t = 0f; t < 10f && _signing; t += Time.unscaledDeltaTime) yield return null;
            string secret = NewSecret();
            long status = 0;
            string text = null;
            yield return Send("POST", "/auth/recover", JsonUtility.ToJson(new AccountBody { username = username, password = password, deviceSecret = secret }), null, (s, t) => { status = s; text = t; });
            if (status < 200 || status >= 300)
            {
                _answer = text;
                done(Why(status));
                yield break;
            }
            Hold();
            var got = JsonUtility.FromJson<Signed>(text);
            Wipe();
            foreach (Match m in Regex.Matches(text, "\"(bs_\\w+)\":(\"(?:[^\"\\\\]|\\\\.)*\")"))
            {
                string key = m.Groups[1].Value, value = JsonUtility.FromJson<Word>("{\"s\":" + m.Groups[2].Value + "}").s;
                if (Array.IndexOf(Words, key) >= 0) PlayerPrefs.SetString(key, value);
                else if (Array.IndexOf(Numbers, key) >= 0 && int.TryParse(value, out int n)) PlayerPrefs.SetInt(key, n);
            }
            // The save may be a level behind what the server has counted.
            if (PlayerPrefs.GetInt("bs_level", 1) <= got.player.passed) PlayerPrefs.SetInt("bs_level", got.player.passed + 1);
            PlayerPrefs.SetString(SecretKey, secret);
            PlayerPrefs.SetString(IdKey, got.player.playerId);
            PlayerPrefs.SetString(TokenKey, got.token);
            PlayerPrefs.SetInt(PassedKey, got.player.passed);
            var rev = Regex.Match(text, "\"rev\":(\\d+)");
            PlayerPrefs.SetString(RevKey, rev.Success ? rev.Groups[1].Value : "0");
            if (!PlayerPrefs.HasKey("bs_player_avatar")) PlayerPrefs.SetString("bs_player_avatar", got.player.avatar);
            Keep(got.player);
            PlayerPrefs.SetString(ProfileKey, BSUIController.MyName + "\n" + BSUIController.MyAvatar);
            PlayerPrefs.Save();
            done(null);
        }

        [Serializable] class Word { public string s; }

        /// The player and all that is theirs gone for good, here and on the server; after `done(null)` the game has to Restart.
        public static void DeleteAccount(Action<string> done)
        {
            if (_it == null) { done("offline"); return; }
            _it.StartCoroutine(_it.Call("DELETE", "/me", null, _ =>
            {
                Hold();
                Wipe();
                PlayerPrefs.Save();
                done(null);
            }, code => done(Why(code))));
        }

        /// The account was opened on another phone: it plays there now, and this one starts over.
        void Moved()
        {
            if (_held) return;
            Hold();
            Wipe();
            PlayerPrefs.Save();
            BSGameManager.Instance.UI.AccountMoved();
        }

        static void Hold()
        {
            _held = true;
            // Answers still on their way would be written into the new save (whoever calls this has nothing left to wait for).
            if (_it != null) _it.StopAllCoroutines();
            // It still has the old coins and level in mind, and would write them over the new ones.
            if (BSGameManager.Instance != null) BSGameManager.Instance.enabled = false;
        }

        /// The server's part of it: whoever signs in next is someone new.
        static void ForgetPlayer()
        {
            foreach (var k in new[] { IdKey, TokenKey, UsernameKey, RevKey, SentKey }) PlayerPrefs.DeleteKey(k);
        }

        static void Wipe()
        {
            ForgetPlayer();
            foreach (var k in Numbers) PlayerPrefs.DeleteKey(k);
            foreach (var k in Words) PlayerPrefs.DeleteKey(k);
            foreach (var k in new[] { SecretKey, PassedKey, FirstKey, ProfileKey, CountryKey, CupsKey, DuckKey, ClaimsKey }) PlayerPrefs.DeleteKey(k);
            foreach (var kind in new[] { "all", "week", "month" })
                foreach (var scope in new[] { "world", "country" }) PlayerPrefs.DeleteKey(MarkKey + kind + "&scope=" + scope);
        }

        /// The game from its beginning, on the save as it is now.
        public static void Restart()
        {
            if (_it != null) Destroy(_it.gameObject);
            _it = null;
            _duck = null;
            _won = null;
            _held = false;
            Boards.Clear();
            Lists.Clear();
            Prizes.Clear();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
