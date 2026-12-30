using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The screen between the home page and a level, and the card that sells a game without ads.
    public partial class BSUIController
    {
        public const float LevelScreenSeconds = 2.5f; // was 1.5: a second longer (Dec 26 2026)

        GameObject _noAds, _noAdsBadge;

        // ---------------------------------------------------------------- the game opens

        GameObject _splash;

        /// The picture the phone shows while the game starts stays a moment longer, then clears to the home page.
        void BuildSplash(Transform root)
        {
            var pic = Fest("splash_bg");
            if (!TermsAccepted) ShowNow(_consent);
            if (pic == null) return;
            _splash = MakeGroup(root, "Splash");
            _splash.AddComponent<Image>().color = new Color(0.02f, 0.20f, 0.62f);
            // On a tablet the same part of it as on the iPad's launch screen (Settings/splash_ipad.png): the ball and what it breaks.
            var fit = MakeCoverBg(_splash.transform, "splash_bg", pic.rect.width / pic.rect.height).GetComponent<BSCoverFit>();
            fit.Focus = 1674f / 2755f;
            fit.Window = 1608f / 2755f;
            fit.Fit();
            StartCoroutine(ClearSplash());
        }

        System.Collections.IEnumerator ClearSplash()
        {
            for (float t = 0f; t < 0.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) yield return null;
            // The balloon's tall page is made behind the still picture: made at the first tap, it held the screen for a moment.
            if (_balWorld == null && _balPage != null) BuildBalloonWorld();
            for (float t = 0f; t < 0.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) yield return null;
            var g = Group(_splash);
            g.blocksRaycasts = false;
            for (float t = 0f; t < 0.35f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                g.alpha = 1f - t / 0.35f;
                yield return null;
            }
            Destroy(_splash);
            _splash = null;
        }

        // ---------------------------------------------------------------- on the way to a level

        void BuildLevelScreen(Transform root)
        {
            _loadingScreen = MakeGroup(root, "LoadingScreen");
            _loadingScreen.AddComponent<Image>().color = new Color(0.02f, 0.20f, 0.62f);
            // Until its own picture is made, the home page's stands in.
            var pic = Fest("loading_bg");
            MakeCoverBg(_loadingScreen.transform, pic != null ? "loading_bg" : "bg_home", pic != null ? pic.rect.width / pic.rect.height : 851f / 1849f);
        }

        // ---------------------------------------------------------------- without ads

        void BuildNoAds(Transform root)
        {
            _noAdsBadge = _menuRoot.transform.Find("NoAdsBadge").gameObject;
            _noAdsBadge.SetActive(!BSStore.NoAds);

            var card = TitledCard(root, "NoAds", "Remove Ads", 1260f, out _noAds);
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_noAds));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            var frame = MakePanel(card, "Frame", Fest("ui_offer_panel"), Color.white);
            Place(frame.rectTransform, TopMid, new Vector2(0f, -136f), new Vector2(770f, 640f));
            bool made = Fest("noads_hero") != null;
            if (!made) Center(MakeArt(frame.transform, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.45f, 0.9f)).rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 600f));
            var hero = MakeArt(frame.transform, "Hero", made ? "Festival/noads_hero" : "Festival/badge_remove_ads", Color.white);
            Center(hero.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, made ? new Vector2(720f, 590f) : new Vector2(400f, 400f));

            NoAdsLine(card, -838f, "No ads between levels, forever!");
            NoAdsLine(card, -924f, "Gift videos stay, only if you want them.");

            var buy = MakeBarBtn(card, "Buy", "btn_green_large", BSStore.NoAdsPrice, 60, BuyNoAds);
            Center(buy.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 166f), new Vector2(600f, 172f));
            SharpLabel(buy.GetComponentInChildren<Text>(), new Vector2(560f, 140f), Vector2.zero);
        }

        /// Behind the settings' "Restore Purchases" (Apple asks for a way to get Remove Ads back on a new phone).
        IEnumerator RestoreRun()
        {
            bool? answered = BSStore.Test ? true : (bool?)null;
            ShowBusy(true);
            if (!BSStore.Test) BSPurchases.Restore(ok => answered = ok);
            for (float t = 0f; t < 12f && answered == null; t += Time.unscaledDeltaTime) yield return null;
            // Remove Ads that came back is looked at by our server first; with nothing bought there is nothing to wait for.
            for (float t = 0f; t < 8f && answered == true && !BSStore.NoAds && BSPurchases.CheckingNoAds; t += Time.unscaledDeltaTime) yield return null;
            ShowBusy(false);
            ShowToast(BSStore.NoAds ? "Purchases restored!" : answered == true ? "Nothing to restore." : "Could not restore. Try again.");
        }

        void NoAdsLine(Transform card, float y, string text)
        {
            var tick = MakeArt(card, "Tick", "Festival/icon_check", Color.white);
            Center(tick.rectTransform, TopMid, new Vector2(-338f, y), new Vector2(66f, 66f));
            var line = MakeTxt(card, "Line", text, 36, Color.white, TextAnchor.MiddleLeft);
            Center(line.rectTransform, TopMid, new Vector2(48f, y), new Vector2(680f, 64f));
            line.resizeTextForBestFit = true;
            line.resizeTextMinSize = 24;
            line.resizeTextMaxSize = 36;
        }

        void OpenNoAds() => OpenNoAds("Remove Ads");

        /// The same card under another title when it opens by itself after the day's ads ("Tired of Ads?").
        void OpenNoAds(string title)
        {
            if (BSStore.NoAds) return;
            _noAds.transform.Find("Panel/TitlePlate/Title").GetComponent<Text>().text = title;
            _noAds.transform.Find("Panel/Buy").GetComponentInChildren<Text>().text = BSStore.NoAdsPrice;
            OpenCard(_noAds);
        }

        void BuyNoAds()
        {
            BSStore.Charge(BSStore.NoAdsId, paid =>
            {
                if (!paid) { ShowBuyFailed(BuyNoAds); return; }
                BSStore.GiveNoAds();
                CloseCard(_noAds);
                _noAdsBadge.SetActive(false);
                ShowGift("badge_remove_ads", "Ads Removed!");
            });
        }
    }
}
