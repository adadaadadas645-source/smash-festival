using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// Every coin that comes in or goes out, with where from or what for, kept on the phone and sent to our server in batches
    /// (POST /me/coins; the owner's page /admin/coins): level wins, balloon chests, the Duck Race, the Jump Race, the lists'
    /// prizes, purchases and deals, videos, "Continue?", powers, lives. Each one is numbered, so one sent twice counts once.
    /// Nothing here changes the coins; it only writes them down (BSGameManager.Coins calls Note).
    public static class BSCoinLog
    {
        [Serializable] class E { public int i, d, b, l; public long t; public string s; }
        [Serializable] class Q { public int next = 1; public List<E> e = new List<E>(); }
        [Serializable] class Body { public E[] events; }

        const string Key = "bs_coin_log";
        const int Keep = 600, Batch = 200;
        static Q _q;
        static string _why;
        static bool _sending;
        static float _sentAt = -9999f;

        static Q Now
        {
            get
            {
                if (_q != null) return _q;
                try { _q = JsonUtility.FromJson<Q>(PlayerPrefs.GetString(Key, "")); }
                catch (ArgumentException) { _q = null; }
                _q ??= new Q();
                _q.e ??= new List<E>();
                return _q;
            }
        }

        /// What the next change of the coins is for ("level_win", "balloon", "continue", …).
        public static void Because(string why) => _why = why;

        public static void Note(int delta, int balance, int level)
        {
            var q = Now;
            string why = _why ?? "other";
            _why = null;
            q.e.Add(new E { i = q.next++, d = delta, b = balance, l = level, t = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), s = why });
            if (q.e.Count > Keep) q.e.RemoveRange(0, q.e.Count - Keep);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(q));
        }

        /// Sends what is waiting (at most one batch a call, at most once in 20 seconds unless told now).
        public static void Send(bool now = false)
        {
            if (_sending || Now.e.Count == 0 || (!now && Time.realtimeSinceStartup - _sentAt < 20f)) return;
            BSBackend.Run(SendNow());
        }

        static IEnumerator SendNow()
        {
            _sending = true;
            _sentAt = Time.realtimeSinceStartup;
            var q = Now;
            int count = Mathf.Min(Batch, q.e.Count);
            var batch = q.e.GetRange(0, count);
            int last = batch[batch.Count - 1].i;
            bool ok = false;
            yield return BSBackend.PostCoins(JsonUtility.ToJson(new Body { events = batch.ToArray() }), good => ok = good);
            _sending = false;
            if (!ok) yield break;
            q.e.RemoveAll(x => x.i <= last);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(q));
            PlayerPrefs.Save();
            if (q.e.Count > 0) Send(true);
        }
    }
}
