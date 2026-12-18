using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The leaderboard tab: this month's three booths and list, the past months' champions, and the "how it works" card.
    public partial class BSUIController
    {
        const int ChampionMonths = 6;
        const float RankRowH = 92f, RankRowStep = 102f;
        const float RankPanelTop = 966f, RankPanelBottom = 252f;
        static readonly Color RankNavy = new Color(0.03f, 0.09f, 0.34f);

        class RankSlot
        {
            public Image Row, Avatar;
            public Text Rank, Name, Score;
        }

        readonly RankSlot[] _booths = new RankSlot[3];
        readonly List<RankSlot> _rankRows = new List<RankSlot>();
        readonly RankSlot[,] _champions = new RankSlot[ChampionMonths, 3];
        RankSlot _rankMe;
        GameObject _rankStage, _rankListView, _championView, _rankInfo;
        RectTransform _rankPanel, _rankTabMonth, _rankTabChampions;
        Image _rankRegion;
        Text _rankRegionTxt, _rankTimerTxt;
        bool _rankTurkey;
        int _rankMinute = -1;

        // ------------------------------------------------------------------ Building

        void BuildRankPage(Transform root)
        {
            _rankPopup = MakePage(root, "RankPage");
            var page = _rankPopup.transform;

            // The stage: sky, sea and deck, behind the booths.
            var view = new GameObject("StageView", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            view.SetParent(page, false);
            view.anchorMin = new Vector2(0f, 1f);
            view.anchorMax = Vector2.one;
            view.pivot = new Vector2(0.5f, 1f);
            view.anchoredPosition = Vector2.zero;
            view.sizeDelta = new Vector2(0f, 1090f);
            MakeCoverBg(view, "rank_bg_stage", 1f).raycastTarget = false;

            _rankStage = new GameObject("Stage", typeof(RectTransform));
            _rankStage.transform.SetParent(page, false);
            Stretch((RectTransform)_rankStage.transform);
            // Middle of the opening and of the counter's front, as shares of each picture from its top.
            _booths[1] = MakeBooth("Second", "rank_booth_silver", new Vector2(-314f, -836f), 410f, 0.500f, 0.866f, 34);
            _booths[2] = MakeBooth("Third", "rank_booth_bronze", new Vector2(314f, -836f), 424f, 0.514f, 0.863f, 34);
            _booths[0] = MakeBooth("First", "rank_booth_gold", new Vector2(0f, -850f), 560f, 0.541f, 0.868f, 42);

            var timer = MakeBar(_rankStage.transform, "Timer", "ui_timer");
            timer.raycastTarget = false;
            Center(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(330f, -316f), new Vector2(236f, 70f));
            var clock = MakeArt(timer.transform, "Clock", "Festival/icon_clock", Color.white);
            clock.raycastTarget = false;
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(62f, 62f));
            _rankTimerTxt = MakeTxt(timer.transform, "Left", "", 34, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_rankTimerTxt.rectTransform, 66, 0, 12, 0);

            // Title and the two round buttons.
            var plate = MakeArt(page, "Title", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(580f, 168f));
            var title = MakeTxt(plate.transform, "Text", "Leaderboard", 60, Color.white);
            Stretch(title.rectTransform, 0, 12, 0, 0);

            var region = MakeArtBtn(page, "Region", "btn_rank_world", ToggleRankRegion);
            Place(region.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(34f, -128f), new Vector2(124f, 124f));
            _rankRegion = region.GetComponent<Image>();
            _rankRegionTxt = MakeTxt(region.transform, "Label", "World", 32, Color.white);
            Center(_rankRegionTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(180f, 44f));
            var info = MakeArtBtn(page, "Info", "btn_info", OpenRankInfo);
            Place(info.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-34f, -128f), new Vector2(124f, 124f));

            // The panel with its two folder tabs.
            var panel = MakePanel(page, "Panel", Fest("rank_panel"), Color.white);
            panel.pixelsPerUnitMultiplier = 1.4f;
            _rankPanel = panel.rectTransform;
            Stretch(_rankPanel, 12f, RankPanelBottom, 12f, RankPanelTop);
            _rankTabMonth = MakeRankTab("This Month", -206f, false);
            _rankTabChampions = MakeRankTab("Champions", 206f, true);

            BuildRankList();
            BuildChampionList();
            ShowRankTab(false);
            _rankPopup.SetActive(false);
        }

        RankSlot MakeBooth(string name, string sprite, Vector2 foot, float height, float opening, float counter, int size)
        {
            var slot = new RankSlot();
            var art = Fest(sprite);
            float width = height * art.rect.width / art.rect.height;
            var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(_rankStage.transform, false);
            Center(box, new Vector2(0.5f, 1f), new Vector2(foot.x, foot.y + height * 0.5f), new Vector2(width, height));

            var inside = MakePanel(box, "Inside", null, new Color(0.27f, 0.10f, 0.13f, 0.92f), false);
            inside.raycastTarget = false;
            Center(inside.rectTransform, new Vector2(0.5f, 1f - opening), Vector2.zero, new Vector2(width * 0.70f, height * 0.44f));
            var booth = MakePanel(box, "Booth", art, Color.white, false);
            booth.raycastTarget = false;
            Stretch(booth.rectTransform);
            slot.Avatar = MakeAvatar(box, "Avatar", null);
            float side = height * 0.335f;
            Center((RectTransform)slot.Avatar.transform.parent, new Vector2(0.5f, 1f - opening), Vector2.zero, new Vector2(side, side));

            slot.Name = MakeTxt(box, "Name", "", size - 6, Color.white);
            Fit(slot.Name, size - 6);
            Center(slot.Name.rectTransform, new Vector2(0.5f, 1f - counter), new Vector2(0f, size * 0.60f), new Vector2(width * 0.80f, size * 1.3f));
            slot.Score = MakeScore(box, size - 4, out var line);
            Center(line, new Vector2(0.5f, 1f - counter), new Vector2(0f, -size * 0.56f), new Vector2(width * 0.62f, size * 1.25f));
            return slot;
        }

        static void Fit(Text t, int max)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 18;
            t.resizeTextMaxSize = max;
        }

        /// A small gold star and a number, side by side in the middle of `line`.
        Text MakeScore(Transform parent, int size, out RectTransform line)
        {
            line = new GameObject("Score", typeof(RectTransform)).GetComponent<RectTransform>();
            line.SetParent(parent, false);
            var star = MakeArt(line, "Star", "Festival/icon_score_star", Color.white);
            star.raycastTarget = false;
            Center(star.rectTransform, new Vector2(0.18f, 0.5f), new Vector2(0f, 1f), new Vector2(size * 1.15f, size * 1.15f));
            var t = MakeTxt(line, "Value", "0", size, Color.white);
            t.rectTransform.anchorMin = new Vector2(0.28f, 0f);
            t.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            return t;
        }

        Text MakeScorePill(Transform parent, int size, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var pill = MakePanel(parent, "ScorePill", _pillSprite, RankNavy);
            pill.raycastTarget = false;
            Center(pill.rectTransform, anchor, pos, box);
            var t = MakeScore(pill.transform, size, out var line);
            Stretch(line);
            return t;
        }

        RectTransform MakeRankTab(string label, float x, bool champions)
        {
            var btn = MakeBarBtn(_rankPanel, label, "rank_tab_off", label, 42, () => ShowRankTab(champions));
            var rt = btn.GetComponent<RectTransform>();
            Place(rt, new Vector2(0.5f, 1f), new Vector2(x, 0f), new Vector2(400f, 100f));
            rt.pivot = new Vector2(0.5f, 0f);
            return rt;
        }

        RectTransform MakeRankScroll(string name, float bottom, out GameObject view)
        {
            view = new GameObject(name, typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            view.transform.SetParent(_rankPanel, false);
            view.GetComponent<Image>().color = Color.clear;
            Stretch((RectTransform)view.transform, 24f, bottom, 24f, 26f);
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view.transform, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            var scroll = view.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = (RectTransform)view.transform;
            scroll.horizontal = false;
            return content;
        }

        RankSlot MakeRankRow(Transform parent, string sprite, float height)
        {
            var slot = new RankSlot { Row = MakeBar(parent, "Row", sprite) };
            slot.Row.raycastTarget = false;
            var row = slot.Row.transform;
            var left = new Vector2(0f, 0.5f);
            var badge = MakePanel(row, "Badge", _circleSprite, RankNavy, false);
            badge.raycastTarget = false;
            Center(badge.rectTransform, left, new Vector2(62f, 0f), new Vector2(72f, 72f));
            slot.Rank = MakeTxt(badge.transform, "Rank", "", 38, Color.white);
            Fit(slot.Rank, 38);
            Stretch(slot.Rank.rectTransform, 5, 5, 5, 5);
            slot.Avatar = MakeAvatar(row, "Avatar", null);
            Center((RectTransform)slot.Avatar.transform.parent, left, new Vector2(156f, 0f), new Vector2(height * 0.86f, height * 0.86f));
            slot.Name = MakeTxt(row, "Name", "", 40, Color.white, TextAnchor.MiddleLeft);
            Stretch(slot.Name.rectTransform, 216, 0, 262, 0);
            slot.Score = MakeScorePill(row, 36, new Vector2(1f, 0.5f), new Vector2(-142f, 0f), new Vector2(220f, 62f));
            return slot;
        }

        void BuildRankList()
        {
            var content = MakeRankScroll("List", 152f, out _rankListView);
            for (int i = 3; i < BSRankData.BoardSize; i++)
            {
                var slot = MakeRankRow(content, "rank_row", RankRowH);
                var rt = slot.Row.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-12f, RankRowH);
                rt.anchoredPosition = new Vector2(0f, -8f - (i - 3) * RankRowStep);
                _rankRows.Add(slot);
            }
            content.sizeDelta = new Vector2(0f, 10f + _rankRows.Count * RankRowStep);

            // The player's own place always stays in sight.
            _rankMe = MakeRankRow(_rankPanel, "rank_row_me", 112f);
            var me = _rankMe.Row.rectTransform;
            me.anchorMin = Vector2.zero;
            me.anchorMax = new Vector2(1f, 0f);
            me.pivot = new Vector2(0.5f, 0f);
            me.anchoredPosition = new Vector2(0f, 28f);
            me.sizeDelta = new Vector2(-44f, 114f);
        }

        void BuildChampionList()
        {
            const float cardH = 356f, step = 440f;
            var content = MakeRankScroll("Champions", 24f, out _championView);
            for (int m = 0; m < ChampionMonths; m++)
            {
                var card = MakePanel(content, "Month" + m, Fest("ui_profile_card"), Color.white);
                card.raycastTarget = false;
                card.pixelsPerUnitMultiplier = 1.5f;
                var rt = card.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-20f, cardH);
                rt.anchoredPosition = new Vector2(0f, -70f - m * step);

                var ribbon = MakeArt(rt, "Ribbon", "Festival/ui_ribbon_gold", Color.white);
                ribbon.raycastTarget = false;
                Center(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 8f), new Vector2(560f, 102f));
                var month = MakeTxt(ribbon.transform, "Text", BSRankData.MonthName(m + 1), 42, Brown, TextAnchor.MiddleCenter, false);
                Stretch(month.rectTransform, 0, 12, 0, 0);

                var first = _champions[m, 0] = new RankSlot();
                var at = new Vector2(0.23f, 1f);
                first.Avatar = MakeAvatar(rt, "Avatar", null);
                var frame = (RectTransform)first.Avatar.transform.parent;
                Center(frame, at, new Vector2(0f, -150f), new Vector2(164f, 164f));
                var crown = MakeArt(frame, "Crown", "Festival/icon_crown", Color.white);
                crown.raycastTarget = false;
                Center(crown.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -2f), new Vector2(112f, 76f));
                crown.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                first.Name = MakeTxt(rt, "Name", "", 38, Navy, TextAnchor.MiddleCenter, false);
                Center(first.Name.rectTransform, at, new Vector2(0f, -257f), new Vector2(330f, 48f));
                first.Score = MakeScorePill(rt, 36, at, new Vector2(0f, -307f), new Vector2(236f, 56f));

                var line = MakePanel(rt, "Divider", null, new Color(0.72f, 0.56f, 0.38f, 0.6f), false);
                line.raycastTarget = false;
                Center(line.rectTransform, new Vector2(0.45f, 0.45f), Vector2.zero, new Vector2(4f, 236f));

                for (int i = 1; i < 3; i++)
                {
                    var slot = _champions[m, i] = new RankSlot();
                    float y = i == 1 ? -128f : -250f;
                    var star = MakeArt(rt, "Star" + i, "Festival/rank_star_" + (i == 1 ? "silver" : "bronze"), Color.white);
                    star.raycastTarget = false;
                    Center(star.rectTransform, new Vector2(0.45f, 1f), new Vector2(54f, y), new Vector2(84f, 84f));
                    var n = MakeTxt(star.transform, "N", (i + 1).ToString(), 36, Color.white);
                    Stretch(n.rectTransform, 0, 0, 0, 4);
                    slot.Avatar = MakeAvatar(rt, "Avatar" + i, null);
                    Center((RectTransform)slot.Avatar.transform.parent, new Vector2(0.45f, 1f), new Vector2(150f, y), new Vector2(100f, 100f));
                    slot.Name = MakeTxt(rt, "Name" + i, "", 34, Navy, TextAnchor.MiddleLeft, false);
                    Center(slot.Name.rectTransform, new Vector2(0.45f, 1f), new Vector2(322f, y + 27f), new Vector2(220f, 46f));
                    slot.Score = MakeScorePill(rt, 30, new Vector2(0.45f, 1f), new Vector2(308f, y - 22f), new Vector2(192f, 48f));
                }
            }
            content.sizeDelta = new Vector2(0f, 70f + ChampionMonths * step - 60f);
        }

        // ------------------------------------------------------------------ Behaviour

        /// Only what the panel holds changes; the booths and the panel stay where they are.
        void ShowRankTab(bool champions)
        {
            _rankListView.SetActive(!champions);
            _rankMe.Row.gameObject.SetActive(!champions);
            _championView.SetActive(champions);
            DressTab(_rankTabMonth, !champions);
            DressTab(_rankTabChampions, champions);
        }

        /// The chosen tab runs into the panel over its gold edge; the other one stands behind it.
        static void DressTab(RectTransform tab, bool on)
        {
            tab.GetComponent<Image>().sprite = Fest(on ? "rank_tab_on" : "rank_tab_off");
            tab.sizeDelta = new Vector2(400f, on ? 112f : 88f);
            tab.anchoredPosition = new Vector2(tab.anchoredPosition.x, on ? -20f : -2f);
        }

        void ToggleRankRegion()
        {
            _rankTurkey = !_rankTurkey;
            FillRank();
        }

        void RefreshRank()
        {
            ShowRankTab(false);
            FillRank();
            _rankMinute = -1;
            TickRankTimer();
        }

        void FillRank()
        {
            _rankRegion.sprite = Fest(_rankTurkey ? "btn_rank_turkey" : "btn_rank_world");
            _rankRegionTxt.text = _rankTurkey ? "Turkey" : "World";
            int level = BSGameManager.Instance != null ? BSGameManager.Instance.CurrentLevel : 1;
            var me = new BSRankEntry { Name = PlayerName, Avatar = PlayerAvatar, Score = BSRankData.MyStars(level), IsMe = true };
            var board = BSRankData.Board(_rankTurkey, me);
            for (int i = 0; i < board.Count; i++)
            {
                var slot = i < 3 ? _booths[i] : _rankRows[i - 3];
                Fill(slot, board[i]);
                if (i < 3) continue;
                slot.Rank.text = (i + 1).ToString();
                slot.Row.sprite = Fest(board[i].IsMe ? "rank_row_me" : "rank_row");
            }
            Fill(_rankMe, me);
            int place = board.IndexOf(me);
            _rankMe.Rank.text = place >= 0 ? (place + 1).ToString() : BSRankData.BoardSize + "+";

            for (int m = 0; m < ChampionMonths; m++)
            {
                var best = BSRankData.Champions(_rankTurkey, m + 1);
                for (int i = 0; i < 3; i++) Fill(_champions[m, i], best[i]);
            }
            _rankListView.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            _championView.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
        }

        static void Fill(RankSlot slot, BSRankEntry e)
        {
            slot.Avatar.sprite = Fest("avatar_" + e.Avatar);
            slot.Name.text = e.Name;
            slot.Score.text = e.Score.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
        }

        void TickRank()
        {
            if (_rankPopup != null && _rankPopup.activeSelf) TickRankTimer();
        }

        void TickRankTimer()
        {
            var left = BSRankData.MonthLeft();
            if (left.Minutes == _rankMinute) return;
            _rankMinute = left.Minutes;
            _rankTimerTxt.text = left.Days > 0 ? $"{left.Days}d {left.Hours}h" : $"{left.Hours}h {left.Minutes}m";
        }

        // ------------------------------------------------------------------ "How it works"

        void BuildRankInfo(Transform root)
        {
            var dim = MakePanel(root, "RankInfo", null, new Color(0f, 0.02f, 0.10f, 0.72f), false);
            Stretch(dim.rectTransform);
            _rankInfo = dim.gameObject;
            var panel = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(890f, 1300f));
            var plate = MakeArt(panel.transform, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 110f), new Vector2(800f, 232f));
            var title = MakeTxt(plate.transform, "Title", "How to Play", 64, Color.white);
            Stretch(title.rectTransform, 0, 16, 0, 0);

            AddRankStep(panel.transform, 0, "info_step_cans", "Beat\nlevels");
            AddRankStep(panel.transform, 1, "info_step_stars", "Collect\nstars");
            AddRankStep(panel.transform, 2, "info_step_winner", "Finish the month\nat the top");

            var ok = MakeBarBtn(panel.transform, "Ok", "btn_green_large", "Got It", 60, () => CloseCard(_rankInfo));
            Place(ok.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(500f, 148f));
            var close = MakeArtBtn(panel.transform, "Close", "btn_close", () => CloseCard(_rankInfo));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
            _rankInfo.SetActive(false);
        }

        void AddRankStep(Transform panel, int i, string art, string text)
        {
            var card = MakePanel(panel, "Step" + (i + 1), Fest("ui_reward_tile"), Color.white);
            Place(card.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -142f - i * 312f), new Vector2(760f, 292f));
            var pic = MakeArt(card.transform, "Art", "Festival/" + art, Color.white);
            Center(pic.rectTransform, new Vector2(0.29f, 0.5f), Vector2.zero, new Vector2(300f, 262f));
            var t = MakeTxt(card.transform, "Text", text, 50, Navy, TextAnchor.MiddleCenter, false);
            Center(t.rectTransform, new Vector2(0.73f, 0.5f), Vector2.zero, new Vector2(370f, 200f));
            var rim = MakePanel(card.transform, "Number", _circleSprite, new Color(1f, 0.76f, 0.10f), false);
            Center(rim.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -26f), new Vector2(92f, 92f));
            var face = MakePanel(rim.transform, "Face", _circleSprite, new Color(0.56f, 0.10f, 0.80f), false);
            Stretch(face.rectTransform, 8, 8, 8, 8);
            var n = MakeTxt(face.transform, "N", (i + 1).ToString(), 48, Color.white);
            Stretch(n.rectTransform);
        }

        void OpenRankInfo() => OpenCard(_rankInfo);
    }
}
