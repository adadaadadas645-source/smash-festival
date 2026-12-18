using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    public partial class BSUIController : MonoBehaviour
    {
        Font _font;
        Sprite _roundedSprite;
        Sprite _pillSprite;
        Sprite _circleSprite;
        Sprite _radialBlueBg;

        GameObject _hudRoot;
        GameObject _menuRoot;
        GameObject _prelevelPopup;
        GameObject _loadingScreen;
        GameObject _settingsPopup;
        GameObject _shopPopup;
        GameObject _rankPopup;

        // HUD refs
        Text _levelTxt;
        Text _ballsTxt;
        RectTransform _levelTagRt;
        Image _ballSignBg;
        Text _rocketCountTxt;
        GameObject _streakBadge;
        Text _streakTxt;

        // Menu refs
        Text _menuCoinsTxt;
        Text _menuLivesNumTxt;
        Text _menuLivesStatusTxt;
        Text _menuLevelBtnTxt;
        Image _menuPlayBtnInner;

        // Pre-level modal refs
        Text _prelevelTitleTxt;
        Image _prelevelBoosterTile;
        Text _prelevelBoosterCountTxt;
        Image _prelevelBoosterBadge;
        bool _prelevelRocketSelected;

        // Loading screen anim
        RectTransform _loadingCannonRt;
        Text _loadingTxt;

        // Win / Fail refs

        public void BuildUi()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _roundedSprite = CreateRoundedSprite(128, 128, 30, true);
            _pillSprite = CreateRoundedSprite(128, 64, 30, true);
            _circleSprite = CreateRoundedSprite(128, 128, 62, true);
            _radialBlueBg = CreateRadialGradientSprite(256, 512, new Color(0.08f, 0.56f, 0.98f), new Color(0.02f, 0.20f, 0.62f));

            var canvasGo = new GameObject("BSCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildHud(canvasGo.transform);
            BuildMenu(canvasGo.transform);
            BuildShopPage(canvasGo.transform);
            BuildRankPage(canvasGo.transform);
            BuildNav(canvasGo.transform);
            BuildPrelevelPopup(canvasGo.transform);
            BuildFailPopup(canvasGo.transform);
            BuildProfile(canvasGo.transform);
            BuildSettingsPage(canvasGo.transform);
            BuildGameMenu(canvasGo.transform);
            BuildLivesPopup(canvasGo.transform);
            BuildRankInfo(canvasGo.transform);
            BuildLevelsPage(canvasGo.transform);
            BuildCupPage(canvasGo.transform);
            BuildToast(canvasGo.transform);
            BuildLoadingScreen(canvasGo.transform);
            BuildWinFilm(canvasGo.transform);
            foreach (var b in canvasGo.GetComponentsInChildren<Button>(true))
                if (b.transition != Selectable.Transition.None) b.gameObject.AddComponent<BSPress>();
        }

        void Update()
        {
            TickLivesUi();
            TickNav();
            TickRank();
            TickCup();
            if (_loadingScreen != null && _loadingScreen.activeSelf && _loadingCannonRt != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.035f;
                _loadingCannonRt.localScale = new Vector3(s, s, 1f);
                if (_loadingTxt != null)
                {
                    int dots = ((int)(Time.unscaledTime * 3f)) % 4;
                    _loadingTxt.text = "Loading" + new string('.', dots);
                }
            }
        }

        static Sprite LoadUi(string name) => string.IsNullOrEmpty(name) ? null : Resources.Load<Sprite>("UI/" + name);

        static Sprite CreateRoundedSprite(int w, int h, int radius, bool glossyTop)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float dx = x < r ? r - x : (x > w - 1 - r ? x - (w - 1 - r) : 0f);
                    float dy = y < r ? r - y : (y > h - 1 - r ? y - (h - 1 - r) : 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - d + 0.5f);
                    if (alpha <= 0.01f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    float shade = 1f;
                    if (glossyTop)
                    {
                        if (v > 0.58f) shade = Mathf.Lerp(1.0f, 1.18f, (v - 0.58f) / 0.42f);
                        else if (v < 0.16f) shade = Mathf.Lerp(0.76f, 1.0f, v / 0.16f);
                    }
                    byte c = (byte)Mathf.Clamp(Mathf.RoundToInt(238f * shade), 0, 255);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                    px[y * w + x] = new Color32(c, c, c, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            float b = Mathf.Min(radius + 2, Mathf.Min(w, h) / 2 - 2);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite CreateRadialGradientSprite(int w, int h, Color center, Color edge)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = ((float)y / (h - 1) - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float nx = ((float)x / (w - 1) - 0.5f) * 2f;
                    float t = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 0.7f + ny * ny * 0.9f));
                    px[y * w + x] = Color.Lerp(center, edge, t);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        Image MakePanel(Transform parent, string name, Sprite sp, Color col, bool sliced = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.color = col;
            img.type = (sliced && sp != null && sp.border.sqrMagnitude > 0.1f) ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        Image MakeArt(Transform parent, string name, string uiName, Color col, bool preserveAspect = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = LoadUi(uiName);
            img.color = col;
            img.preserveAspect = preserveAspect;
            return img;
        }

        Text MakeTxt(Transform parent, string name, string text, int size, Color col, TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            if (outline)
            {
                var ol = go.AddComponent<Outline>();
                ol.effectColor = new Color(0.06f, 0.10f, 0.22f, 0.95f);
                ol.effectDistance = new Vector2(3f, -3f);
            }
            return t;
        }

        Button MakeGoldRimBtn(Transform parent, string name, string label, int fontSize, Color innerColor, UnityEngine.Events.UnityAction onClick, out Image innerImg)
        {
            var inner = MakePanel(parent, name, Fest(ButtonSpriteFor(innerColor)), Color.white);
            inner.gameObject.AddComponent<BSSliceFit>();
            innerImg = inner;

            var btn = inner.gameObject.AddComponent<Button>();
            btn.targetGraphic = inner;
            btn.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi("tap");
                onClick?.Invoke();
            });

            if (!string.IsNullOrEmpty(label))
            {
                var txt = MakeTxt(inner.transform, "Label", label, fontSize, Color.white);
                Stretch(txt.rectTransform, 12, 10, 12, 6);
            }
            return btn;
        }

        static Sprite Fest(string name) => LoadUi("Festival/" + name);

        static string ButtonSpriteFor(Color c)
        {
            if (c.g > c.r && c.g > c.b) return "btn_green_large";
            if (c.b > c.g && c.r > c.g) return "btn_purple_large";
            return "btn_blue_large";
        }

        /// Horizontal bar / pill art whose end caps keep their proportions at any size.
        Image MakeBar(Transform parent, string name, string sprite)
        {
            var img = MakePanel(parent, name, Fest(sprite), Color.white);
            img.gameObject.AddComponent<BSSliceFit>();
            return img;
        }

        /// The X makes the closing sound of what it closes instead of the tap, as in Royal Smash.
        Button MakeArtBtn(Transform parent, string name, string sprite, UnityEngine.Events.UnityAction onClick, string sound = "tap")
        {
            var img = MakeArt(parent, name, "Festival/" + sprite, Color.white);
            var btn = img.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi(sprite == "btn_close" ? "popupClose" : sound);
                onClick?.Invoke();
            });
            return btn;
        }

        Button MakeBtn(Transform parent, string name, Sprite sp, string label, int fontSize, Color tint, UnityEngine.Events.UnityAction onClick)
        {
            var img = MakePanel(parent, name, sp, tint, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi("tap");
                onClick?.Invoke();
            });
            if (!string.IsNullOrEmpty(label))
            {
                var txt = MakeTxt(img.transform, "Label", label, fontSize, Color.white);
                Stretch(txt.rectTransform, 10, 10, 10, 8);
            }
            return btn;
        }

        static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // ------------------------------------------------------------------ Gameplay HUD

        const int LowBalls = 3;

        void BuildHud(Transform root)
        {
            _hudRoot = new GameObject("GameplayHUD", typeof(RectTransform));
            _hudRoot.transform.SetParent(root, false);
            Stretch(_hudRoot.GetComponent<RectTransform>());

            // Top-Left: shots left
            _ballSignBg = MakeArt(_hudRoot.transform, "ShotCounter", "Festival/ui_shot_counter", Color.white);
            _ballSignBg.raycastTarget = false;
            Place(_ballSignBg.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -128f), new Vector2(190f, 231f));
            _ballsTxt = MakeTxt(_ballSignBg.transform, "Count", "20", 88, new Color(0.10f, 0.24f, 0.66f), TextAnchor.MiddleCenter, false);
            Center(_ballsTxt.rectTransform, new Vector2(0.5f, 0.375f), Vector2.zero, new Vector2(150f, 110f));

            // Top-Center: level name
            var tag = MakeBar(_hudRoot.transform, "LevelTag", "ui_level_tag");
            tag.raycastTarget = false;
            _levelTagRt = tag.rectTransform;
            Place(_levelTagRt, new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(330f, 84f));
            _levelTxt = MakeTxt(tag.transform, "LevelTxt", "Level 1", 40, Color.white);
            Stretch(_levelTxt.rectTransform, 10, 4, 10, 0);

            _streakTxt = MakeTxt(_hudRoot.transform, "Streak", "Streak x1", 32, new Color(1f, 0.88f, 0.30f));
            _streakBadge = _streakTxt.gameObject;
            Place(_streakTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -258f), new Vector2(330f, 46f));

            // Top-Right: settings, four buttons drop out of it
            var setBtn = MakeArtBtn(_hudRoot.transform, "HudSettingsBtn", "btn_settings", OpenGameMenu);
            Place(setBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-30f, -150f), new Vector2(128f, 128f));

            // Bottom corners: boosters
            var locked = MakeArtBtn(_hudRoot.transform, "LockedBooster", "btn_booster_locked", () => ShowToast("Coming soon!"));
            Place(locked.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(40f, 96f), new Vector2(164f, 166f));

            var rocket = MakeArtBtn(_hudRoot.transform, "RocketBooster", "btn_booster", () => BSGameManager.Instance.UseRocketBooster());
            Place(rocket.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-40f, 96f), new Vector2(164f, 166f));
            var rArt = MakeArt(rocket.transform, "Icon", "Festival/icon_rockets", Color.white);
            rArt.raycastTarget = false;
            Center(rArt.rectTransform, new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(112f, 112f));
            var badge = MakeArt(rocket.transform, "Badge", "Festival/ui_count_badge", Color.white);
            badge.raycastTarget = false;
            Center(badge.rectTransform, new Vector2(0.88f, 0.14f), Vector2.zero, new Vector2(70f, 70f));
            _rocketCountTxt = MakeTxt(badge.transform, "Cnt", "3", 34, Color.white);
            Stretch(_rocketCountTxt.rectTransform);
        }

        // ------------------------------------------------------------------ Home Menu (Original Boom Smash Harbor Carnival)

        void BuildMenu(Transform root)
        {
            _menuRoot = new GameObject("HomeMenu", typeof(RectTransform));
            _menuRoot.transform.SetParent(root, false);
            Stretch(_menuRoot.GetComponent<RectTransform>());

            // ---------------- Beach festival scene ----------------
            MakeCoverBg(_menuRoot.transform, "bg_home", 851f / 1849f);

            // ---------------- Top bar (Dynamic-Island safe) ----------------
            _menuAvatar = MakeAvatar(_menuRoot.transform, "Avatar", OpenProfile);
            Place((RectTransform)_menuAvatar.transform.parent, new Vector2(0f, 1f), new Vector2(26f, -112f), new Vector2(158f, 158f));

            var coinPill = MakeBar(_menuRoot.transform, "CoinPill", "ui_counter");
            Place(coinPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(-132f, -152f), new Vector2(236f, 78f));
            var coinBtn = coinPill.gameObject.AddComponent<Button>();
            coinBtn.onClick.AddListener(() => { BSAudioManager.Instance?.PlayUi("tap"); OpenShop(); });
            var coinArt = MakeArt(coinPill.transform, "CoinIc", "Festival/icon_coin", Color.white);
            coinArt.raycastTarget = false;
            Place(coinArt.rectTransform, new Vector2(0f, 0.5f), new Vector2(-18f, 0f), new Vector2(100f, 100f));
            var plusBadge = MakeArt(coinArt.transform, "Plus", "Festival/btn_plus", Color.white);
            plusBadge.raycastTarget = false;
            Place(plusBadge.rectTransform, new Vector2(1f, 0f), new Vector2(4f, -4f), new Vector2(44f, 44f));
            _menuCoinsTxt = MakeTxt(coinPill.transform, "CoinTxt", "500", 40, Color.white);
            Stretch(_menuCoinsTxt.rectTransform, 84, 0, 14, 0);

            var lifePill = MakeBar(_menuRoot.transform, "LifePill", "ui_counter");
            Place(lifePill.rectTransform, new Vector2(0.5f, 1f), new Vector2(138f, -152f), new Vector2(236f, 78f));
            var lifeBtn = lifePill.gameObject.AddComponent<Button>();
            lifeBtn.onClick.AddListener(() => { BSAudioManager.Instance?.PlayUi("tap"); OpenLives(); });
            var heartArt = MakeArt(lifePill.transform, "HeartIc", "Festival/icon_heart", Color.white);
            heartArt.raycastTarget = false;
            Place(heartArt.rectTransform, new Vector2(0f, 0.5f), new Vector2(-22f, 0f), new Vector2(112f, 104f));
            _menuLivesNumTxt = MakeTxt(heartArt.transform, "Num", "5", 46, Color.white);
            Stretch(_menuLivesNumTxt.rectTransform, 0, 8, 0, 0);
            _menuLivesStatusTxt = MakeTxt(lifePill.transform, "Status", "FULL", 34, Color.white);
            Stretch(_menuLivesStatusTxt.rectTransform, 88, 0, 14, 0);

            var setBtn = MakeArtBtn(_menuRoot.transform, "MenuSettings", "btn_settings", OpenSettings);
            Place(setBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-26f, -134f), new Vector2(114f, 114f));

            // ---------------- Side badges ----------------
            var left = new Vector2(0f, 1f);
            MakeEventMedallion(_menuRoot.transform, "EventPalm", "badge_palm", "10h 31m", left, new Vector2(22f, -330f), OpenShop);
            MakeEventMedallion(_menuRoot.transform, "EventDuck", "badge_duck", "", left, new Vector2(22f, -550f), OpenCup);
            MakeEventMedallion(_menuRoot.transform, "EventLifebuoy", "badge_lifebuoy", "Start", left, new Vector2(22f, -770f), OpenPrelevelModal);
            MakeEventMedallion(_menuRoot.transform, "NoAdsBadge", "badge_remove_ads", "Remove", new Vector2(1f, 1f), new Vector2(-22f, -330f), OpenShop);

            BuildLevelsButton();

            // ---------------- Play button ----------------
            var playBtn = MakeGoldRimBtn(_menuRoot.transform, "PlayBtn", null, 58, new Color(0.14f, 0.78f, 0.16f), OpenPrelevelModal, out _menuPlayBtnInner);
            Place(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 310f), new Vector2(620f, 196f));
            _menuLevelBtnTxt = MakeTxt(_menuPlayBtnInner.transform, "PlayTxt", "Level 1", 76, Color.white);
            Stretch(_menuLevelBtnTxt.rectTransform, 0, 8, 0, 0);

        }

        /// Fills the parent without distortion, cropping the overflow.
        Image MakeCoverBg(Transform parent, string sprite, float aspect)
        {
            var bg = MakeArt(parent, "BG", "Festival/" + sprite, Color.white, false);
            Stretch(bg.rectTransform);
            var fit = bg.gameObject.AddComponent<BSCoverFit>();
            fit.Aspect = aspect;
            fit.Fit();
            return bg;
        }

        void MakeEventMedallion(Transform parent, string name, string artName, string label, Vector2 anchor, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), anchor, pos, new Vector2(174f, 190f));
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => { BSAudioManager.Instance?.PlayUi("tap"); onClick?.Invoke(); });

            var art = MakeArt(go.transform, "Art", "Festival/" + artName, Color.white);
            Place(art.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(162f, 162f));

            var pill = MakeBar(go.transform, "Pill", "ui_badge_label");
            Place(pill.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(168f, 50f));
            var txt = MakeTxt(pill.transform, "Txt", label, 27, Brown, TextAnchor.MiddleCenter, false);
            Stretch(txt.rectTransform);
        }

        // ------------------------------------------------------------------ Pre-Level Modal ("Seviye X" + "Choose a Booster:" + "Play")

        void BuildPrelevelPopup(Transform root)
        {
            var dim = MakePanel(root, "PrelevelPopup", null, new Color(0f, 0f, 0f, 0.65f), false);
            Stretch(dim.rectTransform);
            _prelevelPopup = dim.gameObject;

            // Thick Golden Outer Frame + Glossy Royal-Blue Card
            var outer = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white);
            Place(outer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(880f, 940f));
            var card = outer;

            // Title plate ("Seviye X")
            var hdr = MakeArt(outer.transform, "Header", "Festival/ui_popup_title", Color.white);
            Place(hdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 110f), new Vector2(800f, 232f));
            _prelevelTitleTxt = MakeTxt(hdr.transform, "Title", "Level 1", 66, Color.white);
            Stretch(_prelevelTitleTxt.rectTransform, 0, 16, 0, 0);

            var closeBtn = MakeArtBtn(outer.transform, "CloseBtn", "btn_close", () => CloseCard(_prelevelPopup));
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            // Soft Cream Inner Panel ("Choose a Booster:")
            var creamPanel = MakePanel(card.transform, "CreamPanel", _roundedSprite, new Color(0.98f, 0.94f, 0.90f));
            Place(creamPanel.rectTransform, new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(740f, 400f));
            var bTitle = MakeTxt(creamPanel.transform, "BoosterLbl", "Choose a Booster:", 42, Navy, TextAnchor.MiddleCenter, false);
            Place(bTitle.rectTransform, new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(640f, 64f));

            // Selectable Rocket Booster Tile
            var tileOuter = MakePanel(creamPanel.transform, "BoosterTileOuter", _roundedSprite, new Color(0.76f, 0.84f, 0.94f));
            Place(tileOuter.rectTransform, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(210f, 210f));
            _prelevelBoosterTile = MakePanel(tileOuter.transform, "BoosterTile", _roundedSprite, new Color(0.18f, 0.56f, 0.96f));
            Stretch(_prelevelBoosterTile.rectTransform, 8, 8, 8, 8);

            var tileBtn = tileOuter.gameObject.AddComponent<Button>();
            tileBtn.targetGraphic = _prelevelBoosterTile;
            tileBtn.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi("tap");
                if (BSGameManager.Instance.RocketCount > 0)
                {
                    _prelevelRocketSelected = !_prelevelRocketSelected;
                    RefreshPrelevelModal();
                }
            });

            var rocketArt = MakeArt(_prelevelBoosterTile.transform, "RocketArt", "Festival/icon_rockets", Color.white);
            rocketArt.raycastTarget = false;
            Place(rocketArt.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(158f, 158f));

            _prelevelBoosterBadge = MakePanel(tileOuter.transform, "CountBadge", _circleSprite, new Color(0.98f, 0.54f, 0.10f));
            _prelevelBoosterBadge.raycastTarget = false;
            Place(_prelevelBoosterBadge.rectTransform, new Vector2(1f, 0f), new Vector2(8f, -8f), new Vector2(76f, 76f));
            _prelevelBoosterCountTxt = MakeTxt(_prelevelBoosterBadge.transform, "Cnt", "3", 36, Color.white);
            Stretch(_prelevelBoosterCountTxt.rectTransform);

            // Big Glossy Green "Play" Button with Gold Rim
            var playBtn = MakeGoldRimBtn(card.transform, "PlayConfirmBtn", "Play", 60, new Color(0.14f, 0.78f, 0.16f), () =>
            {
                BSGameManager.Instance.StartLevelWithTransition(BSGameManager.Instance.CurrentLevel, _prelevelRocketSelected);
            }, out _);
            Place(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(490f, 168f));

            _prelevelPopup.SetActive(false);
        }

        void OpenPrelevelModal()
        {
            _prelevelRocketSelected = false;
            RefreshPrelevelModal();
            OpenCard(_prelevelPopup);
        }

        void RefreshPrelevelModal()
        {
            var gm = BSGameManager.Instance;
            if (gm == null) return;
            _prelevelTitleTxt.text = $"Level {gm.CurrentLevel}";
            _prelevelBoosterTile.color = _prelevelRocketSelected
                ? new Color(0.18f, 0.80f, 0.28f)
                : new Color(0.18f, 0.56f, 0.96f);
            _prelevelBoosterBadge.color = _prelevelRocketSelected
                ? new Color(0.14f, 0.78f, 0.24f)
                : new Color(0.98f, 0.54f, 0.10f);
            _prelevelBoosterCountTxt.text = _prelevelRocketSelected ? "✓" : gm.RocketCount.ToString();
        }

        // ------------------------------------------------------------------ Loading Transition Screen ("Loading...")

        void BuildLoadingScreen(Transform root)
        {
            var bg = MakePanel(root, "LoadingScreen", _radialBlueBg, Color.white, false);
            Stretch(bg.rectTransform);
            _loadingScreen = bg.gameObject;

            var cannonArt = MakeArt(bg.transform, "LoadingCannon", "bs_loading_cannon", Color.white);
            Place(cannonArt.rectTransform, new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(580f, 580f));
            _loadingCannonRt = cannonArt.rectTransform;

            _loadingTxt = MakeTxt(bg.transform, "LoadingTxt", "Loading...", 52, Color.white);
            Place(_loadingTxt.rectTransform, new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(600f, 90f));

            _loadingScreen.SetActive(false);
        }

        // ------------------------------------------------------------------ Other Popups (Win, Fail, Settings, Shop, Rank)

        GameObject MakeModal(Transform root, string name, float cardW, float cardH, out RectTransform card)
        {
            var dim = MakePanel(root, name, null, new Color(0f, 0f, 0f, 0.68f), false);
            Stretch(dim.rectTransform);
            var outer = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white);
            Place(outer.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardW, cardH));
            card = outer.rectTransform;
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        // ------------------------------------------------------------------ Public API

        /// The level's loading screen fades in over whatever is open; the level is made once it covers the screen.
        public void ShowLoading()
        {
            BSAudioManager.Instance?.SetTrack("music_loading");
            FadeIn(_loadingScreen, LoadingFade);
        }

        public void HideLoading()
        {
            if (!_loadingScreen.activeSelf) return;
            BSAudioManager.Instance?.SetTrack("music_game");
            FadeOut(_loadingScreen, LoadingFade);
        }

        /// `fromLevel`: the home page fades in over the table, as a page of Royal Smash does.
        public void ShowMenu(int level, int difficulty, int coins, int lives, int streak, bool fromLevel)
        {
            HidePopups(fromLevel);
            HideLoading();
            ResetTabs();
            if (fromLevel)
            {
                FadeIn(_menuRoot, PageFade, () => _hudRoot.SetActive(false));
                FadeIn(_nav.gameObject, PageFade);
            }
            else
            {
                _hudRoot.SetActive(false);
                ShowNow(_menuRoot);
                ShowNow(_nav.gameObject);
            }
            RefreshMenuStats(level, difficulty, coins, lives, streak, BSGameManager.Instance != null ? BSGameManager.Instance.RocketCount : 3);
        }

        public void RefreshMenuStats(int level, int difficulty, int coins, int lives, int streak, int rockets)
        {
            _menuCoinsTxt.text = coins.ToString();
            _shopCoinsTxt.text = coins.ToString();
            RefreshLives(lives);
            _menuLevelBtnTxt.text = $"Level {level}";
            _menuPlayBtnInner.sprite = Fest(difficulty >= 2 ? "btn_purple_large" : (difficulty == 1 ? "btn_red_large" : "btn_green_large"));
            RefreshProfile(level);
        }

        public void ShowGameplay(int level, int difficulty, int balls, int cleared, int total, int rockets, int streak)
        {
            HideNow(_menuRoot);
            HideNow(_nav.gameObject);
            ResetTabs();
            HidePopups();
            _hudRoot.SetActive(true);

            _levelTxt.text = difficulty == 2 ? $"Super Hard • {level}" : (difficulty == 1 ? $"Hard • Level {level}" : $"Level {level}");
            _levelTagRt.sizeDelta = new Vector2(difficulty > 0 ? 420f : 330f, 84f);

            PrepareWinFilm();
            _streakBadge.SetActive(streak > 0);
            _streakTxt.text = $"Streak x{streak}";
            UpdateHud(balls, cleared, total, rockets);
        }

        public void UpdateHud(int balls, int cleared, int total, int rockets)
        {
            _ballsTxt.text = balls.ToString();
            bool low = balls <= LowBalls;
            _ballSignBg.sprite = Fest(low ? "ui_shot_counter_low" : "ui_shot_counter");
            _ballsTxt.color = low ? new Color(0.86f, 0.16f, 0.14f) : new Color(0.10f, 0.24f, 0.66f);
            _rocketCountTxt.text = rockets.ToString();
        }

        public void HidePopups(bool fade = false)
        {
            Group(_hudRoot).alpha = 1f;
            foreach (var p in new[] { _prelevelPopup, _failPopup, _settingsPopup, _livesPopup, _profilePage, _profileEdit, _exitAsk, _rankInfo, _levelsPage, _cupPage, _cupInfo, _cupPrize })
            {
                if (fade) FadeOut(p, ShadeOut);
                else HideNow(p);
            }
            _gameMenu.gameObject.SetActive(false);
        }

        void OpenRank() => SelectTab(2);
    }
}
