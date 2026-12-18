using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The Duck Race's page: the pond with the three leaders, the multiplier, the racers' list, its info and prize cards.
    public partial class BSUIController
    {
        const float PondH = 900f, CupListTop = 1200f;

        GameObject _cupPage, _cupInfo, _cupPrize, _cupClose, _cupStreak, _cupResult;
        Text _cupTimer, _cupBadgeTxt, _cupPrizeTxt, _cupPrizeCoins, _cupPlace, _cupPlacePrize, _cupEndTxt, _cupNote, _cupPrizeName;
        Image _cupPlacePile, _cupPrizePile;
        RectTransform _cupPanel, _cupToTop, _cupToFoot;
        bool _cupOver; // the page shows how the last race ended
        int _cupMyPlace;
        ScrollRect _cupScroll;
        readonly RectTransform[] _ducks = new RectTransform[3];
        readonly Vector2[] _duckRest = new Vector2[3];
        readonly List<RankSlot> _cupRows = new List<RankSlot>();
        RankSlot _cupMe;
        int _cupSecond = -1;
        Image _pondBg;
        Material _pondWater;
        readonly float[] _duckSize = new float[3], _duckFoot = new float[3];

        void BuildCupPage(Transform root)
        {
            _cupBadgeTxt = _menuRoot.transform.Find("EventDuck/Pill/Txt").GetComponent<Text>();

            _cupPage = MakePage(root, "CupPage");
            var page = _cupPage.transform;
            var view = new GameObject("Pond", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            view.SetParent(page, false);
            view.anchorMin = new Vector2(0f, 1f);
            view.anchorMax = Vector2.one;
            view.pivot = new Vector2(0.5f, 1f);
            view.anchoredPosition = Vector2.zero;
            view.sizeDelta = new Vector2(0f, PondH);
            _pondBg = MakeCoverBg(view, "cup_bg_water", 1312f / 1199f);
            _pondBg.raycastTarget = false;
            _pondWater = new Material(Resources.Load<Shader>("Shaders/PondWater"));
            _pondWater.SetTexture("_MaskTex", Fest("cup_water_mask").texture);
            _pondWater.SetTexture("_WaterTex", Resources.Load<Texture2D>("Gameplay/tex_water"));
            _pondBg.material = _pondWater;
            var edge = MakePanel(page, "Edge", null, new Color(1f, 0.76f, 0.10f), false);
            edge.rectTransform.anchorMin = new Vector2(0f, 1f);
            edge.rectTransform.anchorMax = Vector2.one;
            edge.rectTransform.sizeDelta = new Vector2(0f, 10f);
            edge.rectTransform.anchoredPosition = new Vector2(0f, -PondH);

            // Each duck: where it floats, its size, and where the empty medal is in its picture.
            MakeDuck(view, 1, "cup_duck_silver", new Vector2(-318f, -704f), 300f, new Vector2(0.4925f, 0.275f), 0.885f);
            MakeDuck(view, 2, "cup_duck_bronze", new Vector2(318f, -704f), 288f, new Vector2(0.4975f, 0.262f), 0.93f);
            MakeDuck(view, 0, "cup_duck_gold", new Vector2(0f, -668f), 372f, new Vector2(0.495f, 0.228f), 0.955f);

            var plate = MakeArt(page, "Title", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(580f, 168f));
            Stretch(MakeTxt(plate.transform, "Text", "Duck Race", 64, Color.white).rectTransform, 0, 12, 0, 0);
            var timer = MakeBar(page, "Timer", "ui_timer");
            timer.raycastTarget = false;
            Center(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -306f), new Vector2(256f, 70f));
            var clock = MakeClock(timer.transform);
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(62f, 62f));
            _cupTimer = MakeTxt(timer.transform, "Left", "", 34, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_cupTimer.rectTransform, 66, 0, 12, 0);
            var info = MakeArtBtn(page, "Info", "btn_info", () => OpenGuide(_cupInfo));
            Place(info.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(34f, -128f), new Vector2(124f, 124f));
            var close = MakeArtBtn(page, "Close", "btn_close", () => ClosePage(_cupPage));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-34f, -128f), new Vector2(124f, 124f));
            _cupClose = close.gameObject;

            _cupStreak = Group(page, "Streak");
            BuildMultiplier(_cupStreak.transform);
            BuildCupList(page);
            BuildCupResult(page);
            _cupPage.SetActive(false);
            BuildCupInfo(root);
            BuildCupPrize(root);
        }

        void MakeDuck(Transform pond, int place, string art, Vector2 at, float size, Vector2 medal, float foot)
        {
            var duck = MakeArt(pond, "Duck" + (place + 1), "Festival/" + art, Color.white);
            duck.raycastTarget = false;
            _ducks[place] = duck.rectTransform;
            _duckRest[place] = at;
            _duckSize[place] = size;
            _duckFoot[place] = size * (foot - 0.5f);
            Center(duck.rectTransform, new Vector2(0.5f, 1f), at, new Vector2(size, size));
            var n = MakeTxt(duck.transform, "Place", (place + 1).ToString(), Mathf.RoundToInt(size * 0.15f), Color.white);
            Center(n.rectTransform, medal, Vector2.zero, new Vector2(size * 0.25f, size * 0.25f));
        }

        static GameObject Group(Transform page, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(page, false);
            Stretch((RectTransform)go.transform);
            return go;
        }

        /// A race that is over: the player's place and prize over the final list, and Claim under it.
        void BuildCupResult(Transform page)
        {
            _cupResult = Group(page, "Result");
            var t = _cupResult.transform;
            var top = new Vector2(0.5f, 1f);
            Center(MakeTxt(t, "Rank", "Rank", 46, Color.white).rectTransform, top, new Vector2(-250f, -950f), new Vector2(300f, 60f));
            Center(MakeTxt(t, "Prize", "Prize", 46, Color.white).rectTransform, top, new Vector2(250f, -950f), new Vector2(300f, 60f));
            var sign = MakeBar(t, "Place", "ui_name_field");
            sign.raycastTarget = false;
            Center(sign.rectTransform, top, new Vector2(-250f, -1056f), new Vector2(250f, 116f));
            _cupPlace = MakeTxt(sign.transform, "N", "", 76, Color.white);
            Stretch(_cupPlace.rectTransform, 16, 4, 16, 4);
            _cupPlacePile = MakeArt(t, "Pile", "Festival/coins_small", Color.white);
            _cupPlacePile.raycastTarget = false;
            Center(_cupPlacePile.rectTransform, top, new Vector2(250f, -1034f), new Vector2(184f, 117f));
            _cupPlacePrize = MakeTxt(t, "N", "", 52, Color.white);
            Center(_cupPlacePrize.rectTransform, top, new Vector2(250f, -1126f), new Vector2(300f, 64f));

            var claim = MakeBarBtn(t, "Claim", "btn_green_large", "Claim", 62, ClaimCup);
            Place(claim.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(500f, 156f));
            _cupEndTxt = claim.GetComponentInChildren<Text>();

            _cupToTop = ListTab("ToTop", "Top", new Vector2(0.5f, 1f), 1f);
            _cupToFoot = ListTab("ToBottom", "Bottom", new Vector2(0.5f, 0f), 0f);
        }

        /// A small tab on the list's edge that runs it to that end.
        RectTransform ListTab(string name, string label, Vector2 edge, float end)
        {
            var img = MakeBar(_cupPanel, name, "ui_badge_label");
            img.color = new Color(0.10f, 0.12f, 0.42f, 0.88f);
            var rt = img.rectTransform;
            Center(rt, edge, Vector2.zero, new Vector2(210f, 62f));
            Stretch(MakeTxt(rt, "Txt", label, 34, Color.white).rectTransform);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi("tap");
                StartCoroutine(RunList(end));
            });
            return rt;
        }

        IEnumerator RunList(float end)
        {
            _cupScroll.velocity = Vector2.zero;
            float from = _cupScroll.verticalNormalizedPosition;
            for (float t = 0f; t < 0.35f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                _cupScroll.verticalNormalizedPosition = Mathf.Lerp(from, end, 1f - Mathf.Pow(1f - t / 0.35f, 3f));
                yield return null;
            }
            _cupScroll.verticalNormalizedPosition = end;
        }

        /// The player's own row waits at the edge of the final list behind which it is, and is gone while the list shows it.
        void MoveMyRow()
        {
            var view = _cupScroll.viewport;
            float seen = view.rect.height, at = _cupScroll.content.anchoredPosition.y, row = 8f + (_cupMyPlace - 1) * RankRowStep;
            bool above = row < at - 4f, below = row + RankRowH > at + seen + 4f;
            _cupMe.Row.gameObject.SetActive(above || below);
            var me = _cupMe.Row.rectTransform;
            me.anchorMin = new Vector2(0f, above ? 1f : 0f);
            me.anchorMax = new Vector2(1f, above ? 1f : 0f);
            me.pivot = new Vector2(0.5f, above ? 1f : 0f);
            me.anchoredPosition = new Vector2(0f, above ? -24f : 24f);
            float longest = _cupScroll.content.rect.height - seen;
            _cupToTop.gameObject.SetActive(at > 30f);
            _cupToFoot.gameObject.SetActive(at < longest - 30f);
            _cupToTop.anchoredPosition = new Vector2(0f, above ? -168f : -54f);
            _cupToFoot.anchoredPosition = new Vector2(0f, below ? 168f : 54f);
        }

        readonly Image[] _multParts = new Image[4];
        readonly Text[] _multTxts = new Text[4];

        /// The multiplier's steps side by side, each pointing to the next; the one the next level is counted with is green.
        void BuildMultiplier(Transform page)
        {
            var top = new Vector2(0.5f, 1f);
            var hint = MakeTxt(page, "Hint", "Win without losing to raise your multiplier!", 42, Color.white);
            Center(hint.rectTransform, top, new Vector2(0f, -966f), new Vector2(940f, 60f));
            Fit(hint, 42);
            var track = MakeArt(page, "Track", "Festival/mult_track", Color.white);
            track.raycastTarget = false;
            Center(track.rectTransform, top, new Vector2(0f, -1092f), new Vector2(1040f, 157f));
            track.transform.localScale = Vector3.one * 0.9f;
            for (int i = 0; i < 4; i++)
            {
                var part = MakeArt(track.transform, "Step" + i, "Festival/mult_mid", Color.white);
                part.raycastTarget = false;
                Center(part.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 244f, 0f), new Vector2(284f, 136f));
                _multParts[i] = part;
                _multTxts[i] = MakeTxt(part.transform, "X", "x" + BSDuckRace.Multipliers[i], 58, Navy);
                // The point of one step lies in the notch of the next: the middle of what is seen.
                Stretch(_multTxts[i].rectTransform, i == 0 ? 12 : 40, 6, i == 3 ? 12 : 30, 6);
            }
        }

        void ShowMultiplier(int step)
        {
            for (int i = 0; i < 4; i++)
            {
                bool on = i == step;
                _multParts[i].sprite = Fest((i == 0 ? "mult_first" : i == 3 ? "mult_last" : "mult_mid") + (on ? "_on" : ""));
                _multParts[i].transform.localScale = Vector3.one;
                _multTxts[i].color = on ? Color.white : Navy;
                _multTxts[i].GetComponent<Outline>().enabled = on;
            }
            // Its gold edge lies over both neighbours.
            _multParts[step].transform.SetAsLastSibling();
        }

        IEnumerator RaiseMultiplier(int step)
        {
            ShowMultiplier(step);
            BSAudioManager.Instance?.PlayUi("unlock");
            var part = _multParts[step].transform;
            for (float t = 0f; t < 0.3f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                part.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(t / 0.3f * Mathf.PI));
                yield return null;
            }
            part.localScale = Vector3.one;
        }

        Text BuoyText(Transform buoy, int size)
        {
            var t = MakeTxt(buoy, "X", "", size, Color.white);
            t.rectTransform.anchorMin = new Vector2(0.2f, 0.25f);
            t.rectTransform.anchorMax = new Vector2(0.8f, 0.75f);
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            Fit(t, size);
            return t;
        }

        static void DressBuoy(Image buoy, string text, bool on)
        {
            buoy.sprite = Fest(on ? "cup_buoy_on" : "cup_buoy_off");
            var t = buoy.transform.Find("X").GetComponent<Text>();
            t.text = text;
            t.color = on ? Color.white : Navy;
            t.GetComponent<Outline>().enabled = on;
        }

        void BuildCupList(Transform page)
        {
            var panel = MakePanel(page, "Panel", Fest("rank_panel"), Color.white);
            panel.pixelsPerUnitMultiplier = 1.4f;
            Stretch(panel.rectTransform, 12f, 36f, 12f, CupListTop);
            _cupPanel = panel.rectTransform;
            BSMaxWidth.Limit(_cupPanel, 1240f);
            var view = new GameObject("List", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            view.transform.SetParent(panel.transform, false);
            view.GetComponent<Image>().color = Color.clear;
            Stretch((RectTransform)view.transform, 24f, 152f, 24f, 26f);
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view.transform, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 10f + BSDuckRace.Racers * RankRowStep);
            _cupScroll = view.GetComponent<ScrollRect>();
            _cupScroll.content = content;
            _cupScroll.viewport = (RectTransform)view.transform;
            _cupScroll.horizontal = false;

            for (int i = 0; i < BSDuckRace.Racers; i++)
            {
                var slot = MakeCupRow(content, "rank_row", RankRowH, i + 1);
                var rt = slot.Row.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-12f, RankRowH);
                rt.anchoredPosition = new Vector2(0f, -8f - i * RankRowStep);
                _cupRows.Add(slot);
            }
            _cupNote = MakeTxt(panel.transform, "Note", "", 44, Color.white);
            Center(_cupNote.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(820f, 120f));
            _cupMe = MakeCupRow(panel.transform, "rank_row_me", 112f, 0);
            var me = _cupMe.Row.rectTransform;
            me.anchorMin = Vector2.zero;
            me.anchorMax = new Vector2(1f, 0f);
            me.pivot = new Vector2(0.5f, 0f);
            me.anchoredPosition = new Vector2(0f, 28f);
            me.sizeDelta = new Vector2(-44f, 114f);
        }

        /// A leaderboard row that counts ducks and shows its place's prize.
        RankSlot MakeCupRow(Transform parent, string sprite, float height, int place)
        {
            var slot = MakeRankRow(parent, sprite, height);
            slot.Score.transform.parent.Find("Star").GetComponent<Image>().sprite = Fest("icon_duck");
            Fit(slot.Name, 40);
            int prize = BSDuckRace.PrizeOf(place)?.coins ?? 0;
            Stretch(slot.Name.rectTransform, 216, 0, prize > 0 ? 452 : 262, 0);
            if (place == 0) return slot;
            var right = new Vector2(1f, 0.5f);
            var coin = MakeArt(slot.Row.transform, "PrizeCoin", "Festival/icon_coin", Color.white);
            coin.raycastTarget = false;
            Center(coin.rectTransform, right, new Vector2(-412f, 0f), new Vector2(58f, 58f));
            var t = MakeTxt(slot.Row.transform, "Prize", prize.ToString(), 34, new Color(1f, 0.88f, 0.30f), TextAnchor.MiddleLeft);
            Center(t.rectTransform, right, new Vector2(-322f, 0f), new Vector2(112f, 50f));
            DressPlace(slot, place);
            return slot;
        }

        /// What a row shows of its place: the number, a star under the first three, the prize of the first ten.
        void DressPlace(RankSlot slot, int place)
        {
            if (slot.Place == place) return;
            slot.Place = place;
            slot.Rank.text = place.ToString();
            var badge = slot.Rank.transform.parent.GetComponent<Image>();
            bool star = place <= 3;
            badge.sprite = star ? Fest("rank_star_" + (place == 1 ? "gold" : place == 2 ? "silver" : "bronze")) : _circleSprite;
            badge.color = star ? Color.white : RankNavy;
            badge.rectTransform.sizeDelta = Vector2.one * (star ? 88f : 72f);
            int prize = BSDuckRace.PrizeOf(place)?.coins ?? 0;
            slot.Row.transform.Find("PrizeCoin").gameObject.SetActive(prize > 0);
            var t = slot.Row.transform.Find("Prize").GetComponent<Text>();
            t.gameObject.SetActive(prize > 0);
            t.text = prize.ToString();
        }

        CanvasGroup _duckBadgeGroup;
        GameObject _duckLock;

        /// Before its level the race's badge stands pale with a padlock; a tap says when it opens.
        void ShowDuckLock()
        {
            if (_duckBadgeGroup == null)
            {
                var badge = _menuRoot.transform.Find("EventDuck");
                _duckBadgeGroup = badge.gameObject.AddComponent<CanvasGroup>();
                var lockArt = MakeArt(badge, "Lock", "Festival/btn_booster_locked", Color.white);
                lockArt.raycastTarget = false;
                Place(lockArt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(96f, 96f));
                lockArt.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
                _duckLock = lockArt.gameObject;
            }
            bool open = BSDuckRace.Open;
            if (_duckLock.activeSelf == open) BSPerf.Log(open ? "DUCK race open" : $"DUCK race locked till level {BSDuckRace.OpensAt}");
            _duckBadgeGroup.alpha = open ? 1f : 0.55f;
            _duckLock.SetActive(!open);
            _duckLock.transform.SetAsLastSibling();
        }

        void OpenCup()
        {
            if (!BSDuckRace.Open) { ShowToast($"Duck Race unlocks at Level {BSDuckRace.OpensAt}"); return; }
            // How the last race ended comes first.
            if (BSBackend.RaceEnded != null) { OpenCupEnd(); return; }
            ShowCupMode(false);
            ShowMultiplier(BSDuckRace.Step);
            BSDuckRace.Seen();
            FillCup();
            _cupScroll.verticalNormalizedPosition = 1f;
            OpenPage(_cupPage);
            FirstGuide(_cupInfo);
            BSBackend.RefreshRace(ok =>
            {
                if (!_cupPage.activeSelf || _cupOver || _cupRising) return;
                FillCup();
                if (!ok && BSDuckRace.Board() == null) _cupNote.text = "No internet connection";
            });
        }

        void OpenCupEnd()
        {
            _cupEnd = BSBackend.RaceEnded;
            ShowCupMode(true);
            FillCup();
            _cupScroll.verticalNormalizedPosition = 1f;
            int prize = _cupEnd.prize?.coins ?? 0;
            _cupPlace.text = "#" + _cupMyPlace;
            _cupPlacePile.gameObject.SetActive(prize > 0);
            if (prize > 0) _cupPlacePile.sprite = Fest(PileOf(prize));
            _cupPlacePrize.text = prize > 0 ? prize.ToString() : "-";
            _cupPlacePrize.rectTransform.anchoredPosition = new Vector2(250f, prize > 0 ? -1126f : -1056f);
            _cupEndTxt.text = prize > 0 ? "Claim" : "Continue";
            BSAudioManager.Instance?.PlayUi("popupOpen");
            OpenPage(_cupPage);
        }

        static string PileOf(int coins) => coins >= 1000 ? "coins_large" : coins >= 500 ? "coins_medium" : "coins_small";

        static string Coins(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);

        void ShowCupMode(bool over)
        {
            _cupOver = over;
            _cupSecond = -1;
            _cupStreak.SetActive(!over);
            _cupResult.SetActive(over);
            _cupClose.SetActive(!over);
            _cupToTop.gameObject.SetActive(over);
            _cupToFoot.gameObject.SetActive(over);
            _cupPanel.offsetMin = new Vector2(_cupPanel.offsetMin.x, over ? 272f : 36f);
            Stretch(_cupScroll.viewport, 24f, over ? 26f : 152f, 24f, 26f);
            _cupMe.Row.gameObject.SetActive(true);
            _cupScroll.enabled = true;
            for (int i = 0; i < _cupRows.Count; i++) _cupRows[i].Row.rectTransform.anchoredPosition = new Vector2(0f, -8f - i * RankRowStep);
            var me = _cupMe.Row.rectTransform;
            me.anchorMin = Vector2.zero;
            me.anchorMax = new Vector2(1f, 0f);
            me.pivot = new Vector2(0.5f, 0f);
            me.anchoredPosition = new Vector2(0f, 28f);
            _cupMe.Row.transform.SetAsLastSibling();
        }

        BSBackend.DuckResult _cupEnd;
        string _cupRace; // the race the open page shows

        void FillCup()
        {
            var board = _cupOver ? new List<BSBackend.Row>(_cupEnd.rows) : BSDuckRace.Board();
            int n = board?.Count ?? 0;
            for (int i = 0; i < _cupRows.Count; i++)
            {
                bool on = i < n;
                _cupRows[i].Row.gameObject.SetActive(on);
                if (!on) continue;
                Fill(_cupRows[i], board[i]);
                DressPlace(_cupRows[i], board[i].rank);
                _cupRows[i].Row.sprite = Fest(board[i].me ? "rank_row_me" : "rank_row");
            }
            var me = board?.Find(r => r.me);
            _cupMyPlace = me?.rank ?? 0;
            Fill(_cupMe, new BSBackend.Row { name = PlayerName, avatar = PlayerAvatar, points = me?.points ?? 0 });
            _cupMe.Rank.text = me != null ? _cupMyPlace.ToString() : "-";
            _cupNote.text = n == 0 ? "Loading..." : "";
        }

        void TickCup()
        {
            if (_cupPage == null) return;
            if (_cupPage.activeSelf) MovePond();
            if (_cupPage.activeSelf && _cupOver) MoveMyRow();

            var left = BSDuckRace.Left;
            if (left.Seconds == _cupSecond) return;
            _cupSecond = left.Seconds;
            ShowDuckLock();
            _cupBadgeTxt.text = BSDuckRace.Open ? BSRankData.Short(left) : "Level " + BSDuckRace.OpensAt;
            _cupTimer.text = _cupOver ? "Finished" : _cupBadgeTxt.text;
            // A race that ended: its results open on the home page, when nothing else is going on there.
            BSBackend.RaceChanged();
            // It ended while its page is open: the page goes, and the results come by themselves.
            if (!_cupPage.activeSelf) _cupRace = null;
            else if (!_cupOver && !_cupRising)
            {
                if (_cupRace != null && _cupRace != BSDuckRace.Id) ClosePage(_cupPage);
                _cupRace = BSDuckRace.Id;
            }
            AskName();
            if (DemoPrizesAsked && !_prizeDemo && !_cupRising && !_balComing && HomeIsFree()) { StartCoroutine(DemoPrizes()); return; }
            if (_prizeDemo) return;
            if ((BSBackend.RaceEnded == null && BSBackend.NextPrize == null) || _cupRising || _balComing || !HomeIsFree()) return;
            if (BSBackend.RaceEnded != null) OpenCupEnd();
            else StartCoroutine(RankPrize(BSBackend.NextPrize));
        }

        /// The swell at a point of the pond (the same as in PondWater.shader), so the ducks ride the waves that are drawn.
        static float Swell(float x, float z, float t) =>
            0.5f * Mathf.Sin(x * 4f + z * 7f + t * 1.5f) + 0.3f * Mathf.Sin(x * -7f + z * 5f + t * 2.1f + 1f) + 0.2f * Mathf.Sin(x * 3f - z * 13f + t * 2.9f);

        void MovePond()
        {
            float t = Time.unscaledTime;
            // The picture covers the pond's window: its scale there, and the window's points in its pixels (1312 x 1199).
            float k = 1199f / Mathf.Max(1f, _pondBg.rectTransform.rect.height);
            for (int i = 0; i < 3; i++)
            {
                float px = _duckRest[i].x * k, depth = (-PondH / 2f - _duckRest[i].y + _duckFoot[i] * 0.72f) * k + 599.5f - 275f;
                float x = px / depth, z = 900f / depth;
                float up = Swell(x, z, t), tilt = Swell(x + 0.06f, z, t) - Swell(x - 0.06f, z, t);
                float drift = Mathf.Sin(t * 0.7f + i * 2.1f) * 5f;
                _ducks[i].anchoredPosition = _duckRest[i] + new Vector2(drift, up * 13f);
                _ducks[i].localRotation = Quaternion.Euler(0f, 0f, tilt * 7f);
                _pondWater.SetVector(i == 0 ? "_Duck0" : i == 1 ? "_Duck1" : "_Duck2", new Vector4(656f + px + drift * k, depth + 275f, _duckSize[i] * 0.9f * k, 0f));
            }
            // The ropes run half way between the middle duck and those beside it.
            float at = (-PondH / 2f + 700f) * k + 599.5f - 275f;
            _pondWater.SetFloat("_Lane", 166f * k / at);
            _pondWater.SetFloat("_T", t);
        }

        RectTransform TitledCard(Transform root, string name, string title, float height, out GameObject shade)
        {
            shade = MakeModal(root, name, 890f, height, out var card);
            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 110f), new Vector2(800f, 232f));
            Stretch(MakeTxt(plate.transform, "Title", title, 64, Color.white).rectTransform, 0, 16, 0, 0);
            return card;
        }

        void BuildCupInfo(Transform root)
        {
            // Under its own name, so that it is shown once to those who know the race without its multiplier.
            _cupInfo = MakeGuide(root, "CupMultiplierInfo", "Duck Race",
                ("info_step_cans", "Win levels <color=#FF4A5E>without losing!</color>"),
                ("info_step_mult", "<color=#6BEA2A>Raise</color> your multiplier!"),
                ("info_step_winner", "Collect more <color=#FFC92B>ducks</color> than the others!"));
            var step = _cupInfo.transform.Find("Step1");
            var high = MakeTxt(step, "High", "x" + BSDuckRace.Multipliers[3], 78, Color.white);
            high.rectTransform.anchorMin = new Vector2(0.33f, 0.46f);
            high.rectTransform.anchorMax = new Vector2(0.95f, 0.83f);
            var low = MakeTxt(step, "Low", "x" + BSDuckRace.Multipliers[0], 70, Navy);
            low.GetComponent<Outline>().enabled = false;
            low.rectTransform.anchorMin = new Vector2(0.28f, 0.04f);
            low.rectTransform.anchorMax = new Vector2(0.90f, 0.36f);
            foreach (var t in new[] { high, low }) t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            GuideWarning(_cupInfo, "icon_heart_broken", "If you <color=#D9201A>lose a level</color>, your multiplier <color=#D9201A>resets!</color>");
        }

        RectTransform _cupPrizePlate, _cupPrizeHead, _cupPrizeBox, _cupPrizeTap, _cupPrizeGlow;
        bool _cupTapped;

        /// Over the dark home page: the race's name, the player's place and the coins won, until a tap takes them.
        void BuildCupPrize(Transform root)
        {
            var dim = MakePanel(root, "CupPrize", null, new Color(0f, 0f, 0.04f, 0.97f), false);
            Stretch(dim.rectTransform, -4f, -4f, -4f, -4f);
            _cupPrize = dim.gameObject;
            var tap = _cupPrize.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => _cupTapped = true);
            var top = new Vector2(0.5f, 1f);
            // A festival evening behind it, when its picture is there; the plain dark otherwise.
            if (Fest("prize_bg_festival") != null)
            {
                var bg = MakeCoverBg(dim.transform, "prize_bg_festival", 850f / 1850f);
                bg.raycastTarget = false;
                bg.color = new Color(0.78f, 0.78f, 0.84f, 1f);
            }

            _cupPrizePlate = new GameObject("Plate", typeof(RectTransform)).GetComponent<RectTransform>();
            _cupPrizePlate.SetParent(dim.transform, false);
            Center(_cupPrizePlate, top, new Vector2(0f, -230f), new Vector2(700f, 202f));
            for (int side = -1; side <= 1; side += 2)
            {
                var leaf = MakeArt(_cupPrizePlate, "Leaves", "Festival/prop_palm_leaves", Color.white);
                leaf.raycastTarget = false;
                Center(leaf.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(side * 330f, 4f), new Vector2(300f, 235f));
                leaf.rectTransform.localScale = new Vector3(side, 1f, 1f);
            }
            var plate = MakeArt(_cupPrizePlate, "Art", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Stretch(plate.rectTransform);
            _cupPrizeName = MakeTxt(_cupPrizePlate, "Title", "Duck Race", 68, Color.white);
            Stretch(_cupPrizeName.rectTransform, 0, 14, 0, 0);

            var head = MakeTxt(dim.transform, "Head", "Congratulations!", 104, new Color(1f, 0.80f, 0.16f));
            _cupPrizeHead = head.rectTransform;
            Center(_cupPrizeHead, top, new Vector2(0f, -440f), new Vector2(1000f, 130f));
            _cupPrizeTxt = MakeTxt(dim.transform, "Place", "", 54, Color.white);
            Center(_cupPrizeTxt.rectTransform, top, new Vector2(0f, -550f), new Vector2(860f, 80f));
            Fit(_cupPrizeTxt, 54);
            _cupPrizeTxt.horizontalOverflow = HorizontalWrapMode.Wrap;

            _cupPrizeBox = new GameObject("Coins", typeof(RectTransform)).GetComponent<RectTransform>();
            _cupPrizeBox.SetParent(dim.transform, false);
            Center(_cupPrizeBox, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 300f));
            if (Fest("prize_pedestal") != null)
            {
                var stand = MakeArt(dim.transform, "Pedestal", "Festival/prize_pedestal", Color.white);
                stand.raycastTarget = false;
                _cupPrizeStand = stand.rectTransform;
                Center(_cupPrizeStand, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(620f, 266f));
                _cupPrizeStand.SetSiblingIndex(_cupPrizeBox.GetSiblingIndex());
            }
            var glow = MakeArt(_cupPrizeBox, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.40f, 1f));
            glow.raycastTarget = false;
            _cupPrizeGlow = glow.rectTransform;
            Center(_cupPrizeGlow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 820f));
            _cupPrizePile = MakeArt(_cupPrizeBox, "Pile", "Festival/coins_medium", Color.white);
            _cupPrizePile.raycastTarget = false;
            Stretch(_cupPrizePile.rectTransform);
            _cupPrizeCoins = MakeTxt(_cupPrizeBox, "N", "", 100, Color.white);
            Center(_cupPrizeCoins.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -74f), new Vector2(600f, 130f));
            _cupPrizeMore = new GameObject("More", typeof(RectTransform)).GetComponent<RectTransform>();
            _cupPrizeMore.SetParent(_cupPrizeBox, false);
            Center(_cupPrizeMore, new Vector2(0.5f, 0f), new Vector2(0f, -250f), new Vector2(700f, 220f));

            var touch = MakeTxt(dim.transform, "Tap", "Tap to Claim", 62, Color.white);
            _cupPrizeTap = touch.rectTransform;
            Center(_cupPrizeTap, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(900f, 90f));
            _cupPrize.SetActive(false);
        }

        RectTransform _cupPrizeMore, _cupPrizeStand;

        void ClaimCup()
        {
            if (!_cupOver || _cupPrize.activeSelf) return;
            if (_cupEnd.prize != null && _cupEnd.prize.coins > 0) StartCoroutine(CupWon());
            else
            {
                BSBackend.Take(_cupEnd);
                StartCoroutine(NextRace(0f));
            }
        }

        IEnumerator CupWon()
        {
            yield return PrizeShow("Duck Race", $"Your race rank: {_cupEnd.place}", new BSBackend.Prize { coins = _cupEnd.prize.coins }, PileOf(_cupEnd.prize.coins), _cupPage, () => BSBackend.Take(_cupEnd));
            yield return NextRace(2.6f);
        }

        /// The week's or the month's prize, over the home page.
        // ---------------------------------------------------------------- the prize screens shown one after another, on the simulator only

        const string DemoKey = "bs_demo_prizes";
        bool _prizeDemo;

        /// On the simulator, when the save says so: nothing is given, nothing is told to the server.
        static bool DemoPrizesAsked => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SIMULATOR_UDID")) && PlayerPrefs.GetInt(DemoKey, 0) == 1;

        IEnumerator DemoPrizes()
        {
            _prizeDemo = true;
            PlayerPrefs.DeleteKey(DemoKey);
            PlayerPrefs.Save();
            foreach (var kind in new[] { "week", "month" })
                for (int place = 1; place <= 3; place++)
                {
                    var prize = kind == "week"
                        ? new BSBackend.Prize { coins = new[] { 100, 75, 50 }[place - 1], rockets = place < 3 ? 1 : 0, lifeMinutes = new[] { 30, 15, 15 }[place - 1] }
                        : new BSBackend.Prize { coins = new[] { 300, 200, 150 }[place - 1], rockets = new[] { 2, 1, 1 }[place - 1], lifeMinutes = new[] { 60, 30, 15 }[place - 1], cup = true };
                    yield return RankPrize(new BSBackend.Waiting { kind = kind, period = "2026-11", scope = "world", place = place, prize = prize });
                    yield return new WaitForSecondsRealtime(0.6f);
                }
            _prizeDemo = false;
        }


        // ---------------------------------------------------------------- the week's and the month's first three: a chest opens

        RectTransform _rankChest, _rankPrizes;
        Image _rankStill;
        PackedFilm _rankFilm;
        static readonly Vector2 RankChestAt = new Vector2(0f, -330f), RankPrizesAt = new Vector2(0f, 330f), RankMouth = new Vector2(0f, -70f);

        void BuildRankChest()
        {
            if (_rankChest != null) return;
            var dim = _cupPrize.transform;
            _rankChest = new GameObject("Chest", typeof(RectTransform)).GetComponent<RectTransform>();
            _rankChest.SetParent(dim, false);
            Center(_rankChest, new Vector2(0.5f, 0.5f), RankChestAt, new Vector2(900f, 900f * 720f / 880f));
            // As on the balloon's page: the still stands exactly where the film's closed chest is.
            _rankStill = MakeArt(_rankChest, "Still", "Festival/balloon_chest", Color.white);
            _rankStill.raycastTarget = false;
            var s = _rankStill.rectTransform;
            s.anchorMin = new Vector2(154f / 880f, 1f - 657f / 720f);
            s.anchorMax = new Vector2(723f / 880f, 1f - 154f / 720f);
            s.offsetMin = s.offsetMax = Vector2.zero;
            _rankFilm = MakeFilm(_rankChest, "balloon_chest_open", false);
            if (_rankFilm != null) Stretch(_rankFilm.Screen.rectTransform);
            _rankPrizes = new GameObject("Prizes", typeof(RectTransform)).GetComponent<RectTransform>();
            _rankPrizes.SetParent(dim, false);
            Center(_rankPrizes, new Vector2(0.5f, 0.5f), RankPrizesAt, new Vector2(1000f, 320f));
            int at = _cupPrizeBox.GetSiblingIndex();
            _rankChest.SetSiblingIndex(at);
            _rankPrizes.SetSiblingIndex(at + 1);
        }

        /// The chest and its prizes, or the plain prize on its pedestal.
        void ShowRankChest(bool chest)
        {
            _cupPrizeBox.gameObject.SetActive(!chest);
            if (_cupPrizeStand != null) _cupPrizeStand.gameObject.SetActive(!chest);
            if (_rankChest == null) return;
            _rankChest.gameObject.SetActive(chest);
            _rankPrizes.gameObject.SetActive(chest);
        }

        IEnumerator RankChestShow(string name, string text, BSBackend.Prize prize, string cupArt, System.Action take)
        {
            BuildRankChest();
            ShowRankChest(true);
            _cupPrizeName.text = name;
            _cupPrizeTxt.text = text;
            for (int c = _rankPrizes.childCount - 1; c >= 0; c--) DestroyImmediate(_rankPrizes.GetChild(c).gameObject);
            var items = new List<(string art, string text, float size)>();
            if (cupArt != null) items.Add((cupArt, "", 220f));
            items.Add(("icon_coin", prize.coins.ToString(), 170f));
            if (prize.rockets > 0) items.Add(("icon_rockets", "+" + prize.rockets, 170f));
            if (prize.lifeMinutes > 0) items.Add(("icon_heart_infinite", LifeTime(prize.lifeMinutes), 170f));
            // The month's cup alone in the middle, up high; the rest in a row under it (or, without a cup, in the row up there).
            int first = cupArt != null ? 1 : 0, row = items.Count - first;
            float apart = Mathf.Min(300f, 1000f / Mathf.Max(1, row)), rowY = cupArt != null ? -215f : -40f;
            var rest = new Vector2[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                var slot = new GameObject("Prize" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                slot.SetParent(_rankPrizes, false);
                rest[i] = i < first ? new Vector2(0f, 0f) : new Vector2((i - first - (row - 1) / 2f) * apart, rowY);
                Center(slot, new Vector2(0.5f, 0.5f), rest[i], new Vector2(items[i].size, items[i].size));
                var pic = MakeArt(slot, "Icon", "Festival/" + items[i].art, Color.white);
                pic.raycastTarget = false;
                pic.preserveAspect = true;
                Stretch(pic.rectTransform);
                if (items[i].text.Length > 0)
                    Center(MakeTxt(slot, "N", items[i].text, 62, Color.white).rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -28f), new Vector2(260f, 80f));
                slot.localScale = Vector3.zero;
            }
            _rankStill.enabled = true;
            _rankStill.sprite = Fest("balloon_chest");
            _rankChest.localScale = Vector3.zero;
            _rankChest.localRotation = Quaternion.identity;
            _cupTapped = false;
            var parts = new[] { _cupPrizePlate, _cupPrizeHead, _cupPrizeTxt.rectTransform, _cupPrizeTap };
            foreach (var p in parts) p.localScale = Vector3.zero;
            var tap = Group(_cupPrizeTap.gameObject);
            tap.alpha = 0f;
            FadeIn(_cupPrize, ShadeIn);
            _cupPrize.transform.SetAsLastSibling();

            float filmAt = -1f, popped = 0f, ready = -1f;
            bool rang = false;
            int shown = 0;
            Vector2 from = RankChestAt + RankMouth - RankPrizesAt;
            for (float t = 0f; ; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                for (int i = 0; i < parts.Length - 1; i++) parts[i].localScale = Vector3.one * Popped(t - 0.12f - i * 0.16f);
                _rankChest.localScale = Vector3.one * Popped(t - 0.5f);
                if (t > 1.0f && filmAt < 0f) { filmAt = t; RunFilm(_rankFilm); }
                float now = filmAt < 0f ? -1f : t - filmAt;
                bool running = _rankFilm != null && _rankFilm.Running;
                if (running && _rankStill.enabled) _rankStill.enabled = false;
                // No film: the chest still shakes and opens.
                if (!running && now >= 0f) _rankChest.localRotation = Quaternion.Euler(0f, 0f, now < 0.6f ? Mathf.Sin(now * 46f) * 3f : 0f);
                if (now > 0.6f && !rang)
                {
                    rang = true;
                    BSAudioManager.Instance?.PlayUi("unlock");
                    if (!running) _rankStill.sprite = Fest("balloon_chest_opened");
                    BSConfettiRain.Make(_canvasRt);
                }
                // The prizes rise one after another out of its light, and hover.
                if (now > 1.15f) popped += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                for (int j = 0; j < items.Count; j++)
                {
                    float p = popped - j * 0.22f;
                    if (p <= 0f) continue;
                    if (j == shown) { shown++; BSAudioManager.Instance?.PlayUi(j == 0 ? "coins" : "popupOpen"); }
                    var slot = (RectTransform)_rankPrizes.GetChild(j);
                    float k = Mathf.Clamp01(p / 0.6f), up = 1f - Mathf.Pow(1f - k, 3f), side = k * k * (3f - 2f * k);
                    float hover = Mathf.Clamp01((p - 0.6f) / 0.5f) * Mathf.Sin((p - 0.6f) * 2.4f) * 9f;
                    slot.anchoredPosition = new Vector2(Mathf.Lerp(from.x, rest[j].x, side), Mathf.Lerp(from.y, rest[j].y, up) + hover);
                    slot.localScale = Vector3.one * (Mathf.Lerp(0.15f, 1f, up) * (1f + 0.16f * Mathf.Sin(k * Mathf.PI)));
                }
                float done = popped - (items.Count - 1) * 0.22f - 0.7f;
                if (done > 0f && ready < 0f) ready = t;
                if (ready >= 0f)
                {
                    float r = t - ready;
                    _cupPrizeTap.localScale = Vector3.one * Popped(r);
                    tap.alpha = 0.65f + 0.35f * Mathf.Sin(r * 4f);
                }
                if (_cupTapped && ready >= 0f && t - ready > 0.2f) break;
                if (ready < 0f || t - ready <= 0.2f) _cupTapped = false;
                yield return null;
            }
            take();
            if (!_prizeDemo) BSGameManager.Instance.ClaimPrize(prize);
            FadeOut(_cupPrize, ShadeOut);
            if (!_prizeDemo) FlyCoins(prize.coins, BSGameManager.Instance.Coins);
            yield return new WaitForSecondsRealtime(ShadeOut + 0.05f);
            RestFilm(_rankFilm);
            if (_rankFilm != null) _rankFilm.Player.Prepare();
        }

        IEnumerator RankPrize(BSBackend.Waiting w)
        {
            string when = w.kind == "month" ? BSRankData.MonthName(w.period) : WeekName(w.period);
            string where = w.scope == "country" ? BSRankData.CountryName(BSBackend.Country) : "the World";
            string title = w.prize.cup ? "Champion's Cup" : "Weekly Champion", text = $"You were #{w.place} in {where}, {when}!";
            System.Action take = () => { if (!_prizeDemo) BSBackend.Take(w); };
            // The first three: the balloon's chest opens under "Congratulations!" and the prizes rise out of it.
            if (Resources.Load<UnityEngine.Video.VideoClip>("Video/balloon_chest_open") != null)
                return RankChestShow(title, text, w.prize, null, take);
            string chest = "week_chest_" + (w.place == 1 ? "gold" : w.place == 2 ? "silver" : "bronze");
            string art = w.prize.cup ? CupArt(w.place).Substring("Festival/".Length) : Fest(chest) != null ? chest : PileOf(w.prize.coins);
            return PrizeShow(title, text, w.prize, art, null, take);
        }

        /// "last week", or for one further back (a prize waits a few weeks): "the week of December 1".
        static string WeekName(string period)
        {
            if (!System.DateTime.TryParseExact(period, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var start))
                return "last week";
            var now = System.DateTime.UtcNow.Date;
            var monday = now.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            return (monday - start).TotalDays <= 7.5 ? "last week"
                : "the week of " + start.ToString("MMMM d", System.Globalization.CultureInfo.InvariantCulture);
        }

        static string LifeTime(int minutes) => minutes >= 60 ? minutes / 60 + "h" : minutes + "m";

        static float Popped(float t) => t <= 0f ? 0f : Mathf.Max(0f, 1f - Mathf.Exp(-9f * t) * Mathf.Cos(12f * t));

        /// Congratulations, the prize, and a tap to take it.
        IEnumerator PrizeShow(string name, string text, BSBackend.Prize prize, string art, GameObject behind, System.Action take, List<(string art, string text)> items = null)
        {
            ShowRankChest(false);
            _cupPrizeName.text = name;
            _cupPrizeTxt.text = text;
            _cupPrizePile.sprite = Fest(art);
            _cupPrizePile.preserveAspect = true;
            // A cup or a chest stands taller on the pedestal than a pile of coins lies.
            bool tall = !art.StartsWith("coins_");
            _cupPrizePile.rectTransform.offsetMin = new Vector2(tall ? -60f : 0f, 0f);
            _cupPrizePile.rectTransform.offsetMax = new Vector2(tall ? 60f : 0f, tall ? 150f : 0f);
            _cupPrizeCoins.text = prize.cup || items != null ? "" : prize.coins.ToString();
            foreach (Transform c in _cupPrizeMore) Destroy(c.gameObject);
            var more = items ?? new List<(string art, string text)>();
            if (prize.cup) more.Add(("icon_coin", prize.coins.ToString()));
            if (prize.rockets > 0) more.Add(("icon_rockets", "+" + prize.rockets));
            if (prize.lifeMinutes > 0) more.Add(("icon_heart_infinite", LifeTime(prize.lifeMinutes)));
            float apart = Mathf.Min(280f, 900f / more.Count), wide = Mathf.Min(160f, apart * 0.8f);
            for (int i = 0; i < more.Count; i++)
            {
                var pic = MakeArt(_cupPrizeMore, "Icon" + i, "Festival/" + more[i].art, Color.white);
                pic.raycastTarget = false;
                Center(pic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - (more.Count - 1) / 2f) * apart, 0f), new Vector2(wide, wide));
                Center(MakeTxt(pic.transform, "N", more[i].text, 62, Color.white).rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -28f), new Vector2(260f, 80f));
            }
            _cupTapped = false;
            var partList = new List<RectTransform> { _cupPrizePlate, _cupPrizeHead, _cupPrizeTxt.rectTransform, _cupPrizeBox, _cupPrizeTap };
            if (_cupPrizeStand != null) partList.Insert(3, _cupPrizeStand);
            var parts = partList.ToArray();
            foreach (var p in parts) p.localScale = Vector3.zero;
            var tap = Group(_cupPrizeTap.gameObject);
            FadeIn(_cupPrize, ShadeIn);
            _cupPrize.transform.SetAsLastSibling();
            bool rang = false;
            float spark = 0f;
            for (float t = 0f; ; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                // The results page is gone behind the dark by now.
                if (t > 0.3f && behind != null && behind.activeSelf) HideNow(behind);
                for (int i = 0; i < parts.Length; i++) parts[i].localScale = Vector3.one * Popped(t - 0.12f - i * 0.16f);
                if (t > 0.6f && !rang) { rang = true; BSAudioManager.Instance?.PlayUi("unlock"); }
                _cupPrizeGlow.localRotation = Quaternion.Euler(0f, 0f, t * 24f);

                _cupPrizeBox.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 2.2f) * 12f);
                tap.alpha = 0.65f + 0.35f * Mathf.Sin(t * 4f);
                if (t > 0.9f && t > spark)
                {
                    spark = t + 0.13f;
                    StartCoroutine(Glint());
                }
                if (_cupTapped && t > 1.1f) break;
                if (t <= 1.1f) _cupTapped = false;
                yield return null;
            }
            take();
            if (!_prizeDemo) BSGameManager.Instance.ClaimPrize(prize);
            FadeOut(_cupPrize, ShadeOut);
            if (!_prizeDemo) FlyCoins(prize.coins, BSGameManager.Instance.Coins);
        }

        /// A small star that springs off the coins and fades.
        IEnumerator Glint()
        {
            var img = MakeArt(_cupPrizeBox, "Glint", "Festival/icon_score_star", Color.white);
            img.raycastTarget = false;
            float a = Random.Range(0f, Mathf.PI * 2f), size = Random.Range(26f, 52f), life = Random.Range(0.7f, 1.1f);
            var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Center(img.rectTransform, new Vector2(0.5f, 0.5f), way * 120f, new Vector2(size, size));
            for (float t = 0f; t < life && img != null; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / life;
                img.rectTransform.anchoredPosition = way * Mathf.Lerp(120f, 330f, 1f - (1f - k) * (1f - k));
                img.rectTransform.localScale = Vector3.one * Mathf.Sin(k * Mathf.PI);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k * 120f);
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        /// The new race opens by itself, everyone at the start again.
        IEnumerator NextRace(float wait)
        {
            _raceNext = true;
            yield return OpenNextRace(wait);
            _raceNext = false;
        }

        bool _raceNext; // the new race's page is about to open

        IEnumerator OpenNextRace(float wait)
        {
            if (wait > 0f)
            {
                yield return new WaitForSecondsRealtime(wait);
                for (float t = 0f; t < 2f && !HomeIsFree(); t += Time.unscaledDeltaTime) yield return null;
                if (!HomeIsFree()) yield break;
            }
            else
            {
                FadeOut(_cupPage, ScreenOut);
                yield return new WaitForSecondsRealtime(ScreenOut + 0.1f);
                if (!HomeIsFree()) yield break;
            }
            OpenCup();
        }

        // ------------------------------------------------------------------ After a win

        /// `step`: the multiplier's step the level was counted with.
        public void ShowDucksWon(int ducks, int stars = 0, int step = 0)
        {
            // Before the race opens a win brings no ducks, but the leaderboard's and the balloon's climbs still come in turn.
            if (ducks <= 0 && BSDuckRace.Open) return;
            _cupRising = true;
            _balShows = false;
            BSBackend.RefreshRace(_ => { });
            StartCoroutine(DucksThenRise(ducks, stars, step));
        }

        bool _cupRising; // the ducks of the level just won, and the climbs it brings, are still being shown

        /// The pages that show a climb come by themselves only now and then: one of them after every RiseEvery wins, in turn the
        /// race, the leaderboard and the balloon. What was climbed meanwhile is shown in one go.
        const int RiseEvery = 5;
        const string RiseWinsKey = "bs_rise_wins", RiseTurnKey = "bs_rise_turn";
        bool _balShows; // it is the balloon's turn

        static void Risen(int turn)
        {
            PlayerPrefs.SetInt(RiseWinsKey, 0);
            PlayerPrefs.SetInt(RiseTurnKey, (turn + 1) % 3);
        }

        IEnumerator DucksThenRise(int ducks, int stars, int step)
        {
            int wins = PlayerPrefs.GetInt(RiseWinsKey, 0) + 1, first = PlayerPrefs.GetInt(RiseTurnKey, 0);
            PlayerPrefs.SetInt(RiseWinsKey, wins);
            bool due = wins >= RiseEvery;
            BSBackend.Climb climb = null;
            bool heard = !due || stars <= 0;
            if (!heard) BSBackend.AfterWin(_rankCountry, stars, c => { climb = c; heard = true; });
            if (ducks > 0) yield return DucksWon(ducks, step);
            if (due)
            {
                yield return new WaitForSecondsRealtime(0.3f);
                // The one whose turn it is, or the next when it has nothing to show.
                for (int i = 0; i < 3 && HomeIsFree() && BSBackend.RaceEnded == null; i++)
                {
                    int turn = (first + i) % 3;
                    if (turn == 0)
                    {
                        if (!BSDuckRace.Open) continue;
                        int won = Mathf.Max(ducks, BSDuckRace.Unseen);
                        var now = BSDuckRace.Board();
                        int from = BSDuckRace.Board(won)?.Find(r => r.me)?.rank ?? 0, to = now?.Find(r => r.me)?.rank ?? 0;
                        // Whoever leads already has nowhere to climb.
                        if (to <= 0 || to >= from) continue;
                        Risen(turn);
                        yield return RaceRise(now, from, to, won, step);
                    }
                    else if (turn == 1)
                    {
                        // A slow answer is not waited for long.
                        for (float t = 0f; t < 2f && !heard && HomeIsFree(); t += Time.unscaledDeltaTime) yield return null;
                        if (climb == null || !HomeIsFree()) continue;
                        Risen(turn);
                        yield return RankRise(climb);
                    }
                    else
                    {
                        // A full ring opens no page: its chest waits behind Claim.
                        if (BSBalloon.Due >= 0 || BSBalloon.Shown >= BSBalloon.Step) continue;
                        Risen(turn);
                        _balShows = true;
                    }
                    break;
                }
            }
            _cupRising = false;
        }

        // ------------------------------------------------------------------ After a loss

        float _lossFor;

        /// What was lost (the multiplier, the balloon's height) and not seen yet is shown as soon as the home page is free, also when
        /// the app was closed in between.
        void TickLoss()
        {
            bool now = (BSDuckRace.LostFrom > 0 || BSBalloon.FallWaits) && !_cupRising && !_balComing && BSBackend.RaceEnded == null && HomeIsFree();
            _lossFor = now ? _lossFor + Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
            if (_lossFor < 0.6f) return;
            _lossFor = 0f;
            _cupRising = true;
            StartCoroutine(LostRun());
        }

        /// The Duck Race opens and its multiplier drops back to x1, then the balloon's page shows it come down to its last chest.
        IEnumerator LostRun()
        {
            int step = BSDuckRace.LostFrom;
            if (step > 0)
            {
                ShowCupMode(false);
                ShowMultiplier(step);
                BSDuckRace.Seen();
                FillCup();
                _cupScroll.verticalNormalizedPosition = 1f;
                OpenPage(_cupPage);
                yield return new WaitForSecondsRealtime(0.9f);
                BSAudioManager.Instance?.PlayUi("fail");
                for (int i = step - 1; i >= 0 && _cupPage.activeSelf; i--)
                {
                    ShowMultiplier(i);
                    BSAudioManager.Instance?.Tick();
                    var part = _multParts[i].transform;
                    for (float t = 0f; t < 0.26f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                    {
                        part.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t / 0.26f * Mathf.PI));
                        yield return null;
                    }
                    part.localScale = Vector3.one;
                }
                BSDuckRace.LossSeen();
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Linger(() => _cupPage.activeSelf);
                if (!_stays && _cupPage.activeSelf) ClosePage(_cupPage);
                while (_cupPage.activeSelf) yield return null;
                _letGo = false;
                yield return new WaitForSecondsRealtime(0.2f);
            }
            _cupRising = false;
            if (BSBalloon.FallWaits && HomeIsFree()) OpenBalloon();
        }

        GameObject _hold;
        float _heldFor;
        bool _letGo; // a climb was seen to its end: the page's buttons work again

        /// From the win until its climbs were seen (the race's, the leaderboard's, the balloon's) no button can be pressed.
        void TickHold()
        {
            bool on = _menuRoot != null && _menuRoot.activeInHierarchy && (((_cupRising || _balComing) && !_letGo) || _balHold);
            _heldFor = on ? _heldFor + Time.unscaledDeltaTime : 0f;
            if (_heldFor > 25f) on = false; // never for good, whatever happens
            if (_hold == null)
            {
                if (!on) return;
                var glass = MakePanel(_menuRoot.transform.parent, "Hold", null, Color.clear, false);
                Stretch(glass.rectTransform);
                _hold = glass.gameObject;
            }
            if (_hold.activeSelf == on) return;
            _hold.SetActive(on);
            _hold.transform.SetAsLastSibling();
        }

        bool _stays;

        /// A page that came by itself stays a moment, its buttons working; a touch keeps it open (`_stays`).
        IEnumerator Linger(System.Func<bool> open)
        {
            _stays = false;
            _letGo = true;
            for (float t = 0f; t < 1.5f && !_stays && open(); t += Time.unscaledDeltaTime)
            {
                _stays = Pressed;
                if (!_stays) yield return null;
            }
            _letGo = _stays;
            if (!_stays) yield break;
            // The finger lifts first: it may be on a button.
            while (Pressed) yield return null;
            yield return null;
            yield return null;
        }

        static bool Pressed => UnityEngine.InputSystem.Pointer.current != null && UnityEngine.InputSystem.Pointer.current.press.isPressed;

        /// The race's page opens and the player's row climbs past the racers it overtook; then the page leaves by itself,
        /// unless it is touched.
        IEnumerator RaceRise(List<BSBackend.Row> board, int from, int to, int ducks, int step)
        {
            BSDuckRace.Seen();
            ShowCupMode(false);
            ShowMultiplier(step);
            Stretch(_cupScroll.viewport, 24f, 26f, 24f, 26f);
            _cupScroll.enabled = false;
            _cupNote.text = "";
            var me = board.Find(r => r.me);
            var others = board.FindAll(r => !r.me);
            for (int i = 0; i < _cupRows.Count; i++)
            {
                bool on = i < others.Count;
                _cupRows[i].Row.gameObject.SetActive(on);
                if (!on) continue;
                Fill(_cupRows[i], others[i]);
                _cupRows[i].Row.sprite = Fest("rank_row");
            }
            Fill(_cupMe, new BSBackend.Row { name = PlayerName, avatar = PlayerAvatar, points = me.points });
            var row = _cupMe.Row.rectTransform;
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = Vector2.one;
            row.pivot = new Vector2(0.5f, 0.5f);
            PlaceRise(others.Count, from, me.points - ducks);
            OpenPage(_cupPage);
            yield return new WaitForSecondsRealtime(0.8f);

            BSAudioManager.Instance?.PlayUi("whoosh");
            int rank = from;
            float seconds = Mathf.Clamp(0.8f + (from - to) * 0.11f, 1.1f, 2.8f);
            for (float t = 0f; t < seconds && _cupPage.activeSelf; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = 0.5f - 0.5f * Mathf.Cos(t / seconds * Mathf.PI), at = Mathf.Lerp(from, to, k);
                PlaceRise(others.Count, at, me.points - Mathf.RoundToInt(ducks * (1f - k)));
                row.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t / seconds * Mathf.PI));
                if (Mathf.RoundToInt(at) < rank)
                {
                    rank = Mathf.RoundToInt(at);
                    BSAudioManager.Instance?.Play("toggleOn", 0.6f, 0.02f, 0.07f);
                    BSAudioManager.Instance?.Tick();
                }
                yield return null;
            }
            PlaceRise(others.Count, to, me.points);
            if (_cupPage.activeSelf)
            {
                yield return Slam(row, 0.12f);
                if (BSDuckRace.Step > step) yield return RaiseMultiplier(BSDuckRace.Step);
            }
            row.localScale = Vector3.one;

            yield return Linger(() => _cupPage.activeSelf);
            if (_stays)
            {
                if (_cupPage.activeSelf && Group(_cupPage).blocksRaycasts)
                {
                    float at = _cupScroll.content.anchoredPosition.y;
                    ShowCupMode(false);
                    FillCup();
                    _cupScroll.content.anchoredPosition = new Vector2(0f, at);
                }
            }
            else if (_cupPage.activeSelf) ClosePage(_cupPage);
            while (_cupPage.activeSelf) yield return null;
            _letGo = false;
            _cupScroll.enabled = true;
        }

        /// Lifted a little, then down hard into its place: a knock in the hand, and all around it jolts.
        IEnumerator Slam(RectTransform rt, float lift)
        {
            var around = (RectTransform)rt.parent;
            Vector2 rest = around.anchoredPosition;
            for (float t = 0f; t < 0.16f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.16f;
                rt.localScale = Vector3.one * (1f + lift * (1f - (1f - k) * (1f - k)));
                yield return null;
            }
            for (float t = 0f; t < 0.09f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.09f;
                rt.localScale = Vector3.one * (1f + lift - (lift + 0.04f) * k * k);
                yield return null;
            }
            BSAudioManager.Instance?.Thud();
            BSAudioManager.Instance?.Play("hitStone", 0.8f, 0.02f);
            BSAudioManager.Instance?.PlayUi("unlock");
            for (float t = 0f; t < 0.24f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.24f, fade = (1f - k) * (1f - k);
                rt.localScale = Vector3.one * (1f - 0.04f * fade);
                around.anchoredPosition = rest + new Vector2(0f, -15f * fade * Mathf.Cos(k * Mathf.PI * 4f));
                yield return null;
            }
            rt.localScale = Vector3.one;
            around.anchoredPosition = rest;
        }

        /// The list with the player's row at `place` (between two while it climbs): those it passed have moved down by one.
        void PlaceRise(int others, float place, int points)
        {
            float mine = place - 1f, seen = _cupScroll.viewport.rect.height;
            for (int i = 0; i < others; i++)
            {
                float slot = i + Mathf.Clamp01(i - mine + 1f);
                _cupRows[i].Row.rectTransform.anchoredPosition = new Vector2(0f, -8f - slot * RankRowStep);
                DressPlace(_cupRows[i], Mathf.RoundToInt(slot) + 1);
            }
            float y = 8f + mine * RankRowStep + RankRowH * 0.5f;
            float top = Mathf.Clamp(y - seen * 0.5f, 0f, Mathf.Max(0f, _cupScroll.content.rect.height - seen));
            _cupScroll.content.anchoredPosition = new Vector2(0f, top);
            _cupMe.Row.rectTransform.anchoredPosition = new Vector2(0f, top - y - 26f);
            _cupMe.Rank.text = Mathf.RoundToInt(place).ToString();
            _cupMe.Score.text = Coins(points);
        }

        /// The level's ducks beside the race's badge on the home page: "+4", then the multiplier's tag springs in and makes it
        /// "+200"; the duck flies into the badge, which jumps in a small golden burst.
        IEnumerator DucksWon(int ducks, int step)
        {
            yield return new WaitForSecondsRealtime(0.7f);
            int times = BSDuckRace.Multipliers[step];
            var badge = (RectTransform)_menuRoot.transform.Find("EventDuck");
            var mid = new Vector2(0.5f, 0.5f);
            Vector2 rest = new Vector2(200f, 30f), into = new Vector2(0f, 24f);
            var all = new GameObject("Won", typeof(RectTransform)).GetComponent<RectTransform>();
            all.SetParent(badge, false);
            Center(all, mid, Vector2.zero, Vector2.zero);
            Group(all.gameObject).blocksRaycasts = false;
            var duck = MakeArt(all, "Duck", "Festival/icon_duck", Color.white).rectTransform;
            Center(duck, mid, rest, new Vector2(150f, 150f));
            var n = MakeTxt(all, "N", "+" + ducks / times, 84, Color.white, TextAnchor.MiddleLeft);
            Center(n.rectTransform, mid, rest + new Vector2(250f, 0f), new Vector2(340f, 110f));
            n.rectTransform.pivot = new Vector2(0f, 0.5f);
            n.rectTransform.anchoredPosition = rest + new Vector2(82f, 0f);
            var words = Group(n.gameObject);
            RectTransform tag = null;
            if (times > 1)
            {
                var t = MakeArt(all, "Times", "Festival/mult_first_on", Color.white);
                tag = t.rectTransform;
                Center(tag, mid, rest + new Vector2(150f, -92f), new Vector2(176f, 84f));
                Stretch(MakeTxt(tag, "X", "x" + times, 46, Color.white).rectTransform, 4, 2, 22, 4);
                tag.localScale = Vector3.zero;
            }
            BSAudioManager.Instance?.PlayUi("popupOpen");

            const float Tagged = 0.4f, Counted = 0.4f;
            float fly = times > 1 ? 1.55f : 0.75f;
            bool told = false;
            for (float t = 0f; t < fly; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float pop = Mathf.Clamp01(t / 0.25f);
                duck.localScale = Vector3.one * (pop * (1f + 0.3f * Mathf.Sin(pop * Mathf.PI)));
                float big = duck.localScale.x;
                if (tag != null && t > Tagged)
                {
                    if (!told) { told = true; BSAudioManager.Instance?.PlayUi("unlock"); }
                    float k = Mathf.Clamp01((t - Tagged) / 0.22f), c = Mathf.Clamp01((t - Tagged - 0.12f) / Counted);
                    tag.localScale = Vector3.one * (k * (1f + 0.35f * Mathf.Sin(k * Mathf.PI)));
                    n.text = "+" + Mathf.RoundToInt(Mathf.Lerp(ducks / times, ducks, c));
                    n.color = Color.Lerp(Color.white, new Color(1f, 0.89f, 0.25f), c);
                    big = 1f + 0.22f * Mathf.Sin(c * Mathf.PI);
                }
                n.rectTransform.localScale = Vector3.one * big;
                yield return null;
            }
            // The duck goes in; its number stays a moment behind and fades.
            BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.42f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.42f, go = k * k;
                duck.anchoredPosition = Vector2.Lerp(rest, into, go) + new Vector2(0f, Mathf.Sin(go * Mathf.PI) * 46f);
                duck.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, go);
                words.alpha = 1f - k;
                n.rectTransform.anchoredPosition = rest + new Vector2(82f - 60f * go, 0f);
                if (tag != null) tag.localScale = Vector3.one * (1f - go);
                yield return null;
            }
            duck.gameObject.SetActive(false);
            n.gameObject.SetActive(false);
            if (tag != null) tag.gameObject.SetActive(false);
            BSAudioManager.Instance?.PlayUi("coins");
            BSAudioManager.Instance?.Tick();

            const int Sparks = 12;
            var sparks = new RectTransform[Sparks];
            for (int i = 0; i < Sparks; i++)
            {
                var s = MakeArt(all, "Spark", "Festival/icon_score_star", Color.white);
                s.raycastTarget = false;
                sparks[i] = s.rectTransform;
                Center(sparks[i], mid, into, Vector2.one * (i % 2 == 0 ? 44f : 30f));
            }
            var burst = Group(all.gameObject);
            for (float t = 0f; t < 0.5f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.5f, far = 1f - (1f - k) * (1f - k);
                for (int i = 0; i < Sparks; i++)
                {
                    float a = (i + 0.5f) / Sparks * Mathf.PI * 2f;
                    sparks[i].anchoredPosition = into + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (far * (i % 2 == 0 ? 150f : 112f));
                    sparks[i].localRotation = Quaternion.Euler(0f, 0f, k * 200f);
                    sparks[i].localScale = Vector3.one * (1f - k * 0.6f);
                }
                burst.alpha = 1f - k * k;
                badge.localScale = Vector3.one * (1f + 0.18f * Mathf.Exp(-5f * k) * Mathf.Sin(Mathf.Min(1f, k * 2.2f) * Mathf.PI));
                yield return null;
            }
            badge.localScale = Vector3.one;
            Destroy(all.gameObject);
        }
    }
}
