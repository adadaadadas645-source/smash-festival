using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// What the owner puts on this player's home page from our server (GET /me/home; the owner's page /admin/home): a deal of
    /// the campaign, opened by itself as the Welcome Deal is, or a page opened by itself (the shop, a list, the champions, the
    /// balloon, the Duck Race, the Jump Race, Remove Ads, lives). One at a time, at a quiet moment on the home page only (no
    /// coins flying, no balloon climbing, no card or ad), each once: our server is told when it was shown.
    public static class BSHomeEvents
    {
        [Serializable] public class Ev { public string id, kind, deal, page; public int hours; public double end; }
        [Serializable] class Answer { public bool success; public Ev[] events; }

        static readonly List<Ev> Waiting = new List<Ev>();
        static readonly HashSet<string> Done = new HashSet<string>();
        static float _askedAt = -9999f, _shownAt = -9999f;
        static bool _now = true;

        public static void Soon() => _now = true;

        public static IEnumerator Loop()
        {
            var wait = new WaitForSecondsRealtime(1f);
            float still = 0f;
            for (;;)
            {
                yield return wait;
                var gm = BSGameManager.Instance;
                var ui = gm != null ? gm.UI : null;
                if (gm == null || ui == null || gm.State != BSGameState.Menu) { still = 0f; continue; }
                if (_now || Time.realtimeSinceStartup - _askedAt > 120f)
                {
                    _now = false;
                    _askedAt = Time.realtimeSinceStartup;
                    BSEconomy.Ask(); // this player's shop may have changed too
                    yield return Ask(gm.CurrentLevel);
                }
                if (Waiting.Count == 0 || Time.realtimeSinceStartup - _shownAt < 20f) { still = 0f; continue; }
                still = ui.FreeForReview ? still + 1f : 0f;
                if (still < 3f) continue;
                still = 0f;
                var e = Waiting[0];
                Waiting.RemoveAt(0);
                Done.Add(e.id);
                _shownAt = Time.realtimeSinceStartup;
                bool shown = ui.ShowHomeEvent(e);
                BSPerf.Log($"HOME EVENT {e.id} {e.kind} {e.deal}{e.page}: {(shown ? "shown" : "could not be shown here")}");
                // Told either way: one this version cannot show would otherwise come back every time.
                BSBackend.Run(BSBackend.PostJson("/me/home/seen", "{\"id\":\"" + e.id + "\"}", _ => { }));
            }
        }

        static IEnumerator Ask(int level)
        {
            string text = null;
            yield return BSBackend.Fetch("/me/home?level=" + level, (code, t) => { if (code == 200) text = t; });
            Answer a = null;
            try { if (text != null) a = JsonUtility.FromJson<Answer>(text); }
            catch (ArgumentException) { }
            if (a?.events == null) yield break;
            Waiting.Clear();
            double now = DateTimeOffset.UtcNow.ToUnixTimeSeconds() * 1000.0;
            foreach (var e in a.events) if (e != null && !string.IsNullOrEmpty(e.id) && !Done.Contains(e.id) && e.end > now) Waiting.Add(e);
        }
    }

    public partial class BSUIController
    {
        /// A Jump Race (in its own folder) opens its page here when it is there.
        partial void FeatureOpenPage(string page, ref bool done);

        /// Our server's home page event (BSHomeEvents); false when it cannot be shown in this version or at this level.
        public bool ShowHomeEvent(BSHomeEvents.Ev e)
        {
            if (e.kind == "deal")
            {
                if (!BSCampaign.Force(e.deal, e.hours <= 0 ? 24 : e.hours) || BSCampaign.Current == null) return false;
                RefreshCampaign();
                OpenCampaign(true);
                return true;
            }
            switch (e.page)
            {
                case "shop": OpenShop(); return true;
                case "rank": SelectTab(2); ShowRank(2, false); return true;
                case "champions": SelectTab(2); ShowRank(2, true); return true;
                case "balloon": OpenBalloon(); return true;
                case "duck": if (!BSDuckRace.Open) return false; OpenCup(); return true;
                case "noads": if (BSStore.NoAds) return false; OpenNoAds(); return true;
                case "lives": OpenLives(); return true;
                default:
                    bool done = false;
                    FeatureOpenPage(e.page, ref done);
                    return done;
            }
        }
    }
}
