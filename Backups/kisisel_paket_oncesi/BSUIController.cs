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
        GameObject _loadingScreen;
        GameObject _settingsPopup;
        GameObject _shopPopup;
        GameObject _rankPopup;

        // HUD refs
        Text _ballsTxt;
        Image _ballSignBg;

        // Menu refs
        Text _menuCoinsTxt;
        Text _menuLivesNumTxt;
        Image _menuLivesHeart;
        Text _menuLivesStatusTxt;
        Text _menuLevelBtnTxt, _menuHardTxt;
        Image _menuPlayBtnInner;

        // Pre-level modal refs

        // Loading screen anim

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
            canvasGo.AddComponent<BSCanvasFit>().Fit();
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildHud(canvasGo.transform);
            BuildMenu(canvasGo.transform);
            BuildShopPage(canvasGo.transform);
            BuildRankPage(canvasGo.transform);
            BuildNav(canvasGo.transform);
            BuildFailPopup(canvasGo.transform);
            BuildProfile(canvasGo.transform);
            BuildSettingsPage(canvasGo.transform);
            BuildGameMenu(canvasGo.transform);
            BuildLivesPopup(canvasGo.transform);
            BuildRankInfo(canvasGo.transform);
            BuildLevelsPage(canvasGo.transform);
            BuildCupPage(canvasGo.transform);
            BuildBalloonPage(canvasGo.transform);
            BuildFeatureUi(canvasGo.transform);
            BuildUpdate(canvasGo.transform);
            BuildPowerBuy(canvasGo.transform);
            BuildNoAds(canvasGo.transform);
            BuildCampaign(canvasGo.transform);
            BuildGiftLayer(canvasGo.transform);
            BuildBuyFailed(canvasGo.transform);
            BuildNameAsk(canvasGo.transform);
            BuildToast(canvasGo.transform);
            BuildAdScreen(canvasGo.transform);
            BuildLoadingScreen(canvasGo.transform);
            BuildWinFilm(canvasGo.transform);
            BuildAccount(canvasGo.transform);
            BuildConsent(canvasGo.transform);
            BuildLegal(canvasGo.transform);
            BuildNotice(canvasGo.transform);
            BuildSplash(canvasGo.transform);
            foreach (var b in canvasGo.GetComponentsInChildren<Button>(true))
                if (b.transition != Selectable.Transition.None) b.gameObject.AddComponent<BSPress>();
        }

        void Update()
        {
            TickLivesUi();
            TickNav();
            TickRank();
            TickCup();
            TickLoss();
            TickOffers();
            TickBadgeFilms();
            TickBalloon();
            TickFeatures();
            TickShowWall();
            TickUpdate();
            TickCampaign();
            TickFlightWall();
            TickPowers();
            TickFirstShot();
            TickHold();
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
                    byte c = (byte)Mathf.Clamp(Mathf.RoundToInt((glossyTop ? 238f : 255f) * shade), 0, 255);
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

        /// The clock, its hands going round. All three pictures are of one size, the hands turn about the hub drawn on them.
        Image MakeClock(Transform parent)
        {
            var face = MakeArt(parent, "Clock", "Festival/icon_clock_face", Color.white);
            face.raycastTarget = false;
            var fit = face.gameObject.AddComponent<BSClock>();
            fit.Hour = Hand("icon_clock_hour");
            fit.Minute = Hand("icon_clock_minute");
            return face;

            RectTransform Hand(string art)
            {
                var img = MakeArt(face.transform, art, "Festival/" + art, Color.white);
                img.raycastTarget = false;
                // The face keeps its shape in a square; the hands lie on it the same way.
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f + (0.4962f - 0.5f) * 249f / 256f, 0.4950f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                return rt;
            }
        }

        Text MakeTxt(Transform parent, string name, string text, int size, Color col, TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
        {
            var go = new GameObject(name, typeof(RectTransform), BSLoc.Active ? typeof(BSText) : typeof(Text)); // BSText: the words in the phone's language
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
            inner.gameObject.AddComponent<BSSharpLabels>();
            return btn;
        }

        const float PlayWidth = 580f, PlayHeight = 250f;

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

        /// How far down the screen the top of the game screen's HUD reaches (the shot counter's lower edge), as a share of its
        /// height: the level's stack is framed to stand under it. 0 when it is not built yet.
        public float HudFloor()
        {
            if (_ballSignBg == null || Screen.height <= 0) return 0f;
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            _ballSignBg.rectTransform.GetWorldCorners(corners);
            float low = Mathf.Min(corners[0].y, corners[3].y);
            return Mathf.Clamp(1f - low / Screen.height, 0f, 0.4f);
        }

        void BuildHud(Transform root)
        {
            _hudRoot = new GameObject("GameplayHUD", typeof(RectTransform));
            _hudRoot.transform.SetParent(root, false);
            Stretch(_hudRoot.GetComponent<RectTransform>());

            // Top-Left: shots left
            _ballSignBg = MakeArt(_hudRoot.transform, "ShotCounter", "Festival/ui_ball_card", Color.white);
            _ballSignBg.raycastTarget = false;
            Place(_ballSignBg.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -128f), new Vector2(196f, 219f));
            _ballsTxt = MakeTxt(_ballSignBg.transform, "Count", "20", 88, new Color(0.10f, 0.24f, 0.66f), TextAnchor.MiddleCenter, false);
            Center(_ballsTxt.rectTransform, new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(156f, 116f));

            // Top-Right: settings, four buttons drop out of it
            var setBtn = MakeArtBtn(_hudRoot.transform, "HudSettingsBtn", "btn_settings", OpenGameMenu);
            _hudGear = Group(setBtn.gameObject);
            _hudShots = Group(_ballSignBg.gameObject);
            Place(setBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-30f, -150f), new Vector2(128f, 128f));

            BuildPowers(_hudRoot.transform);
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
            _menuLivesHeart = heartArt;
            Place(heartArt.rectTransform, new Vector2(0f, 0.5f), new Vector2(-22f, 0f), new Vector2(112f, 104f));
            _menuLivesNumTxt = MakeTxt(heartArt.transform, "Num", "5", 46, Color.white);
            Stretch(_menuLivesNumTxt.rectTransform, 0, 8, 0, 0);
            _menuLivesStatusTxt = MakeTxt(lifePill.transform, "Status", "FULL", 34, Color.white);
            Stretch(_menuLivesStatusTxt.rectTransform, 88, 0, 14, 0);

            var setBtn = MakeArtBtn(_menuRoot.transform, "MenuSettings", "btn_settings", OpenSettings);
            Place(setBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-26f, -134f), new Vector2(114f, 114f));

            // ---------------- Side badges ----------------
            var left = new Vector2(0f, 1f);
            MakeEventMedallion(_menuRoot.transform, "EventBalloon", "badge_balloon", "", left, new Vector2(22f, -330f), OpenBalloon);
            MakeEventMedallion(_menuRoot.transform, "EventDuck", "badge_duck", "", left, new Vector2(22f, -550f), OpenCup);
            AddFeatureBadges(left);
            MakeEventMedallion(_menuRoot.transform, "NoAdsBadge", "badge_remove_ads", "Remove", new Vector2(1f, 1f), new Vector2(-22f, -330f), OpenNoAds);
            BuildBadgeFilms();

            BuildLevelsButton();

            // ---------------- Play button ----------------
            // Narrower and taller than it was (620 x 196; owner's word, Dec 26 2026), the same for the green, red and purple one.
            var playBtn = MakeGoldRimBtn(_menuRoot.transform, "PlayBtn", null, 58, new Color(0.14f, 0.78f, 0.16f), PlayLevel, out _menuPlayBtnInner);
            _menuPlay = playBtn.GetComponent<RectTransform>();
            Place(_menuPlay, new Vector2(0.5f, 0f), new Vector2(0f, PlayOverBar), new Vector2(PlayWidth, PlayHeight)); // its height over the bar: FitNav
            _menuLevelBtnTxt = MakeTxt(_menuPlayBtnInner.transform, "PlayTxt", "Level 1", 76, Color.white);
            Stretch(_menuLevelBtnTxt.rectTransform, 0, 8, 0, 0);
            _menuHardTxt = MakeTxt(_menuPlayBtnInner.transform, "HardTxt", "", 42, Color.white);
            Center(_menuHardTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(520f, 56f));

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

        /// Straight to the level's loading screen: the powers are chosen at the table.
        void PlayLevel()
        {
            if (_loadingScreen.activeSelf) return; // tapped twice
            if (!BSGameManager.Instance.HasLife) { OpenLives(); return; }
            BSGameManager.Instance.StartLevelWithTransition(BSGameManager.Instance.CurrentLevel);
        }

        // ------------------------------------------------------------------ Loading Transition Screen ("Loading...")

        void BuildLoadingScreen(Transform root)
        {
            BuildLevelScreen(root);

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
        public void ShowLoading(int level)
        {
            // Silence on the way to a level; the music goes on when the table is there (HideLoading).
            BSAudioManager.Instance?.Hush(true);
            FadeIn(_loadingScreen, LoadingFade);
        }

        public void HideLoading()
        {
            if (!_loadingScreen.activeSelf) return;
            BSAudioManager.Instance?.SetTrack("music_game");
            BSAudioManager.Instance?.Hush(false);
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
            RefreshMenuStats(level, difficulty, coins, lives, streak, BSGameManager.Instance != null ? BSGameManager.Instance.RocketCount : 2);
        }

        public void RefreshMenuStats(int level, int difficulty, int coins, int lives, int streak, int rockets)
        {
            _menuCoinsTxt.text = (coins - _coinsOnWay).ToString();
            _shopCoinsTxt.text = (coins - _coinsOnWay).ToString();
            RefreshLives(lives);
            _menuLevelBtnTxt.text = $"Level {level}";
            _menuHardTxt.text = difficulty >= 2 ? "Super Hard" : difficulty == 1 ? "Hard" : "";
            Stretch(_menuLevelBtnTxt.rectTransform, 0, difficulty > 0 ? 52 : 8, 0, 0); // room for the line under it
            if (_menuLevelBtnTxt.rectTransform.localScale.x != 1f) BSSharpLabels.Double(_menuLevelBtnTxt.rectTransform);
            _menuPlayBtnInner.sprite = Fest(difficulty >= 2 ? "btn_purple_large" : (difficulty == 1 ? "btn_red_large" : "btn_green_large"));
            RefreshProfile();
        }

        public void ShowGameplay(int level, int difficulty, int balls, int cleared, int total, int rockets, int streak)
        {
            HideNow(_menuRoot);
            HideNow(_nav.gameObject);
            ResetTabs();
            HidePopups();
            _hudRoot.SetActive(true);
            ReadyPowers();
            PrepareWinFilm();
            UpdateHud(balls, cleared, total, rockets);
        }

        public void UpdateHud(int balls, int cleared, int total, int rockets)
        {
            _ballsTxt.text = balls.ToString();
            bool low = balls <= LowBalls;
            _ballSignBg.sprite = Fest(low ? "ui_ball_card_low" : "ui_ball_card");
            _ballsTxt.color = low ? new Color(0.86f, 0.16f, 0.14f) : new Color(0.10f, 0.24f, 0.66f);
            RefreshPowers();
        }

        /// Every page and card that opens over the home page or a level.
        GameObject[] Overlays
        {
            get
            {
                var list = new System.Collections.Generic.List<GameObject>
                {
                    _failPopup, _lostPopup, _settingsPopup, _livesPopup, _profileCard, _exitAsk, _rankInfo, _levelsPage,
                    _cupPage, _cupInfo, _cupPrize, _balPage, _balInfo,
                    _powerBuy, _noAds, _campaign, _buyFailed, _nameAsk, _account, _legal, _update,
                };
                AddFeatureOverlays(list);
                return list.ToArray();
            }
        }

        // Hooks for features that live in their own folder (Assets/BoomSmash/JumpRace).
        // Delete such a folder and these calls simply drop out: the rest of the game builds without it.
        partial void BuildFeatureUi(Transform root);
        partial void TickFeatures();
        partial void AddFeatureBadges(Vector2 left);
        partial void AddFeatureOverlays(System.Collections.Generic.List<GameObject> list);
        partial void FeatureShowing(ref bool showing);
        partial void FeatureWaits(ref bool waiting); // a feature has something of its own still to show on the home page

        GameObject _showWall;

        readonly System.Collections.Generic.Dictionary<GameObject, float> _arrivingSince = new System.Collections.Generic.Dictionary<GameObject, float>();

        /// A page on its way in (still fading up). Never longer than a second: a page left half faded by mistake must not
        /// hold every tap.
        bool Arriving(GameObject page)
        {
            if (page == null) return false;
            var g = page.activeSelf ? page.GetComponent<CanvasGroup>() : null;
            bool fading = g != null && g.blocksRaycasts && g.alpha < 0.98f;
            if (!fading) { _arrivingSince.Remove(page); return false; }
            if (!_arrivingSince.TryGetValue(page, out float since)) _arrivingSince[page] = since = Time.unscaledTime;
            return Time.unscaledTime - since < 1f;
        }

        /// While the game shows something by itself (the ducks and the climbs after a win, the Duck Race's page climbing, the
        /// balloon flying up and its chest opening, a feature's own, such as the Jump Race's jumps) and while one of these pages
        /// is still coming in, nothing on the screen takes a tap: a clear wall over everything catches them, until the show stops
        /// or asks for a tap of its own (the chest's Claim).
        void TickShowWall()
        {
            if (_canvasRt == null) return;
            bool on = _holdOn || BalloonShowing() || Arriving(_cupPage) || Arriving(_cupPrize) || Arriving(_balPage);
            FeatureShowing(ref on);
            if (_showWall == null)
            {
                if (!on) return;
                _showWall = new GameObject("ShowWall", typeof(RectTransform), typeof(Image));
                _showWall.transform.SetParent(_canvasRt, false);
                Stretch((RectTransform)_showWall.transform);
                _showWall.GetComponent<Image>().color = Color.clear;
            }
            if (_showWall.activeSelf != on) _showWall.SetActive(on);
            if (on && _showWall.transform.GetSiblingIndex() != _canvasRt.childCount - 1) _showWall.transform.SetAsLastSibling();
        }

        public void HidePopups(bool fade = false)
        {
            Group(_hudRoot).alpha = 1f;
            StopFail();
            foreach (var p in Overlays)
            {
                if (fade) FadeOut(p, ShadeOut);
                else HideNow(p);
            }
            if (_shopOver) EndShopOver();
            _gameMenu.gameObject.SetActive(false);
        }

        void OpenRank() => SelectTab(2);
    }
}
