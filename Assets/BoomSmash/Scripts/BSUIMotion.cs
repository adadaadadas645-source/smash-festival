using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// How screens come and go, with Royal Smash's times and sounds: pages fade, cards rise, the bottom bar's tab slides.
    public partial class BSUIController
    {
        public const float LoadingFade = 0.26f, PageFade = 0.24f;
        const float TabFade = 0.26f, ScreenIn = 0.16f, ScreenOut = 0.22f, ShadeIn = 0.14f, ShadeOut = 0.18f;

        readonly Dictionary<GameObject, Coroutine> _fades = new Dictionary<GameObject, Coroutine>();
        readonly Dictionary<GameObject, Vector2> _cardRest = new Dictionary<GameObject, Vector2>();

        static CanvasGroup Group(GameObject go) => go.TryGetComponent<CanvasGroup>(out var g) ? g : go.AddComponent<CanvasGroup>();

        void StopFade(GameObject go)
        {
            if (_fades.TryGetValue(go, out var c) && c != null) StopCoroutine(c);
            _fades.Remove(go);
        }

        void ShowNow(GameObject go)
        {
            StopFade(go);
            var g = Group(go);
            g.alpha = 1f;
            g.blocksRaycasts = true;
            go.SetActive(true);
        }

        void HideNow(GameObject go)
        {
            if (go.activeSelf) BSCannon.ClosedAt = Time.frameCount;
            StopFade(go);
            go.SetActive(false);
        }

        void FadeIn(GameObject go, float seconds, Action done = null)
        {
            StopFade(go);
            var g = Group(go);
            float from = go.activeSelf ? g.alpha : 0f;
            // Opened afresh it starts clear; caught on its way out it turns back from where it is.
            if (go.activeSelf && g.blocksRaycasts) from = 0f;
            g.alpha = from;
            g.blocksRaycasts = true;
            go.SetActive(true);
            _fades[go] = StartCoroutine(Fade(g, from, 1f, seconds, done));
        }

        void FadeOut(GameObject go, float seconds)
        {
            if (!go.activeSelf) return;
            BSCannon.ClosedAt = Time.frameCount;
            StopFade(go);
            var g = Group(go);
            g.blocksRaycasts = false; // a touch meant for what is behind it gets there
            _fades[go] = StartCoroutine(Fade(g, g.alpha, 0f, seconds, () => go.SetActive(false)));
        }

        IEnumerator Fade(CanvasGroup g, float from, float to, float seconds, Action done)
        {
            for (float t = 0f; t < seconds; t += Mathf.Min(Time.deltaTime, 0.05f))
            {
                float k = t / seconds;
                g.alpha = Mathf.Lerp(from, to, 1f - (1f - k) * (1f - k));
                yield return null;
            }
            g.alpha = to;
            done?.Invoke();
        }

        // ------------------------------------------------------------------ Full pages and cards

        void OpenPage(GameObject page)
        {
            BSPerf.Mark("page " + page.name);
            FadeIn(page, ScreenIn);
        }

        void ClosePage(GameObject page) => FadeOut(page, ScreenOut);

        /// The shade fades in; the card rises a little and grows into place.
        void OpenCard(GameObject shade)
        {
            FadeIn(shade, ShadeIn);
            StartCoroutine(Rise(shade));
        }

        void CloseCard(GameObject shade) => FadeOut(shade, ShadeOut);

        IEnumerator Rise(GameObject shade)
        {
            var card = (RectTransform)shade.transform.Find("Panel");
            if (!_cardRest.TryGetValue(shade, out var rest)) _cardRest[shade] = rest = card.anchoredPosition;
            var g = Group(card.gameObject);
            for (float t = 0f; t < 0.38f; t += Mathf.Min(Time.deltaTime, 0.05f))
            {
                float k = 1f - Mathf.Pow(1f - t / 0.38f, 3f);
                g.alpha = Mathf.Min(1f, k * 3f);
                card.anchoredPosition = rest + new Vector2(0f, -72f * (1f - k));
                card.localScale = Vector3.one * (0.94f + 0.06f * k);
                yield return null;
            }
            g.alpha = 1f;
            card.anchoredPosition = rest;
            card.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ Bottom bar

        const float NavTabW = 380f;
        const float NavHigh = 214f, TabHigh = 286f; // on a phone with a plain lower edge

        RectTransform _menuPlay, _shopView;
        /// The level button's height over the screen's lower edge, the bar and the home strip aside (Dec 23 2026, on the
        /// owner's word: two steps of 30 higher, then one back down: 468 -> 498). The canvas scales by width and height
        /// together, so it is the same share of the screen on every phone and tablet, clear of the side badges at both edges.
        const float PlayOverBar = 498f;
        float _navLift = -1f;

        /// Where the phone keeps a strip of its lower edge for itself (the home bar), all of it stands that much taller,
        /// so that the icons and names are clear of it; the level button keeps its distance above.
        void FitNav()
        {
            float screen = ((RectTransform)_menuRoot.transform).rect.height;
            float strip = Screen.height > 0 ? Mathf.Clamp(Screen.safeArea.yMin / Screen.height, 0f, 0.06f) * screen : 0f;
            float lift = Mathf.Round(strip * 0.45f);
            if (Mathf.Approximately(lift, _navLift)) return;
            _navLift = lift;
            ((RectTransform)_nav.transform).sizeDelta = new Vector2(0f, NavHigh + lift);
            _navPanel.sizeDelta = new Vector2(NavTabW, TabHigh + lift);
            _rankPanel.offsetMin = new Vector2(_rankPanel.offsetMin.x, NavHigh + lift + 30f);
            _menuPlay.anchoredPosition = new Vector2(0f, lift + PlayOverBar); // stays where it is whatever the bar's height
            if (!_shopOver) _shopView.offsetMin = new Vector2(0f, NavHigh + lift - 6f);
        }
        /// The lower edge of the pavilion's last step in bg_home, as a share of the picture's height from its top.
        const float StepLine = 0.626f;
        /// The level button's top stays this far under that step. Where that leaves it lower than PlayHeightMin (a tablet, a
        /// short phone), the button comes down nearer the bar instead, never closer to it than PlayOverNav.
        const float StepGap = 14f, PlayHeightMin = 200f, PlayOverNav = 40f;
        readonly Vector3[] _bgCorners = new Vector3[4];

        /// On every phone and tablet the level button stays under the pavilion's steps (owner's word, Dec 26 2026): the home
        /// picture is cut to the screen's shape, so where the steps fall changes with it; the button is made lower where it
        /// would reach them (up to PlayHeight where there is room).
        void FitPlay()
        {
            var root = (RectTransform)_menuRoot.transform;
            if (_menuPlay == null || !(root.Find("BG") is RectTransform bg)) return;
            bg.GetWorldCorners(_bgCorners);
            float bottom = root.InverseTransformPoint(_bgCorners[0]).y, top = root.InverseTransformPoint(_bgCorners[1]).y;
            float step = Mathf.Lerp(top, bottom, StepLine) - root.rect.yMin; // measured up from the page's lower edge
            float lift = Mathf.Max(0f, _navLift);
            float low = lift + PlayOverBar;
            if (step - StepGap - low < PlayHeightMin) low = Mathf.Max(NavHigh + lift + PlayOverNav, step - StepGap - PlayHeightMin);
            float high = Mathf.Clamp(step - StepGap - low, 120f, PlayHeight);
            if (Mathf.Abs(_menuPlay.anchoredPosition.y - low) > 0.5f) _menuPlay.anchoredPosition = new Vector2(0f, Mathf.Round(low));
            if (Mathf.Abs(_menuPlay.sizeDelta.y - high) > 0.5f) _menuPlay.sizeDelta = new Vector2(PlayWidth, Mathf.Round(high));
        }

        static readonly (string icon, string label)[] NavTabs = { ("icon_shop", "Shop"), ("icon_home", "Home"), ("icon_trophy", "Leaderboard") };

        CanvasGroup _nav;
        RectTransform _navPanel;
        readonly RectTransform[] _navCells = new RectTransform[3];
        readonly RectTransform[] _navIcons = new RectTransform[3];
        readonly Text[] _navLabels = new Text[3];
        readonly float[] _navOn = { 0f, 1f, 0f }, _navSpeed = new float[3], _navFrom = new float[3];
        int _tab = 1;
        float _navX = 1f, _navXFrom = 1f, _navT = 9f;

        GameObject TabPage(int tab) => tab == 0 ? _shopPopup : _rankPopup;

        void BuildNav(Transform root)
        {
            var bar = MakeArt(root, "BottomNav", "Festival/ui_nav_bar", Color.white, false);
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, NavHigh);
            _nav = bar.gameObject.AddComponent<CanvasGroup>();

            var panel = MakePanel(bar.transform, "ActiveTab", Fest("ui_nav_tab_active"), Color.white);
            panel.pixelsPerUnitMultiplier = 738f / NavTabW;
            panel.raycastTarget = false;
            _navPanel = panel.rectTransform;
            Place(_navPanel, Vector2.zero, Vector2.zero, new Vector2(NavTabW, TabHigh));

            for (int i = 0; i < NavTabs.Length; i++)
            {
                int tab = i;
                var cell = MakePanel(bar.transform, "Tab" + i, null, Color.clear, false);
                _navCells[i] = cell.rectTransform;
                Place(_navCells[i], Vector2.zero, Vector2.zero, new Vector2(NavTabW, NavHigh));
                _navCells[i].pivot = new Vector2(0.5f, 0f);
                cell.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    BSAudioManager.Instance?.PlayUi("tap");
                    SelectTab(tab);
                });
                var icon = MakeArt(cell.transform, "Ic", "Festival/" + NavTabs[i].icon, Color.white);
                icon.raycastTarget = false;
                _navIcons[i] = icon.rectTransform;
                Center(_navIcons[i], new Vector2(0.5f, 0f), Vector2.zero, new Vector2(160f, 160f));
                _navLabels[i] = MakeTxt(cell.transform, "Lbl", NavTabs[i].label, 38, Color.white);
                _navLabels[i].raycastTarget = false;
                Center(_navLabels[i].rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(330f, 50f));
            }
        }

        void SelectTab(int tab)
        {
            if (tab == _tab) return;
            int was = _tab;
            BSPerf.Mark("tab " + tab);
            if (tab == 2) RefreshRank();
            if (tab == 0) FillShop();
            _tab = tab;
            _navT = 0f;
            _navXFrom = _navX;
            Array.Copy(_navOn, _navFrom, 3);
            Array.Clear(_navSpeed, 0, 3);

            // The new page fades in over the old one; a page lying above the new one fades off it.
            int other = tab == 1 ? 2 - was : 1;
            if (other != 1) HideNow(TabPage(other));
            if (tab == 1) FadeOut(TabPage(was), TabFade);
            else if (tab == 0 && was == 2)
            {
                ShowNow(_shopPopup);
                FadeOut(_rankPopup, TabFade);
            }
            else FadeIn(TabPage(tab), TabFade, () => { if (was != 1) HideNow(TabPage(was)); });
            if (tab == 2) FirstGuide(_rankInfo);
        }

        void ResetTabs()
        {
            if (_shopOver) EndShopOver();
            HideNow(_shopPopup);
            HideNow(_rankPopup);
            _tab = 1;
            _navX = 1f;
            _navT = 9f;
            for (int i = 0; i < 3; i++) _navOn[i] = i == 1 ? 1f : 0f;
        }

        /// The gold tab slides across (220 ms); the chosen icon hops up past its size and settles, the old one sinks back.
        void TickNav()
        {
            if (_nav == null || !_nav.gameObject.activeSelf) return;
            FitNav();
            FitPlay();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _navT += dt;
            float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(_navT / 0.22f), 3f);
            _navX = Mathf.Lerp(_navXFrom, _tab, slide);
            if (_navT > 3f) _navX = _navXFrom = _tab;

            float w = ((RectTransform)_nav.transform).rect.width, side = (w - NavTabW) * 0.5f;
            _navPanel.anchoredPosition = new Vector2(side * _navX, 0f);
            for (int i = 0; i < 3; i++)
            {
                if (i != _tab) _navOn[i] = Mathf.Lerp(_navFrom[i], 0f, Mathf.Clamp01(_navT / 0.16f));
                else if (_navT < 0.14f)
                {
                    float k = 1f - _navT / 0.14f;
                    _navOn[i] = Mathf.Lerp(_navFrom[i], 1.12f, 1f - k * k);
                }
                else
                    for (int s = 0; s < 8; s++)
                    {
                        _navSpeed[i] += ((1f - _navOn[i]) * 220f - _navSpeed[i] * 9f) * dt / 8f;
                        _navOn[i] += _navSpeed[i] * dt / 8f;
                    }

                // The tabs not chosen share what the gold one leaves free.
                float before = Mathf.Clamp01(i - _navX), after = Mathf.Clamp01(_navX - i);
                float left = side * i + (NavTabW - side) * before;
                float width = Mathf.Lerp(NavTabW, side, before + after);
                _navCells[i].sizeDelta = new Vector2(width, NavHigh + _navLift);
                var at = _navCells[i].anchoredPosition;
                at.x = left + width * 0.5f;
                _navCells[i].anchoredPosition = at;

                float m = Mathf.Clamp01(_navOn[i]);
                _navIcons[i].anchoredPosition = new Vector2(0f, _navLift + Mathf.Lerp(106f, 178f, m));
                _navIcons[i].localScale = Vector3.one * (0.82f + 0.14f * _navOn[i]);
                _navLabels[i].rectTransform.anchoredPosition = new Vector2(0f, _navLift + 62f - 16f * (1f - m));
                _navLabels[i].color = new Color(1f, 1f, 1f, m);
            }
        }
    }
}
