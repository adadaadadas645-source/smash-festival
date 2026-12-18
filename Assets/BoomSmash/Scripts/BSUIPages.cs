using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Settings page, shop page, lives popup, shared navigation bar and toast.
    public partial class BSUIController
    {
        // Fill these in to make the matching settings buttons open a page ("mailto:..." also works).
        const string SupportUrl = "mailto:iammustafakucukkoc@gmail.com?subject=Smash%20Festival%20Support";

        const int LivesRefillCost = 900;

        Text _shopCoinsTxt;
        Image[] _toggleBgs;
        Image[] _toggleIcons;
        GameObject _livesPopup;
        GameObject _livesTimerRow;
        Text _livesNumTxt;
        Text _livesInfoTxt;
        Text _livesTimerTxt;
        int _lastLifeSeconds = -1;
        CanvasGroup _toast;
        Text _toastTxt;
        Coroutine _toastRoutine;

        // ------------------------------------------------------------------ Shared pieces

        Image MakeHeader(Transform page, string title, UnityEngine.Events.UnityAction onClose)
        {
            var header = MakeArt(page, "Header", "Festival/ui_header", Color.white, false);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = Vector2.zero;
            header.rectTransform.sizeDelta = new Vector2(0f, 300f);
            var txt = MakeTxt(header.transform, "Title", title, 76, Color.white);
            Place(txt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(600f, 100f));
            if (onClose != null)
            {
                var close = MakeArtBtn(header.transform, "Close", "btn_close", onClose);
                Place(close.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-30f, 54f), new Vector2(112f, 112f));
            }
            return header;
        }

        GameObject MakePage(Transform root, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            Stretch(go.GetComponent<RectTransform>());
            MakeCoverBg(go.transform, "bg_page", 852f / 1846f);
            return go;
        }

        /// Places by centre point: anchor + offset, pivot in the middle.
        static void Center(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            Place(rt, anchor, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
        }

        /// A button's price drawn at twice its size and shown at half, with a dark green edge: sharp on any screen, and when the
        /// button is pressed and grows.
        void SharpLabel(Text t, Vector2 box, Vector2 at)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = box * 2f;
            rt.anchoredPosition = at + new Vector2(0f, 3f);
            rt.localScale = Vector3.one * 0.5f;
            t.fontSize *= 2;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = t.fontSize / 2;
            t.resizeTextMaxSize = t.fontSize;
            var edge = t.GetComponent<Outline>() ?? t.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.04f, 0.30f, 0.07f, 1f);
            edge.effectDistance = new Vector2(3f, -3f);
            var shade = t.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(0.02f, 0.18f, 0.04f, 0.75f);
            shade.effectDistance = new Vector2(0f, -5f);
        }

        Button MakeBarBtn(Transform parent, string name, string sprite, string label, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var img = MakeBar(parent, name, sprite);
            var btn = img.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi("tap");
                onClick?.Invoke();
            });
            if (!string.IsNullOrEmpty(label))
                Stretch(MakeTxt(img.transform, "Label", label, fontSize, Color.white).rectTransform, 12, 8, 12, 0);
            if (sprite.Contains("green") || sprite.Contains("red") || sprite.Contains("purple") || sprite.Contains("gray"))
                img.gameObject.AddComponent<BSSharpLabels>();
            return btn;
        }

        // ------------------------------------------------------------------ Settings

        void BuildSettingsPage(Transform root)
        {
            _settingsPopup = MakePage(root, "SettingsPage");
            var page = _settingsPopup.transform;
            MakeHeader(page, "Settings", () => ClosePage(_settingsPopup));

            var panel = MakePanel(page, "Toggles", Fest("ui_settings_panel"), Color.white);
            panel.rectTransform.anchorMin = new Vector2(0f, 1f);
            panel.rectTransform.anchorMax = new Vector2(1f, 1f);
            panel.rectTransform.pivot = new Vector2(0.5f, 1f);
            panel.rectTransform.anchoredPosition = new Vector2(0f, -350f);
            panel.rectTransform.sizeDelta = new Vector2(-72f, 340f);
            BSMaxWidth.Limit(panel.rectTransform, 1080f);

            _toggleBgs = new Image[3];
            _toggleIcons = new Image[3];
            MakeToggle(panel.transform, 0, 0.19f, "Music", "icon_music", a => a.MusicOn = !a.MusicOn, a => a.MusicOn);
            MakeToggle(panel.transform, 1, 0.50f, "Sound", "icon_sound", a => a.SoundOn = !a.SoundOn, a => a.SoundOn);
            MakeToggle(panel.transform, 2, 0.81f, "Vibration", "icon_vibration", a => a.HapticsOn = !a.HapticsOn, a => a.HapticsOn);

            BuildSettingsRows(page);

            _settingsPopup.SetActive(false);
        }

        static GameObject MakeGroup(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            return go;
        }

        void MakeToggle(Transform parent, int index, float x, string label, string icon, Action<BSAudioManager> flip, Func<BSAudioManager, bool> which)
        {
            var txt = MakeTxt(parent, label, label, 42, Color.white);
            Center(txt.rectTransform, new Vector2(x, 1f), new Vector2(0f, -66f), new Vector2(280f, 56f));
            var bg = MakeArt(parent, label + "Btn", "Festival/btn_toggle_on", Color.white);
            Center(bg.rectTransform, new Vector2(x, 1f), new Vector2(0f, -196f), new Vector2(172f, 172f));
            var ic = MakeArt(bg.transform, "Icon", "Festival/" + icon, Color.white);
            ic.raycastTarget = false;
            Center(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(100f, 100f));
            _toggleBgs[index] = bg;
            _toggleIcons[index] = ic;

            bg.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                var a = BSAudioManager.Instance;
                if (a == null) return;
                flip(a);
                a.ApplySettings();
                a.PlayUi(which(a) ? "toggleOn" : "toggleOff");
                RefreshSettingsToggles();
            });
        }

        void OpenSettings()
        {
            RefreshSettingsToggles();
            FitSettingsRows();
            OpenPage(_settingsPopup);
        }

        void RefreshSettingsToggles()
        {
            var a = BSAudioManager.Instance;
            if (a == null) return;
            SetToggle(0, a.MusicOn);
            SetToggle(1, a.SoundOn);
            SetToggle(2, a.HapticsOn);
        }

        void SetToggle(int i, bool on)
        {
            _toggleBgs[i].sprite = Fest(on ? "btn_toggle_on" : "btn_toggle_off");
            _toggleIcons[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.5f);
        }

        void OpenLink(string url)
        {
            if (string.IsNullOrEmpty(url)) ShowToast("Coming soon!");
            else Application.OpenURL(url);
        }

        // ------------------------------------------------------------------ Shop

        void BuildShopPage(Transform root)
        {
            _shopPopup = MakePage(root, "ShopPage");
            var page = _shopPopup.transform;
            _shopBack = page.GetChild(0).gameObject;
            var shade = MakePanel(page, "Shade", null, new Color(0f, 0.02f, 0.10f, 0.80f), false);
            Stretch(shade.rectTransform);
            _shopShade = shade.gameObject;
            _shopShade.SetActive(false);

            var view = new GameObject("Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            view.transform.SetParent(page, false);
            view.GetComponent<Image>().color = Color.clear;
            _shopView = view.GetComponent<RectTransform>();
            Stretch(_shopView, 0, 184, 0, 296);
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view.transform, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            var scroll = view.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.GetComponent<RectTransform>();
            scroll.horizontal = false;

            _shopContent = content;
            FillShop();

            var header = MakeHeader(page, "Shop", CloseShopOver);
            _shopHead = header.rectTransform;
            _shopClose = header.transform.Find("Close").gameObject;
            _shopClose.SetActive(false);
            var pill = MakeBar(header.transform, "CoinPill", "ui_counter");
            Place(pill.rectTransform, new Vector2(0f, 0f), new Vector2(46f, 72f), new Vector2(226f, 76f));
            var coin = MakeArt(pill.transform, "CoinIc", "Festival/icon_coin", Color.white);
            coin.raycastTarget = false;
            Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(-18f, 0f), new Vector2(96f, 96f));
            _shopCoinsTxt = MakeTxt(pill.transform, "CoinTxt", "0", 38, Color.white);
            Stretch(_shopCoinsTxt.rectTransform, 80, 0, 12, 0);

            _shopPopup.SetActive(false);
        }

        static readonly Vector2 TopMid = new Vector2(0.5f, 1f);

        float AddRibbon(Transform content, float y, string sprite, string label)
        {
            var img = MakeArt(content, "Ribbon", "Festival/" + sprite, Color.white);
            img.raycastTarget = false;
            Place(img.rectTransform, TopMid, new Vector2(0f, -y), new Vector2(820f, 164f));
            Stretch(MakeTxt(img.transform, "Txt", label, 58, Color.white).rectTransform, 0, sprite == "ui_ribbon_gold" ? 34 : 18, 0, 0);
            return y + 164f + 26f;
        }

        float AddBundle(Transform content, float y, string pile, string amount, string rockets, string hours, string title, string price, string second, UnityEngine.Events.UnityAction onBuy)
        {
            const float w = 930f, h = 482f;
            var card = MakeArt(content, title, "Festival/ui_bundle_card", Color.white, false);
            Place(card.rectTransform, TopMid, new Vector2(0f, -y), new Vector2(w, h));
            var tl = new Vector2(0f, 1f);

            var glow = MakeArt(card.transform, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.45f, 0.85f));
            glow.raycastTarget = false;
            Center(glow.rectTransform, tl, new Vector2(238f, -146f), new Vector2(270f, 270f));
            var coins = MakeArt(card.transform, "Coins", "Festival/" + pile, Color.white);
            coins.raycastTarget = false;
            float pileW = pile == "coins_large" ? 350f : (pile == "coins_medium" ? 310f : 260f);
            Center(coins.rectTransform, tl, new Vector2(238f, -140f), new Vector2(pileW, 196f));
            var amt = MakeTxt(card.transform, "Amount", amount, 62, Navy, TextAnchor.MiddleCenter, false);
            Center(amt.rectTransform, tl, new Vector2(238f, -274f), new Vector2(380f, 70f));

            if (rockets != null) AddTile(card.transform, 552f, "icon_rockets", rockets);
            if (second != null) AddTile(card.transform, 772f, second, hours);

            var name = MakeTxt(card.transform, "Title", title, 50, Color.white, TextAnchor.MiddleLeft);
            Center(name.rectTransform, tl, new Vector2(270f, -388f), new Vector2(410f, 80f));
            var buy = MakeBarBtn(card.transform, "Buy", "btn_price", price, 54, onBuy);
            Center(buy.GetComponent<RectTransform>(), tl, new Vector2(692f, -388f), new Vector2(372f, 110f));
            SharpLabel(buy.GetComponentInChildren<Text>(), new Vector2(340f, 90f), Vector2.zero);
            return y + h + 26f;
        }

        void AddTile(Transform card, float x, string icon, string label)
        {
            var tile = MakePanel(card, "Tile", Fest("ui_reward_tile"), Color.white);
            tile.pixelsPerUnitMultiplier = 2f;
            tile.raycastTarget = false;
            Center(tile.rectTransform, new Vector2(0f, 1f), new Vector2(x, -170f), new Vector2(204f, 248f));
            var ic = MakeArt(tile.transform, "Icon", "Festival/" + icon, Color.white);
            ic.raycastTarget = false;
            Center(ic.rectTransform, TopMid, new Vector2(0f, -98f), new Vector2(146f, 146f));
            var txt = MakeTxt(tile.transform, "Txt", label, 46, Navy, TextAnchor.MiddleCenter, false);
            Center(txt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(190f, 56f));
        }

        float AddRow(Transform content, float y, string icon, string amount, string price, UnityEngine.Events.UnityAction onBuy, bool coinPrice = false)
        {
            const float w = 930f, h = 166f;
            var row = MakeBar(content, amount, "ui_coin_row");
            Place(row.rectTransform, TopMid, new Vector2(0f, -y), new Vector2(w, h));
            var left = new Vector2(0f, 0.5f);
            var ic = MakeArt(row.transform, "Icon", "Festival/" + icon, Color.white);
            ic.raycastTarget = false;
            Center(ic.rectTransform, left, new Vector2(126f, 6f), new Vector2(176f, 128f));
            var txt = MakeTxt(row.transform, "Amount", amount, 62, Navy, TextAnchor.MiddleLeft, false);
            Center(txt.rectTransform, left, new Vector2(386f, 6f), new Vector2(310f, 80f));
            var buy = MakeBarBtn(row.transform, "Buy", "btn_price", price, 54, onBuy);
            Center(buy.GetComponent<RectTransform>(), left, new Vector2(714f, 6f), new Vector2(372f, 110f));
            var label = buy.GetComponentInChildren<Text>();
            if (!coinPrice) SharpLabel(label, new Vector2(340f, 90f), Vector2.zero);
            if (coinPrice)
            {
                SharpLabel(label, new Vector2(220f, 90f), new Vector2(47f, 0f));
                var coin = MakeArt(buy.transform, "Coin", "Festival/icon_coin", Color.white);
                coin.raycastTarget = false;
                Center(coin.rectTransform, left, new Vector2(96f, 2f), new Vector2(68f, 68f));
            }
            return y + h + 18f;
        }

        void OpenShop() => SelectTab(0);

        GameObject _shopClose;
        bool _shopOver;
        int _shopPlace;

        /// Buying something, at a card or at the shop over it: the level waits.
        public bool Shopping => _shopOver || _powerBuy.activeSelf;

        /// The same shop laid over whatever is open, a level too: no bar below, a cross above that leads back to where the player was.
        void OpenShopOver()
        {
            if (_shopOver) return;
            _shopOver = true;
            FillShop();
            _shopContent.anchoredPosition = Vector2.zero;
            _shopClose.SetActive(true);
            _shopView.offsetMin = Vector2.zero;
            _shopPlace = _shopPopup.transform.GetSiblingIndex();
            _shopPopup.transform.SetSiblingIndex(_giftLayer.transform.GetSiblingIndex() - 1);
            // What it opens over goes first: "Continue?" falls away, a power's card closes. The table stays in sight behind.
            _shopBack.SetActive(false);
            _shopShade.SetActive(!_failPopup.activeSelf); // that one's shade is there already
            _shopHead.anchoredPosition = new Vector2(0f, 420f);
            _shopPopup.SetActive(false);
            _shopFromCard = _powerBuy.activeSelf;
            if (_shopFromCard) CloseCard(_powerBuy);
            if (_failPopup.activeSelf) RunFail(FailFalls(() => StartCoroutine(ShopComes())));
            else StartCoroutine(ShopComes());
        }

        GameObject _shopBack, _shopShade;
        RectTransform _shopHead;
        bool _shopFromCard, _shopMoving;

        /// Its header drops from above, the shelves slide in from the right.
        IEnumerator ShopComes()
        {
            if (!_shopOver) yield break;
            _shopMoving = true;
            float wide = ((RectTransform)_shopPopup.transform.parent).rect.width + 60f;
            _shopView.anchoredPosition = new Vector2(wide, _shopView.anchoredPosition.y);
            FadeIn(_shopPopup, 0.08f);
            BSAudioManager.Instance?.PlayUi("popupOpen");
            for (float t = 0f; t < 0.42f && _shopOver; t += Step())
            {
                SlideShop(wide * (1f - Land((t - 0.06f) / 0.34f, 0.7f)), 420f * (1f - Land(t / 0.20f, 0.6f)));
                yield return null;
            }
            _shopMoving = false;
            if (_shopOver) SlideShop(0f, 0f);
        }

        void SlideShop(float x, float headUp)
        {
            _shopView.anchoredPosition = new Vector2(x, _shopView.anchoredPosition.y);
            _shopHead.anchoredPosition = new Vector2(0f, headUp);
        }

        void CloseShopOver()
        {
            if (!_shopOver || _shopMoving) return;
            StartCoroutine(ShopGoes());
        }

        IEnumerator ShopGoes()
        {
            _shopMoving = true;
            Group(_shopPopup).blocksRaycasts = false;
            BSAudioManager.Instance?.PlayUi("popupClose");
            float wide = ((RectTransform)_shopPopup.transform.parent).rect.width + 60f;
            for (float t = 0f; t < 0.24f && _shopOver; t += Step())
            {
                float k = t / 0.24f;
                SlideShop(wide * k * k, 420f * k * k);
                yield return null;
            }
            _shopMoving = false;
            if (!_shopOver) yield break;
            EndShopOver();
            if (_failPopup.activeSelf) RunFail(FailDrops());
            else if (_shopFromCard)
            {
                _pbCoins.text = BSGameManager.Instance.Coins.ToString();
                OpenCard(_powerBuy);
            }
        }

        void EndShopOver()
        {
            HideNow(_shopPopup);
            _shopOver = _shopMoving = false;
            _shopBack.SetActive(true);
            _shopShade.SetActive(false);
            SlideShop(0f, 0f);
            _shopClose.SetActive(false);
            _shopPopup.transform.SetSiblingIndex(_shopPlace);
            _navLift = -1f; // its place above the bar again
        }

        // ------------------------------------------------------------------ Lives

        void BuildLivesPopup(Transform root)
        {
            var dim = MakePanel(root, "LivesPopup", null, new Color(0f, 0f, 0f, 0.72f), false);
            Stretch(dim.rectTransform);
            _livesPopup = dim.gameObject;

            var panel = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1160f));
            var plate = MakeArt(panel.transform, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            Stretch(MakeTxt(plate.transform, "Title", "More Lives!", 64, Color.white).rectTransform, 0, 16, 0, 0);
            var close = MakeArtBtn(panel.transform, "Close", "btn_close", () => CloseCard(_livesPopup));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            var info = MakeArt(panel.transform, "Info", "Festival/ui_lives_panel", Color.white, false);
            Place(info.rectTransform, TopMid, new Vector2(0f, -146f), new Vector2(740f, 534f));
            var heart = MakeArt(info.transform, "Heart", "Festival/icon_heart", Color.white);
            Center(heart.rectTransform, TopMid, new Vector2(0f, -150f), new Vector2(236f, 212f));
            _livesNumTxt = MakeTxt(heart.transform, "Num", "5", 100, Color.white);
            Stretch(_livesNumTxt.rectTransform, 0, 16, 0, 0);
            _livesInfoTxt = MakeTxt(info.transform, "Txt", "", 46, Navy, TextAnchor.MiddleCenter, false);
            Center(_livesInfoTxt.rectTransform, TopMid, new Vector2(0f, -312f), new Vector2(680f, 64f));

            var timer = MakeBar(info.transform, "Timer", "ui_timer");
            Center(timer.rectTransform, TopMid, new Vector2(20f, -420f), new Vector2(330f, 100f));
            _livesTimerRow = timer.gameObject;
            var clock = MakeClock(timer.transform);
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(130f, 130f));
            _livesTimerTxt = MakeTxt(timer.transform, "Time", "", 56, Navy, TextAnchor.MiddleCenter, false);
            Stretch(_livesTimerTxt.rectTransform, 84, 2, 20, 0);

            var mid = new Vector2(0.5f, 0.5f);
            var refill = MakeBarBtn(panel.transform, "Refill", "btn_green_large", null, 0, RefillLives);
            _livesRefill = refill.GetComponent<RectTransform>();
            Center(_livesRefill, new Vector2(0.5f, 0f), new Vector2(0f, 366f), new Vector2(580f, 172f));
            Center(MakeTxt(refill.transform, "Lbl", "Refill", 58, Color.white).rectTransform, mid, new Vector2(-124f, 4f), new Vector2(230f, 80f));
            Center(MakeArt(refill.transform, "Coin", "Festival/icon_coin", Color.white).rectTransform, mid, new Vector2(38f, 4f), new Vector2(86f, 86f));
            Center(MakeTxt(refill.transform, "Cost", LivesRefillCost.ToString(), 62, Color.white).rectTransform, mid, new Vector2(158f, 4f), new Vector2(170f, 80f));

            var ad = MakeBarBtn(panel.transform, "WatchAd", "btn_purple_large", null, 0, WatchForLife);
            _livesAd = ad.gameObject;
            Center(ad.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(580f, 172f));
            Center(MakeArt(ad.transform, "Video", "Festival/icon_video", Color.white).rectTransform, mid, new Vector2(-156f, 4f), new Vector2(104f, 104f));
            var plus = MakeArt(ad.transform, "Heart", "Festival/icon_heart", Color.white);
            Center(plus.rectTransform, mid, new Vector2(-14f, 4f), new Vector2(124f, 112f));
            Stretch(MakeTxt(plus.transform, "One", "+1", 46, Color.white).rectTransform, 0, 10, 0, 0);
            Center(MakeTxt(ad.transform, "Lbl", "Life", 60, Color.white).rectTransform, mid, new Vector2(136f, 4f), new Vector2(170f, 80f));

            _livesPopup.SetActive(false);
        }

        public void OpenLives()
        {
            // Without videos the refill stands alone, in the middle.
            _livesAd.SetActive(BSAds.LifeVideo);
            _livesRefill.anchoredPosition = new Vector2(0f, BSAds.LifeVideo ? 366f : 268f);
            OpenCard(_livesPopup);
        }

        GameObject _livesAd;
        RectTransform _livesRefill;

        void RefillLives()
        {
            var gm = BSGameManager.Instance;
            if (gm.Lives >= BSGameManager.MaxLives) { ShowToast("Your lives are already full!"); return; }
            if (gm.Coins < LivesRefillCost) { CloseCard(_livesPopup); OpenShopOver(); return; }
            gm.BuyLivesRefill(LivesRefillCost);
            CloseCard(_livesPopup);
        }

        void TickLivesUi()
        {
            var gm = BSGameManager.Instance;
            if (gm == null || _menuLivesNumTxt == null || LifeSeconds(gm) == _lastLifeSeconds) return;
            RefreshLives(gm.Lives);
        }

        void RefreshLives(int lives)
        {
            int sec = BSGameManager.Instance != null ? BSGameManager.Instance.SecondsToNextLife : 0;
            int endless = BSGameManager.Instance != null ? BSGameManager.Instance.EndlessLivesSeconds : 0;
            _lastLifeSeconds = endless > 0 ? -endless : sec;
            bool full = lives >= BSGameManager.MaxLives;
            string time = $"{sec / 60:00}:{sec % 60:00}";
            _menuLivesNumTxt.text = lives.ToString();
            _menuLivesStatusTxt.text = full ? "FULL" : time;
            _livesNumTxt.text = lives.ToString();
            _livesInfoTxt.text = full ? "Your lives are full!" : "Time to next life:";
            _livesTimerTxt.text = time;
            _livesTimerRow.SetActive(!full);
            _menuLivesHeart.sprite = Fest(endless > 0 ? "icon_heart_infinite" : "icon_heart");
            _menuLivesNumTxt.enabled = endless == 0;
            if (endless > 0) _menuLivesStatusTxt.text = endless >= 3600 ? $"{endless / 3600}h {endless / 60 % 60}m" : $"{endless / 60:00}:{endless % 60:00}";
        }

        static int LifeSeconds(BSGameManager gm) => gm.EndlessLivesSeconds > 0 ? -gm.EndlessLivesSeconds : gm.SecondsToNextLife;

        // ------------------------------------------------------------------ Toast

        void BuildToast(Transform root)
        {
            var bg = MakePanel(root, "Toast", _roundedSprite, new Color(0.04f, 0.10f, 0.30f, 0.94f));
            bg.raycastTarget = false;
            Center(bg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 130f));
            _toastTxt = MakeTxt(bg.transform, "Txt", "", 46, Color.white);
            Stretch(_toastTxt.rectTransform, 20, 0, 20, 0);
            _toast = bg.gameObject.AddComponent<CanvasGroup>();
            _toast.blocksRaycasts = false;
            _toast.alpha = 0f;
        }

        void ShowToast(string message)
        {
            _toastTxt.text = message;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            _toast.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.5f);
            while (_toast.alpha > 0f)
            {
                _toast.alpha -= Time.unscaledDeltaTime * 3f;
                yield return null;
            }
        }
    }
}
