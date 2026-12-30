using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The powers on the game screen as Royal Smash has them: two round buttons at each side of the cannon, locked until their
    /// level, shown to the player the first time with a gift of three, bought for coins or a video when they run out.
    public partial class BSUIController
    {
        class Socket
        {
            public RectTransform Rt;
            public Image Disc, Icon, Badge, Plus, Glow;
            public Text Count;
        }

        enum PowerMode { None, Intro, Wand, WandActing, Giant, GiantFlying, Unlimited }

        const int WandClears = 5;
        const float UnlimitedSeconds = 3f;

        readonly Socket[] _sockets = new Socket[4];
        readonly List<BSPower> _toMeet = new List<BSPower>();
        PowerMode _mode;
        BSPower _power;
        bool _powerSpent;
        float _powerClock, _idle;
        int _nudge;
        Coroutine _powerRun;

        RectTransform _powerLayer, _introTop, _staff, _staffGlow, _introRing, _introArrow, _introBubble;
        CanvasGroup _banner;
        Image _bannerTitle, _bannerFill, _introShade;
        Text _bannerHint, _bannerName, _introTxt;
        CanvasGroup _hudShots, _hudGear;
        GameObject _bannerBar, _wandUse;

        // ---------------------------------------------------------------- building

        void BuildPowers(Transform hud)
        {
            _powerLayer = (RectTransform)MakeGroup(hud, "PowerLayer").transform;

            _staffGlow = MakeArt(_powerLayer, "StaffGlow", "Festival/fx_coin_glow", new Color(1f, 0.55f, 0.95f, 0.9f)).rectTransform;
            var staff = MakeArt(_powerLayer, "Staff", "Festival/power_wand_staff", Color.white);
            _staff = staff.rectTransform;
            foreach (var i in _powerLayer.GetComponentsInChildren<Image>()) i.raycastTarget = false;
            Center(_staffGlow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 560f));
            Center(_staff, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(225f, 225f * staff.sprite.rect.height / staff.sprite.rect.width));
            _staff.pivot = new Vector2(0.5f, 0f);

            // Royal Smash's banner: the top of the screen goes dark, the shots and the gear with it, and the power's name stands there,
            // what it does under it, and for the unlimited balls the time left.
            var band = MakePanel(_powerLayer, "Banner", CreateBandSprite(), Color.white, false);
            var banner = band.rectTransform;
            banner.anchorMin = new Vector2(0f, 1f);
            banner.anchorMax = new Vector2(1f, 1f);
            banner.pivot = TopMid;
            banner.anchoredPosition = Vector2.zero;
            banner.sizeDelta = new Vector2(0f, 620f);
            _banner = band.gameObject.AddComponent<CanvasGroup>();
            _banner.blocksRaycasts = false;
            _bannerTitle = MakeArt(band.transform, "Title", "Festival/title_power_wand", Color.white);
            Center(_bannerTitle.rectTransform, TopMid, new Vector2(0f, -240f), new Vector2(820f, 226f));
            _bannerName = MakeTxt(band.transform, "Name", "", 130, new Color(1f, 0.82f, 0.16f)); // for a power without a drawn title
            Center(_bannerName.rectTransform, TopMid, new Vector2(0f, -240f), new Vector2(900f, 180f));
            _bannerHint = MakeTxt(band.transform, "Hint", "", 46, Color.white);
            Center(_bannerHint.rectTransform, TopMid, new Vector2(0f, -384f), new Vector2(920f, 64f));
            _bannerHint.resizeTextForBestFit = true;
            _bannerHint.resizeTextMinSize = 30;
            _bannerHint.resizeTextMaxSize = 46;
            var bar = MakePanel(band.transform, "Bar", _pillSprite, new Color(1f, 0.80f, 0.22f));
            Center(bar.rectTransform, TopMid, new Vector2(0f, -452f), new Vector2(620f, 52f));
            _bannerBar = bar.gameObject;
            var well = MakePanel(bar.transform, "Well", _pillSprite, new Color(0.04f, 0.08f, 0.34f));
            Stretch(well.rectTransform, 5f, 5f, 5f, 5f);
            _bannerFill = MakePanel(well.transform, "Fill", _pillSprite, new Color(0.30f, 0.92f, 0.20f));
            _bannerFill.rectTransform.anchorMin = Vector2.zero;
            _bannerFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            foreach (var i in band.GetComponentsInChildren<Graphic>(true)) i.raycastTarget = false;

            var use = MakeBarBtn(hud, "WandUse", "btn_green_large", "Use", 66, () => { if (_mode == PowerMode.Wand) RunPower(WandStrike()); });
            Place(use.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(440f, 150f));
            _wandUse = use.gameObject;

            MakeSocket(hud, BSPower.Wand, 0f, 1);
            MakeSocket(hud, BSPower.Unlimited, 0f, 0);
            MakeSocket(hud, BSPower.Rocket, 1f, 1);
            MakeSocket(hud, BSPower.Giant, 1f, 0);

            BuildIntro(hud);
            ClearPower();
        }

        const float TableFoot = 0.62f; // the table's lower edge, from the top of the screen

        void MakeSocket(Transform hud, BSPower p, float side, int row)
        {
            var s = _sockets[(int)p] = new Socket();
            var btn = MakeArtBtn(hud, "Power" + p, "btn_booster", () => PressPower(p));
            s.Disc = btn.GetComponent<Image>();
            s.Rt = s.Disc.rectTransform;
            // Royal Smash's places: the upper row half a button under the table's edge, the lower one 1.12 buttons further, whatever
            // the shape of the screen (the table stands at the same share of every screen).
            const float big = 172f;
            Center(s.Rt, new Vector2(side, 1f - TableFoot), new Vector2(side < 0.5f ? 112f : -112f, -big * (0.95f + row * 1.12f)), new Vector2(big, big + 2f));
            s.Glow = MakeArt(s.Rt, "Glow", "Festival/fx_coin_glow", new Color(0.45f, 1f, 0.35f, 0.9f));
            Center(s.Glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
            s.Icon = MakeArt(s.Rt, "Icon", "Festival/" + BSPowers.Of(p).Icon, Color.white);
            float size = p == BSPower.Rocket ? 112f : 124f;
            Center(s.Icon.rectTransform, new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(size, size));
            s.Badge = MakeArt(s.Rt, "Badge", "Festival/ui_count_badge", Color.white);
            Center(s.Badge.rectTransform, new Vector2(0.88f, 0.14f), Vector2.zero, new Vector2(70f, 70f));
            s.Count = MakeTxt(s.Badge.transform, "Cnt", "0", 34, Color.white);
            Stretch(s.Count.rectTransform);
            s.Plus = MakeArt(s.Rt, "Plus", "Festival/btn_plus", Color.white);
            Center(s.Plus.rectTransform, new Vector2(0.88f, 0.14f), Vector2.zero, new Vector2(66f, 66f));
            foreach (var i in new[] { s.Glow, s.Icon, s.Badge, s.Plus }) i.raycastTarget = false;
        }

        void BuildIntro(Transform hud)
        {
            _introShade = MakePanel(hud, "PowerIntro", null, new Color(0f, 0.01f, 0.06f, 0.80f), false);
            Stretch(_introShade.rectTransform);
            _introTop = (RectTransform)MakeGroup(hud, "PowerIntroTop").transform;
            var ring = MakeArt(_introTop, "Ring", "Festival/fx_coin_glow", new Color(0.45f, 1f, 0.35f, 1f));
            _introRing = ring.rectTransform;
            _introArrow = MakeArt(_introTop, "Arrow", "Festival/icon_drop_arrow", Color.white).rectTransform;
            var bubble = MakePanel(_introTop, "Bubble", Fest("ui_offer_panel"), Color.white);
            _introBubble = bubble.rectTransform;
            Center(_introBubble, new Vector2(0.5f, 0f), new Vector2(0f, 900f), new Vector2(760f, 270f));
            _introTxt = MakeTxt(bubble.transform, "Txt", "", 50, Navy, TextAnchor.MiddleCenter, false);
            Stretch(_introTxt.rectTransform, 40, 24, 40, 56);
            var face = MakePanel(bubble.transform, "Face", null, Color.white, false);
            Center(face.rectTransform, TopMid, new Vector2(0f, 84f), new Vector2(230f, 230f));
            face.sprite = Fest("avatar_seagull");
            var frame = MakeArt(face.transform, "Frame", "Festival/ui_avatar_frame", Color.white, false);
            Stretch(frame.rectTransform, -10, -10, -10, -10);
            foreach (var g in _introTop.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        }

        // ---------------------------------------------------------------- the buttons

        void RefreshPowers()
        {
            var gm = BSGameManager.Instance;
            if (gm == null || _sockets[0] == null) return;
            foreach (BSPower p in Enum.GetValues(typeof(BSPower)))
            {
                var s = _sockets[(int)p];
                bool open = BSPowers.Open(p);
                int n = gm.Reviewing ? Mathf.Max(3, BSPowers.Count(p)) : BSPowers.Count(p);
                s.Disc.sprite = Fest(open ? "btn_booster" : "btn_booster_locked");
                s.Icon.enabled = open;
                s.Badge.gameObject.SetActive(open && n > 0);
                s.Plus.gameObject.SetActive(open && n == 0);
                s.Count.text = n.ToString();
            }
        }

        /// Out of balls with pieces still standing, or "Continue?" open: no power can start (as in Royal Smash); the buttons
        /// stand pale and a tap on them is no tap at all. Not while a power is going on, nor during Unlimited Balls.
        static bool PowersAsleep
        {
            get
            {
                var gm = BSGameManager.Instance;
                if (gm == null) return false;
                if (gm.State == BSGameState.FailOffer) return true;
                return gm.State == BSGameState.Playing && gm.BallsLeft <= 0 && !gm.FreeShots && gm.ClearedObjects < gm.TotalObjects;
            }
        }

        bool _asleepShown;

        void ShowPowersAsleep()
        {
            bool asleep = PowersAsleep && _mode == PowerMode.None;
            if (asleep == _asleepShown) return;
            _asleepShown = asleep;
            // They look as always; a tap on one only does nothing (PressPower).
            BSPerf.Log(asleep ? "POWERS asleep: out of balls" : "POWERS awake");
        }

        void PressPower(BSPower p)
        {
            var gm = BSGameManager.Instance;
            if (gm.State != BSGameState.Playing) return;
            if (PowersAsleep && _mode == PowerMode.None) return;
            _idle = 0f;
            if (_mode == PowerMode.Intro)
            {
                if (p != _power) return;
                ClearPower();
                StartPower(p);
                return;
            }
            if (_mode != PowerMode.None)
            {
                // Tapped again before it was used: put back, nothing spent.
                if (p == _power && !_powerSpent && _mode != PowerMode.WandActing) ClearPower();
                return;
            }
            var info = BSPowers.Of(p);
            if (!BSPowers.Open(p)) { ShowToast($"{info.Name} unlocks at Level {info.Unlock}"); return; }
            if (!gm.Reviewing && BSPowers.Count(p) <= 0) { OpenPowerBuy(p); return; }
            if (gm.BallsLeft <= 0) return;
            StartPower(p);
        }

        void StartPower(BSPower p)
        {
            var gm = BSGameManager.Instance;
            if (p == BSPower.Rocket)
            {
                gm.UseRocketBooster();
                if (gm.RocketsOut) ShowBanner(p);
                return;
            }
            _power = p;
            _powerSpent = false;
            _powerClock = 0f;
            BSAudioManager.Instance?.PlayUi("unlock");
            ShowBanner(p);
            _sockets[(int)p].Glow.enabled = true;
            if (p == BSPower.Wand)
            {
                _mode = PowerMode.Wand;
                gm.HoldFire = true;
                gm.ShowCannon(0);
                RunPower(WandRise());
            }
            else if (p == BSPower.Giant)
            {
                _mode = PowerMode.Giant;
                gm.GiantNext = true;
                gm.ShowCannon(2);
            }
            else
            {
                _mode = PowerMode.Unlimited;
                gm.FreeShots = true;
            }
        }

        void ShowBanner(BSPower p)
        {
            var info = BSPowers.Of(p);
            var title = string.IsNullOrEmpty(info.Title) || BSLoc.Active ? null : Fest(info.Title); // the drawn titles are English words
            _bannerTitle.enabled = title != null;
            _bannerTitle.sprite = title;
            _bannerName.text = title != null ? "" : info.Name;
            _bannerHint.text = info.Hint;
            _bannerBar.SetActive(p == BSPower.Unlimited);
            FillBar(1f);
            if (_bannerOn) return;
            _bannerOn = true;
            _banner.alpha = 0f;
            _banner.gameObject.SetActive(true);
        }

        bool _bannerOn;

        /// The banner comes as the shots and the gear go, and they come back as it goes.
        void TickBanner()
        {
            float to = _bannerOn ? 1f : 0f;
            if (_banner.gameObject.activeSelf)
            {
                _banner.alpha = Mathf.MoveTowards(_banner.alpha, to, Time.deltaTime / 0.18f);
                if (!_bannerOn && _banner.alpha <= 0f) _banner.gameObject.SetActive(false);
            }
            float rest = _banner.gameObject.activeSelf ? 1f - _banner.alpha : 1f;
            _hudShots.alpha = _hudGear.alpha = rest;
            _hudGear.blocksRaycasts = !_bannerOn;
        }

        static Sprite CreateBandSprite()
        {
            const int n = 128;
            var t = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            {
                float down = 1f - y / (n - 1f);
                float a = down < 0.6f ? Mathf.Lerp(0.94f, 0.78f, down / 0.6f) : Mathf.Lerp(0.78f, 0f, Mathf.SmoothStep(0f, 1f, (down - 0.6f) / 0.4f));
                t.SetPixel(0, y, new Color(0.02f, 0.05f, 0.22f, a));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f));
        }

        void SpendPower()
        {
            if (_powerSpent) return;
            _powerSpent = true;
            if (!BSGameManager.Instance.Reviewing) BSPowers.Add(_power, -1);
            BSGameManager.Instance.CountPower(_power);
            RefreshPowers();
        }

        /// Back to plain play, from wherever it was.
        void ClearPower()
        {
            if (_powerRun != null) StopCoroutine(_powerRun);
            _powerRun = null;
            _mode = PowerMode.None;
            _bannerOn = false;
            _staff.gameObject.SetActive(false);
            _staffGlow.gameObject.SetActive(false);
            _wandUse.SetActive(false);
            _introShade.gameObject.SetActive(false);
            _introTop.gameObject.SetActive(false);
            foreach (var s in _sockets)
            {
                s.Glow.enabled = false;
                s.Rt.localRotation = Quaternion.identity;
            }
            var gm = BSGameManager.Instance;
            if (gm == null) return;
            gm.HoldFire = gm.FreeShots = gm.GiantNext = false;
            gm.ShowCannon(1);
        }

        /// A new level: whatever was going on is over, and the powers not met yet are waiting to be shown.
        void ReadyPowers()
        {
            ClearPower();
            _idle = 0f;
            _toMeet.Clear();
            var gm = BSGameManager.Instance;
            foreach (BSPower p in Enum.GetValues(typeof(BSPower)))
            {
                if (BSPowers.Of(p).Gift == 0) continue;
                // Looking a level through shows it where it belongs, and leaves the player's own as it was.
                if (gm.Reviewing ? gm.CurrentLevel == BSPowers.Of(p).Unlock : BSPowers.Open(p) && !BSPowers.Met(p)) _toMeet.Add(p);
            }
        }

        public void PowerShot()
        {
            _idle = 0f;
            if (_mode == PowerMode.Unlimited) SpendPower();
            else if (_mode == PowerMode.Giant)
            {
                SpendPower();
                BSGameManager.Instance.GiantNext = false;
                BSGameManager.Instance.HoldFire = true;
                _mode = PowerMode.GiantFlying;
                _powerClock = 2.2f; // should it strike nothing
            }
        }

        public void PowerLanded()
        {
            if (_mode == PowerMode.GiantFlying) _powerClock = Mathf.Min(_powerClock, 0.9f);
        }

        void RunPower(IEnumerator run)
        {
            if (_powerRun != null) StopCoroutine(_powerRun);
            _powerRun = StartCoroutine(run);
        }

        void FillBar(float k)
        {
            _bannerFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.08f, k), 1f);
            _bannerFill.rectTransform.offsetMin = new Vector2(5f, 5f);
            _bannerFill.rectTransform.offsetMax = new Vector2(-5f, -5f);
        }

        void TickPowers()
        {
            var gm = BSGameManager.Instance;
            if (gm == null || _sockets[0] == null || !_hudRoot.activeSelf) return;
            if (_bannerOn && _mode == PowerMode.None && !gm.RocketsOut) _bannerOn = false;
            TickBanner();
            ShowPowersAsleep();
            if (gm.State != BSGameState.Playing)
            {
                if (_mode != PowerMode.None) ClearPower();
                return;
            }
            float dt = Time.deltaTime;
            if (_mode != PowerMode.None)
                _sockets[(int)_power].Glow.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 6f));

            switch (_mode)
            {
                case PowerMode.None:
                    if (_shopOver || _loadingScreen.activeSelf || _gameMenu.gameObject.activeSelf || _giftLayer.activeSelf) return;
                    foreach (var o in Overlays) if (o != null && o.activeSelf) return;
                    if (_toMeet.Count > 0)
                    {
                        OpenIntro(_toMeet[0]);
                        return;
                    }
                    _idle += dt;
                    if (_idle > 7f) Nudge();
                    break;
                case PowerMode.Intro:
                    _introRing.localScale = Vector3.one * (1f + 0.10f * Mathf.Sin(Time.time * 6f));
                    _introRing.localRotation = Quaternion.Euler(0f, 0f, Time.time * 40f);
                    _introArrow.position = _sockets[(int)_power].Rt.position;
                    _introArrow.anchoredPosition += new Vector2(0f, 178f + 22f * Mathf.Abs(Mathf.Sin(Time.time * 4.4f)));
                    break;
                case PowerMode.Unlimited:
                    if (!_powerSpent) break;
                    _powerClock += dt;
                    FillBar(1f - _powerClock / UnlimitedSeconds);
                    if (_powerClock >= UnlimitedSeconds) ClearPower();
                    break;
                case PowerMode.GiantFlying:
                    _powerClock -= dt;
                    if (_powerClock <= 0f) ClearPower();
                    break;
                case PowerMode.Wand:
                    Sway(Mathf.Sin(Time.time * 2.4f) * 4f);
                    break;
            }
        }

        /// Left alone for a while, the buttons shake one after another.
        void Nudge()
        {
            _idle = 1f;
            for (int i = 0; i < 4; i++)
            {
                var p = (BSPower)(_nudge++ % 4);
                if (!BSPowers.Open(p)) continue;
                StartCoroutine(Wiggle(_sockets[(int)p].Rt));
                return;
            }
        }

        IEnumerator Wiggle(RectTransform rt)
        {
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 26f) * 11f * (1f - t / 0.7f));
                yield return null;
            }
            rt.localRotation = Quaternion.identity;
        }

        // ---------------------------------------------------------------- shown for the first time

        void OpenIntro(BSPower p)
        {
            var gm = BSGameManager.Instance;
            _toMeet.Remove(p);
            if (!gm.Reviewing) BSPowers.Meet(p);
            RefreshPowers();
            _mode = PowerMode.Intro;
            _power = p;
            gm.HoldFire = true;
            BSAudioManager.Instance?.PlayUi("popupOpen");

            var socket = _sockets[(int)p].Rt;
            _introShade.transform.SetAsLastSibling();
            _introTop.SetAsLastSibling();
            socket.SetAsLastSibling(); // over the shade, under nothing
            _introShade.gameObject.SetActive(true);
            _introTop.gameObject.SetActive(true);
            _introTxt.text = $"Tap the button to use:\n<color=#C9181F>{BSPowers.Of(p).Name}!</color>";
            Center(_introRing, socket.anchorMin, socket.anchoredPosition, new Vector2(380f, 380f));
            Center(_introArrow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 148f));
            RunPower(IntroIn());
        }

        IEnumerator IntroIn()
        {
            var g = Group(_introTop.gameObject);
            g.blocksRaycasts = false;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = t / 0.35f;
                g.alpha = Mathf.Clamp01(k * 2f);
                _introShade.color = new Color(0f, 0.01f, 0.06f, 0.80f * k);
                float s = k - 1f;
                _introBubble.localScale = Vector3.one * (1f + 2.2f * s * s * s + 1.2f * s * s);
                yield return null;
            }
            g.alpha = 1f;
            _introShade.color = new Color(0f, 0.01f, 0.06f, 0.80f);
            _introBubble.localScale = Vector3.one;
        }

        // ---------------------------------------------------------------- the magic wand

        Vector2 OnLayer(Vector3 world)
        {
            Vector2 v = BSGameManager.Instance.MainCamera.WorldToViewportPoint(world);
            return Vector2.Scale(v - Vector2.one * 0.5f, _powerLayer.rect.size);
        }

        void Sway(float degrees)
        {
            _staff.localRotation = Quaternion.Euler(0f, 0f, degrees);
            Vector2 star = (Vector2)(_staff.localRotation * new Vector3(0f, _staff.sizeDelta.y * 0.82f * _staff.localScale.y, 0f));
            _staffGlow.anchoredPosition = _staff.anchoredPosition + star;
            _staffGlow.localRotation = Quaternion.Euler(0f, 0f, Time.time * 30f);
            _staffGlow.localScale = _staff.localScale * (1f + 0.07f * Mathf.Sin(Time.time * 5f));
        }

        IEnumerator WandRise()
        {
            var gm = BSGameManager.Instance;
            _staff.anchoredPosition = OnLayer(new Vector3(0f, gm.TableTopY, gm.ActiveTableZ)) + new Vector2(0f, -40f);
            _staff.gameObject.SetActive(true);
            _staffGlow.gameObject.SetActive(true);
            _wandUse.SetActive(true);
            BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Exp(-9f * t) * Mathf.Cos(13f * t);
                _staff.localScale = Vector3.one * Mathf.Max(0.01f, k);
                _wandUse.transform.localScale = Vector3.one * Mathf.Max(0.01f, k);
                yield return null;
            }
            _staff.localScale = _wandUse.transform.localScale = Vector3.one;
        }

        /// Waved to and fro, leaving glitter behind it, then down into the top of the stack.
        IEnumerator WandStrike()
        {
            var gm = BSGameManager.Instance;
            _mode = PowerMode.WandActing;
            SpendPower();
            _wandUse.SetActive(false);
            _staff.localScale = Vector3.one;
            BSAudioManager.Instance?.PlayUi("whoosh");
            float from = 0f, sinceSpark = 0f;
            foreach (var (to, seconds) in new[] { (-31f, 0.32f), (31f, 0.48f), (-28f, 0.44f), (20f, 0.41f) })
            {
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    float k = t / seconds;
                    Sway(Mathf.Lerp(from, to, k * k * (3f - 2f * k)));
                    sinceSpark += Time.deltaTime;
                    if (sinceSpark > 0.025f)
                    {
                        sinceSpark = 0f;
                        StartCoroutine(Glitter(_staffGlow.anchoredPosition));
                    }
                    yield return null;
                }
                from = to;
            }
            // Turned over, its star comes down on the topmost pieces.
            Vector2 top = OnLayer(gm.StackTopPoint()), at = _staff.anchoredPosition;
            Vector2 end = top + new Vector2(_staff.sizeDelta.y * 0.52f, _staff.sizeDelta.y * 0.62f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                float k = t / 0.3f;
                _staff.anchoredPosition = Vector2.Lerp(at, end, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 160f);
                Sway(Mathf.Lerp(from, 140f, k * k));
                yield return null;
            }
            BSAudioManager.Instance?.PlayUi("unlock");
            BSAudioManager.Instance?.Knock(0.7f);
            gm.ClearTopmost(WandClears);
            for (int i = 0; i < 26; i++) StartCoroutine(Glitter(top + UnityEngine.Random.insideUnitCircle * 60f, 460f));
            var g = Group(_staff.gameObject);
            var gg = Group(_staffGlow.gameObject);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                g.alpha = gg.alpha = 1f - t / 0.5f;
                yield return null;
            }
            g.alpha = gg.alpha = 1f;
            _powerRun = null;
            ClearPower();
        }

        IEnumerator Glitter(Vector2 at, float throwBy = 90f)
        {
            bool star = UnityEngine.Random.value < 0.4f;
            var img = MakeArt(_powerLayer, "Glitter", star ? "Festival/icon_score_star" : "Festival/fx_coin_glow", star ? Color.white : new Color(1f, 0.45f, 0.9f, 1f));
            img.raycastTarget = false;
            float size = star ? UnityEngine.Random.Range(22f, 40f) : UnityEngine.Random.Range(50f, 110f), life = UnityEngine.Random.Range(0.45f, 0.85f);
            Center(img.rectTransform, new Vector2(0.5f, 0.5f), at, Vector2.one * size);
            Vector2 way = UnityEngine.Random.insideUnitCircle * throwBy;
            var c = img.color;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                img.rectTransform.anchoredPosition = at + way * (1f - (1f - k) * (1f - k)) + new Vector2(0f, -120f * k * k);
                img.rectTransform.localScale = Vector3.one * (1f - k * k);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 260f);
                img.color = new Color(c.r, c.g, c.b, 1f - k * k);
                yield return null;
            }
            Destroy(img.gameObject);
        }

        // ---------------------------------------------------------------- none left: one for a video, or for coins

        GameObject _powerBuy, _pbWatch;
        RectTransform _pbBuy;
        Image _pbIcon, _pbAdIcon;
        Text _pbTitle, _pbHint, _pbAmount, _pbAd, _pbCost, _pbCoins;
        BSPower _pbPower;

        void BuildPowerBuy(Transform root)
        {
            _powerBuy = MakeModal(root, "PowerBuy", 880f, 1080f, out var card);
            var pill = MakeBar(_powerBuy.transform, "CoinPill", "ui_counter");
            Place(pill.rectTransform, new Vector2(0f, 1f), new Vector2(54f, -120f), new Vector2(250f, 78f));
            Center(MakeArt(pill.transform, "Coin", "Festival/icon_coin", Color.white).rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(100f, 100f));
            _pbCoins = MakeTxt(pill.transform, "Txt", "0", 40, Color.white);
            Stretch(_pbCoins.rectTransform, 80, 0, 14, 0);

            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            _pbTitle = MakeTxt(plate.transform, "Title", "", 62, Color.white);
            Stretch(_pbTitle.rectTransform, 0, 16, 0, 0);
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_powerBuy));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));

            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 440f));
            Center(MakeArt(info.transform, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.45f, 0.9f)).rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(400f, 400f));
            _pbIcon = MakeArt(info.transform, "Icon", "Festival/icon_power_wand", Color.white);
            Center(_pbIcon.rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(250f, 250f));
            _pbAmount = MakeTxt(info.transform, "Amount", "x1", 72, Color.white);
            Center(_pbAmount.rectTransform, new Vector2(0.5f, 0.60f), new Vector2(128f, -84f), new Vector2(160f, 90f));
            _pbHint = MakeTxt(info.transform, "Hint", "", 36, Color.white);
            Center(_pbHint.rectTransform, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(690f, 56f));
            _pbHint.resizeTextForBestFit = true;
            _pbHint.resizeTextMinSize = 24;
            _pbHint.resizeTextMaxSize = 36;

            var mid = new Vector2(0.5f, 0.5f);
            var ad = MakeBarBtn(card, "WatchAd", "btn_purple_large", null, 0, PowerForVideo);
            _pbWatch = ad.gameObject;
            Center(ad.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 352f), new Vector2(640f, 172f));
            Center(MakeArt(ad.transform, "Video", "Festival/icon_video", Color.white).rectTransform, new Vector2(0f, 0.5f), new Vector2(104f, 4f), new Vector2(104f, 104f));
            _pbAd = MakeTxt(ad.transform, "Lbl", "", 50, Color.white);
            Stretch(_pbAd.rectTransform, 160, 8, 30, 0);
            var buy = MakeBarBtn(card, "Buy", "btn_green_large", null, 0, PowerForCoins);
            _pbBuy = buy.GetComponent<RectTransform>();
            Center(_pbBuy, new Vector2(0.5f, 0f), new Vector2(0f, 162f), new Vector2(640f, 172f));
            Center(MakeTxt(buy.transform, "Lbl", "Buy", 58, Color.white).rectTransform, mid, new Vector2(-130f, 4f), new Vector2(200f, 80f));
            Center(MakeArt(buy.transform, "Coin", "Festival/icon_coin", Color.white).rectTransform, mid, new Vector2(12f, 4f), new Vector2(86f, 86f));
            _pbCost = MakeTxt(buy.transform, "Cost", "", 60, Color.white);
            Center(_pbCost.rectTransform, mid, new Vector2(142f, 4f), new Vector2(180f, 80f));
        }

        void OpenPowerBuy(BSPower p)
        {
            var info = BSPowers.Of(p);
            _pbPower = p;
            _pbTitle.text = info.Name;
            _pbIcon.sprite = Fest(info.Icon);
            _pbAmount.text = "x" + info.Pack;
            // The rocket's card: only for coins, the words large under the picture.
            bool rocket = p == BSPower.Rocket;
            _pbHint.text = rocket ? "Blast the stack with Rockets!" : info.Hint;
            _pbHint.color = rocket ? Color.white : Navy;
            _pbHint.resizeTextMaxSize = rocket ? 50 : 36;
            Center(_pbHint.rectTransform, new Vector2(0.5f, rocket ? 0f : 0.12f), new Vector2(0f, rocket ? -92f : 0f), new Vector2(rocket ? 760f : 690f, rocket ? 76f : 56f));
            foreach (var edge in _pbHint.GetComponents<Shadow>()) edge.enabled = rocket;
            Center(_pbIcon.rectTransform, new Vector2(0.5f, rocket ? 0.52f : 0.60f), Vector2.zero, Vector2.one * (rocket ? 330f : 250f));
            Center(_pbAmount.rectTransform, new Vector2(0.5f, rocket ? 0.52f : 0.60f), rocket ? new Vector2(168f, -108f) : new Vector2(128f, -84f), new Vector2(190f, 100f));
            bool video = !rocket && BSAds.ShopVideos;
            _pbWatch.SetActive(video);
            _pbBuy.anchoredPosition = new Vector2(0f, rocket ? 200f : video ? 162f : 250f);
            _pbAd.text = p == BSPower.Unlimited ? "+1 Free" : "+1 " + info.Name;
            _pbCost.text = info.Price.ToString(System.Globalization.CultureInfo.InvariantCulture); // as on the shop's shelf
            _pbCoins.text = BSGameManager.Instance.Coins.ToString();
            OpenCard(_powerBuy);
        }

        void PowerForVideo() => WatchAd(() => WonPower(_pbPower, 1));

        void PowerForCoins()
        {
            var info = BSPowers.Of(_pbPower);
            if (!BSGameManager.Instance.Spend(info.Price, "buy_" + info.Key)) { OpenShopOver(); return; }
            WonPower(_pbPower, info.Pack);
        }

        void WonPower(BSPower p, int n)
        {
            if (_powerBuy.activeSelf && p == _pbPower) CloseCard(_powerBuy);
            BSPowers.Add(p, n);
            ShowGift(BSPowers.Of(p).Icon, "+" + n, !_shopOver && _hudRoot.activeSelf && BSGameManager.Instance.State == BSGameState.Playing ? _sockets[(int)p].Rt : null);
        }

        // ---------------------------------------------------------------- what was won, big in the middle

        GameObject _giftLayer;
        RectTransform _giftGlow, _giftIcon;
        Text _giftTxt;

        void BuildGiftLayer(Transform root)
        {
            var dim = MakePanel(root, "GiftLayer", null, new Color(0f, 0.01f, 0.06f, 0.82f), false);
            Stretch(dim.rectTransform);
            _giftLayer = dim.gameObject;
            var mid = new Vector2(0.5f, 0.56f);
            _giftGlow = MakeArt(dim.transform, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.40f, 1f)).rectTransform;
            Center(_giftGlow, mid, Vector2.zero, new Vector2(900f, 900f));
            var icon = MakeArt(dim.transform, "Icon", "Festival/icon_coin", Color.white);
            _giftIcon = icon.rectTransform;
            Center(_giftIcon, mid, Vector2.zero, new Vector2(380f, 380f));
            _giftTxt = MakeTxt(dim.transform, "Txt", "", 92, Color.white);
            Center(_giftTxt.rectTransform, mid, new Vector2(0f, -290f), new Vector2(960f, 130f));
            _giftLayer.SetActive(false);
        }

        void ShowGift(string art, string label, RectTransform to = null) => StartCoroutine(GiftRun(art, label, to));

        /// Coins bought or won (already added): shown big, then they fly up into the counter at the top left of what is open.
        void ShowCoins(string art, string label, int coins, Action done = null)
        {
            // The counter the player looks at: the shop's when the shop is open, else the home page's (a deal bought from its card).
            var counter = _shopOver || _shopPopup.activeInHierarchy ? _shopCoinsTxt : _failPopup.activeSelf ? _failCoinsTxt : _menuCoinsTxt;
            _coinsOnWay += coins;
            TickFlightWall(); // at once, not from the next frame
            counter.text = (BSGameManager.Instance.Coins - coins).ToString();
            StartCoroutine(GiftRun(art, label, null, coins, counter, done));
        }

        int _coinsOnWay; // bought, but not yet in the counter the player looks at

        IEnumerator GiftRun(string art, string label, RectTransform to, int coins = 0, Text counter = null, Action done = null)
        {
            while (_giftLayer.activeSelf) yield return null;
            _giftIcon.GetComponent<Image>().sprite = Fest(art);
            _giftTxt.text = label;
            _giftIcon.anchoredPosition = Vector2.zero;
            ShowNow(_giftLayer);
            var g = Group(_giftLayer);
            BSAudioManager.Instance?.PlayUi("unlock");
            for (float t = 0f; t < 1.7f; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Exp(-9f * t) * Mathf.Cos(12f * t);
                g.alpha = Mathf.Clamp01(t / 0.12f);
                _giftIcon.localScale = _giftTxt.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, k);
                _giftGlow.localScale = Vector3.one * Mathf.Clamp01(t / 0.3f);
                _giftGlow.localRotation = Quaternion.Euler(0f, 0f, t * 34f);
                yield return null;
            }
            Vector3 from = _giftIcon.position;
            if (coins > 0)
                StartCoroutine(FlyCoinsRoutine(coins, BSGameManager.Instance.Coins, counter, _giftLayer.transform.parent, from, () =>
                {
                    _coinsOnWay -= coins;
                    // The other pages' counters, too, which may have been written while the coins were in the air.
                    foreach (var t in new[] { _menuCoinsTxt, _shopCoinsTxt }) t.text = (BSGameManager.Instance.Coins - _coinsOnWay).ToString();
                    done?.Invoke();
                }));
            if (to != null) BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.4f;
                k *= k;
                if (to != null)
                {
                    _giftIcon.position = Vector3.Lerp(from, to.position, k);
                    _giftIcon.localScale = Vector3.one * Mathf.Lerp(1f, 0.33f, k);
                    _giftGlow.localScale = Vector3.one * (1f - k);
                    _giftTxt.rectTransform.localScale = Vector3.one * (1f - k);
                }
                else g.alpha = 1f - k;
                yield return null;
            }
            HideNow(_giftLayer);
            RefreshPowers();
            if (to != null) StartCoroutine(Jump(to, 0.25f, 0.35f));
        }
    }
}
