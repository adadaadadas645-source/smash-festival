using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The screen between the home page and a level, and the card that sells a game without ads.
    public partial class BSUIController
    {
        public const float LevelScreenSeconds = 1.5f;

        RectTransform _loadLogo;
        Text _loadLevel;
        Image _loadFill;
        float _loadClock;
        GameObject _noAds, _noAdsBadge;

        // ---------------------------------------------------------------- on the way to a level

        void BuildLevelScreen(Transform root)
        {
            _loadingScreen = MakeGroup(root, "LoadingScreen");
            _loadingScreen.AddComponent<Image>().color = new Color(0.02f, 0.20f, 0.62f);
            // Until its own picture is made, the home page's stands in.
            var pic = Fest("loading_bg");
            MakeCoverBg(_loadingScreen.transform, pic != null ? "loading_bg" : "bg_home", pic != null ? pic.rect.width / pic.rect.height : 851f / 1849f);

            var logo = Fest("logo_festival");
            if (logo != null)
            {
                _loadLogo = MakeArt(_loadingScreen.transform, "Logo", "Festival/logo_festival", Color.white).rectTransform;
                Center(_loadLogo, new Vector2(0.5f, 0.79f), Vector2.zero, new Vector2(860f, 560f));
            }
            else
            {
                var name = MakeTxt(_loadingScreen.transform, "Logo", "Smash Festival", 108, new Color(1f, 0.86f, 0.15f));
                _loadLogo = name.rectTransform;
                Center(_loadLogo, new Vector2(0.5f, 0.79f), Vector2.zero, new Vector2(940f, 180f));
            }

            var foot = new Vector2(0.5f, 0f);
            var tag = MakeBar(_loadingScreen.transform, "LevelTag", "ui_level_tag");
            Center(tag.rectTransform, foot, new Vector2(0f, 372f), new Vector2(440f, 124f));
            _loadLevel = MakeTxt(tag.transform, "Txt", "", 60, Color.white);
            Stretch(_loadLevel.rectTransform, 0, 6, 0, 0);

            var rim = MakePanel(_loadingScreen.transform, "Bar", _pillSprite, new Color(1f, 0.76f, 0.10f));
            Center(rim.rectTransform, foot, new Vector2(0f, 236f), new Vector2(700f, 72f));
            var well = MakePanel(rim.transform, "Well", _pillSprite, new Color(0.02f, 0.10f, 0.40f));
            Stretch(well.rectTransform, 7, 7, 7, 7);
            _loadFill = MakePanel(well.transform, "Fill", _pillSprite, new Color(0.30f, 0.92f, 0.20f));
            _loadFill.rectTransform.anchorMin = Vector2.zero;
            _loadFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        void ReadyLevelScreen(int level)
        {
            _loadClock = 0f;
            _loadLevel.text = "Level " + level;
            TickLevelScreen();
        }

        void TickLevelScreen()
        {
            if (_loadingScreen == null || _loadFill == null) return;
            if (_loadingScreen.activeSelf) _loadClock += Time.deltaTime;
            float k = Mathf.Clamp01(_loadClock / (LevelScreenSeconds + LoadingFade));
            _loadFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.09f, 1f, 1f - (1f - k) * (1f - k)), 1f);
            _loadFill.rectTransform.offsetMin = new Vector2(5f, 5f);
            _loadFill.rectTransform.offsetMax = new Vector2(-5f, -5f);
            _loadLogo.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(_loadClock * 5f));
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

        void OpenNoAds() => OpenCard(_noAds);

        void BuyNoAds()
        {
            if (!BSStore.Test) { ShowToast("Purchases are coming soon!"); return; }
            BSStore.GiveNoAds();
            CloseCard(_noAds);
            _noAdsBadge.SetActive(false);
            ShowGift("badge_remove_ads", "Ads Removed!");
        }
    }
}
