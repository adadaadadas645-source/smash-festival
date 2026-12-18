using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The leaderboard tab: the lasting list, the week's and the month's, the past months' champions, and the "how it works" card.
    public partial class BSUIController
    {
        const int ChampionMonths = 6;
        const float RankRowH = 92f, RankRowStep = 102f;
        // The header (title and lists) with the world and the country hanging under it; the stage begins that much lower.
        const float RankHeadH = 384f, RankStageDown = 212f;
        const float RankPanelTop = 1076f, RankPanelBottom = 252f;
        const float StarPill = 184f, LevelPill = 220f;
        static readonly Color RankNavy = new Color(0.03f, 0.09f, 0.34f);

        class RankSlot
        {
            public Image Row, Avatar;
            public Text Rank, Name, Score;
            public GameObject Star;
            public bool Booth;
            public int Place;
        }

        readonly RankSlot[] _booths = new RankSlot[3];
        readonly List<RankSlot> _rankRows = new List<RankSlot>();
        readonly RankSlot[,] _champions = new RankSlot[ChampionMonths, 3];
        RankSlot _rankMe;
        GameObject _rankStage, _rankListView, _championView, _rankInfo, _rankTimer, _rankPast;
        RectTransform _rankPanel;
        readonly Image[] _rankTabs = new Image[3], _rankPlaces = new Image[2];
        readonly RectTransform[] _championCards = new RectTransform[ChampionMonths];
        readonly Text[] _championMonthTxt = new Text[ChampionMonths];
        static readonly string[] RankKinds = { "all", "week", "month" }, RankNames = { "All Time", "Week", "Month" };
        Text _rankCountryTxt, _rankTimerTxt, _rankPastTxt, _rankNote;
        bool _rankCountry, _rankChampions;
        int _rankKind;
        int _rankMinute = -1;
        System.TimeSpan _rankLeft = System.TimeSpan.MinValue;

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
            view.anchoredPosition = new Vector2(0f, -RankStageDown);
            view.sizeDelta = new Vector2(0f, 1090f);
            MakeCoverBg(view, "rank_bg_stage", 1f).raycastTarget = false;

            _rankStage = new GameObject("Stage", typeof(RectTransform));
            _rankStage.transform.SetParent(page, false);
            Stretch((RectTransform)_rankStage.transform, 0f, -RankStageDown, 0f, RankStageDown);
            // Middle of the opening and of the counter's front, as shares of each picture from its top.
            _booths[1] = MakeBooth("Second", "rank_booth_silver", new Vector2(-314f, -836f), 410f, 0.500f, 0.866f, 34);
            _booths[2] = MakeBooth("Third", "rank_booth_bronze", new Vector2(314f, -836f), 424f, 0.514f, 0.863f, 34);
            _booths[0] = MakeBooth("First", "rank_booth_gold", new Vector2(0f, -850f), 560f, 0.541f, 0.868f, 42);

            var timer = MakeBar(_rankStage.transform, "Timer", "ui_timer");
            timer.raycastTarget = false;
            _rankTimer = timer.gameObject;
            Center(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(330f, -336f), new Vector2(236f, 70f));
            var clock = MakeClock(timer.transform);
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(62f, 62f));
            _rankTimerTxt = MakeTxt(timer.transform, "Left", "", 34, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_rankTimerTxt.rectTransform, 66, 0, 12, 0);

            // The past months' champions, only beside the month's list.
            var past = MakeBarBtn(_rankStage.transform, "Past", "ui_badge_label", null, 0, () => ShowRank(_rankKind, !_rankChampions));
            Center(past.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(-330f, -336f), new Vector2(290f, 76f));
            var crown = MakeArt(past.transform, "Crown", "Festival/icon_crown", Color.white);
            crown.raycastTarget = false;
            Center(crown.rectTransform, new Vector2(0f, 0.5f), new Vector2(38f, 2f), new Vector2(76f, 52f));
            _rankPastTxt = MakeTxt(past.transform, "Txt", "", 32, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_rankPastTxt.rectTransform, 78, 0, 14, 0);
            _rankPast = past.gameObject;

            // The world and the country, on a tray that hangs from the header.
            var places = MakeBar(page, "Places", "btn_dark_small");
            Center(places.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -RankHeadH - 48f), new Vector2(664f, 130f));
            for (int i = 0; i < 2; i++)
            {
                bool country = i == 1;
                _rankPlaces[i] = MakeRankSwitch(places.transform, country ? "Country" : "World", 38, new Vector2((i - 0.5f) * 318f, -11f), new Vector2(312f, 86f), () => PickRankPlace(country));
                var label = _rankPlaces[i].transform.Find("Label").GetComponent<Text>();
                Fit(label, 38);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                Stretch(label.rectTransform, 34, 8, 34, 4);
                if (country) _rankCountryTxt = label;
            }

            var head = MakeArt(page, "Header", "Festival/ui_nav_bar", Color.white, false);
            head.rectTransform.anchorMin = new Vector2(0f, 1f);
            head.rectTransform.anchorMax = Vector2.one;
            head.rectTransform.sizeDelta = new Vector2(0f, RankHeadH);
            head.rectTransform.anchoredPosition = new Vector2(0f, -RankHeadH / 2f);
            head.rectTransform.localScale = new Vector3(1f, -1f, 1f); // its gold edge at the foot

            var plate = MakeArt(page, "Title", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(512f, 148f));
            Stretch(MakeTxt(plate.transform, "Text", "Leaderboard", 54, Color.white).rectTransform, 0, 10, 0, 0);
            var info = MakeArtBtn(page, "Info", "btn_info", OpenRankInfo);
            Place(info.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-34f, -112f), new Vector2(112f, 112f));

            var tabs = MakeBar(page, "Lists", "btn_dark_small");
            Center(tabs.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(920f, 112f));
            for (int i = 0; i < 3; i++)
            {
                int kind = i;
                _rankTabs[i] = MakeRankSwitch(tabs.transform, RankNames[i], 44, new Vector2((i - 1) * 300f, 0f), new Vector2(296f, 92f), () => ShowRank(kind, false));
            }

            var panel = MakePanel(page, "Panel", Fest("rank_panel"), Color.white);
            panel.pixelsPerUnitMultiplier = 1.4f;
            _rankPanel = panel.rectTransform;
            Stretch(_rankPanel, 12f, RankPanelBottom, 12f, RankPanelTop);

            BuildRankList();
            BuildChampionList();
            _rankNote = MakeTxt(_rankPanel, "Note", "", 44, Color.white);
            _rankNote.horizontalOverflow = HorizontalWrapMode.Wrap;
            Center(_rankNote.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(820f, 200f));
            _rankPopup.SetActive(false);
        }

        RankSlot MakeBooth(string name, string sprite, Vector2 foot, float height, float opening, float counter, int size)
        {
            var slot = new RankSlot { Booth = true };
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
            slot.Star = line.Find("Star").gameObject;
            Center(line, new Vector2(0.5f, 1f - counter), new Vector2(0f, -size * 0.56f), new Vector2(width * 0.62f, size * 1.25f));
            return slot;
        }

        static void Fit(Text t, int max)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 18;
            t.resizeTextMaxSize = max;
        }

        /// A small gold star at the left end of `line` and a number in the rest of it, so stars stand under one another down a list.
        Text MakeScore(Transform parent, int size, out RectTransform line)
        {
            line = new GameObject("Score", typeof(RectTransform)).GetComponent<RectTransform>();
            line.SetParent(parent, false);
            var star = MakeArt(line, "Star", "Festival/icon_score_star", Color.white);
            star.raycastTarget = false;
            Center(star.rectTransform, new Vector2(0f, 0.5f), new Vector2(size * 0.98f, 1f), new Vector2(size * 1.2f, size * 1.2f));
            var t = MakeTxt(line, "Value", "0", size, Color.white);
            Fit(t, size);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(t.rectTransform, size * 1.65f, 0, size * 0.4f, 0);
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

        /// One choice of a row on a dark tray.
        Image MakeRankSwitch(Transform tray, string label, int size, Vector2 at, Vector2 box, UnityEngine.Events.UnityAction pick)
        {
            var btn = MakeBarBtn(tray, label, "btn_blue_large", label, size, pick);
            Center(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), at, box);
            Stretch(btn.transform.Find("Label").GetComponent<Text>().rectTransform, 12, 6, 12, 2);
            return btn.GetComponent<Image>();
        }

        /// The chosen one stands out; the others lie flat on their tray.
        static void DressSwitch(Image face, string art, bool on)
        {
            face.sprite = Fest(art);
            face.color = on ? Color.white : Color.clear;
            face.transform.Find("Label").GetComponent<Text>().color = on ? Color.white : new Color(0.62f, 0.80f, 1f);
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
            slot.Score = MakeScorePill(row, 36, new Vector2(1f, 0.5f), new Vector2(-32f - StarPill / 2f, 0f), new Vector2(StarPill, 62f));
            slot.Star = slot.Score.transform.parent.Find("Star").gameObject;
            return slot;
        }

        void BuildRankList()
        {
            var content = MakeRankScroll("List", 152f, out _rankListView);
            for (int i = 0; i < RankRowsMade; i++)
            {
                var slot = MakeRankRow(content, "rank_row", RankRowH);
                var rt = slot.Row.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-12f, RankRowH);
                _rankRows.Add(slot);
            }
            _rankListView.GetComponent<ScrollRect>().onValueChanged.AddListener(_ => { if (_rankRise < 0f) SeeRankRows(); });

            // The player's own place always stays in sight.
            _rankMe = MakeRankRow(_rankPanel, "rank_row_me", 112f);
            RestRank();
        }

        /// The list can be a thousand places long: only the rows in sight exist, and each is filled anew as it comes round.
        const int RankRowsMade = 24;
        BSBackend.Row[] _rankData = new BSBackend.Row[0]; // from the 4th place on
        float _rankRise = -1f; // while the player climbs: the row (from the 4th place) they are at

        void SeeRankRows()
        {
            float top = _rankListView.GetComponent<ScrollRect>().content.anchoredPosition.y;
            int first = Mathf.Max(0, Mathf.FloorToInt((top - 8f) / RankRowStep) - 2);
            for (int i = first; i < first + RankRowsMade; i++)
            {
                var slot = _rankRows[i % RankRowsMade];
                // The climbing player's own row, the last of the data, is the one under the list.
                bool on = i < _rankData.Length - (_rankRise >= 0f ? 1 : 0);
                if (slot.Row.gameObject.activeSelf != on) slot.Row.gameObject.SetActive(on);
                if (!on) { slot.Place = -1; continue; }
                var row = _rankData[i];
                if (slot.Place != i)
                {
                    slot.Place = i;
                    Fill(slot, row);
                    ScoreOf(slot, row.points);
                    slot.Row.sprite = Fest(row.me ? "rank_row_me" : "rank_row");
                }
                // Those the climbing player has passed have moved down by one.
                float at = _rankRise >= 0f ? i + Mathf.Clamp01(i - _rankRise + 1f) : i;
                string rank = _rankRise >= 0f ? (Mathf.RoundToInt(at) + 4).ToString() : row.rank.ToString();
                if (slot.Rank.text != rank) slot.Rank.text = rank;
                slot.Row.rectTransform.anchoredPosition = new Vector2(0f, -8f - at * RankRowStep);
            }
        }

        /// The list above, the player's row under it: as it is when nothing climbs.
        void RestRank()
        {
            var me = _rankMe.Row.rectTransform;
            me.anchorMin = Vector2.zero;
            me.anchorMax = new Vector2(1f, 0f);
            me.pivot = new Vector2(0.5f, 0f);
            me.anchoredPosition = new Vector2(0f, 28f);
            me.sizeDelta = new Vector2(-44f, 114f);
            me.localScale = Vector3.one;
            Stretch((RectTransform)_rankListView.transform, 24f, 152f, 24f, 26f);
            _rankListView.GetComponent<ScrollRect>().enabled = true;
            _rankRise = -1f;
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
                var rt = _championCards[m] = card.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-20f, cardH);
                rt.anchoredPosition = new Vector2(0f, -70f - m * step);

                var ribbon = MakeArt(rt, "Ribbon", "Festival/ui_ribbon_gold", Color.white);
                ribbon.raycastTarget = false;
                Center(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 8f), new Vector2(560f, 102f));
                var month = _championMonthTxt[m] = MakeTxt(ribbon.transform, "Text", "", 42, Brown, TextAnchor.MiddleCenter, false);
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
                first.Score = MakeScorePill(rt, 36, at, new Vector2(0f, -307f), new Vector2(StarPill, 56f));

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
                    slot.Score = MakeScorePill(rt, 30, new Vector2(0.45f, 1f), new Vector2(291f, y - 22f), new Vector2(158f, 48f));
                    slot.Star = star.gameObject;
                }
            }
            content.sizeDelta = new Vector2(0f, 70f + ChampionMonths * step - 60f);
        }

        // ------------------------------------------------------------------ Behaviour

        /// Only what the page holds changes; the stage and the panel stay where they are.
        void ShowRank(int kind, bool champions)
        {
            _rankKind = kind;
            _rankChampions = champions;
            for (int i = 0; i < 3; i++) DressSwitch(_rankTabs[i], "btn_purple_large", i == kind);
            _rankListView.SetActive(!champions);
            _rankMe.Row.gameObject.SetActive(!champions);
            _championView.SetActive(champions);
            _rankTimer.SetActive(kind > 0);
            _rankPast.SetActive(kind == 2);
            _rankPastTxt.text = champions ? "This Month" : "Champions";
            _rankListView.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            _championView.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            _rankMinute = -1;
            _rankLeft = System.TimeSpan.MinValue;
            TickRankTimer();
            FillRank();
        }

        void PickRankPlace(bool country)
        {
            if (country && BSBackend.Country.Length == 0)
            {
                ShowToast("Your country is not known yet!");
                return;
            }
            if (country == _rankCountry) return;
            _rankCountry = country;
            ShowRank(_rankKind, _rankChampions);
        }

        void RefreshRank() => ShowRank(_rankKind, false);

        /// What was heard last is shown at once, and again when a newer list comes.
        void FillRank()
        {
            string country = BSBackend.Country;
            for (int i = 0; i < 2; i++) DressSwitch(_rankPlaces[i], "btn_blue_large", i == 1 == _rankCountry);
            _rankCountryTxt.text = country.Length > 0 ? BSRankData.CountryName(country) : "Country";

            int kind = _rankKind;
            bool mine = _rankCountry;
            _rankAsked++;
            int asked = _rankAsked;
            var board = BSBackend.BoardOf(RankKinds[kind], mine, ok =>
            {
                if (asked != _rankAsked) return;
                if (ok) FillBoard(BSBackend.BoardOf(RankKinds[kind], mine, _ => { }));
                else if (!_rankChampions) NoteRank(true);
            });
            if (asked == _rankAsked) FillBoard(board);
            if (!_rankChampions) return;
            var past = BSBackend.ChampionsOf(mine, ok =>
            {
                if (asked != _rankAsked) return;
                if (ok) FillChampions(BSBackend.ChampionsOf(mine, _ => { }), false);
                else NoteRank(true);
            });
            if (asked == _rankAsked) FillChampions(past, false);
        }

        int _rankAsked;
        bool _rankEmpty;

        void NoteRank(bool failed)
        {
            if (_rankEmpty && failed) _rankNote.text = "No internet connection";
        }

        void FillBoard(BSBackend.Board board)
        {
            RestRank();
            var rows = board?.rows;
            int n = rows != null ? rows.Length : 0;
            for (int i = 0; i < 3; i++)
            {
                ShowBooth(_booths[i], i < n);
                if (i >= n) continue;
                Fill(_booths[i], rows[i]);
                ScoreOf(_booths[i], rows[i].points);
            }
            _rankData = new BSBackend.Row[Mathf.Max(0, n - 3)];
            if (n > 3) System.Array.Copy(rows, 3, _rankData, 0, n - 3);
            foreach (var slot in _rankRows) slot.Place = -1;
            _rankListView.GetComponent<ScrollRect>().content.sizeDelta = new Vector2(0f, 10f + _rankData.Length * RankRowStep);
            SeeRankRows();

            int place = board?.me != null ? board.me.rank : 0;
            int level = BSGameManager.Instance != null ? BSGameManager.Instance.CurrentLevel : 1;
            Fill(_rankMe, new BSBackend.Row { name = PlayerName, avatar = PlayerAvatar });
            ScoreOf(_rankMe, place > 0 ? board.me.points : _rankKind == 0 ? level - 1 : 0);
            _rankMe.Rank.text = place > 0 ? place.ToString() : "-";
            if (_rankChampions) return;
            _rankEmpty = board == null;
            _rankNote.text = board == null ? "Loading..." : n == 0 ? "Win a level and be the first here!" : "";
        }

        /// The lasting list counts levels passed, the others stars.
        void ScoreOf(RankSlot slot, int points)
        {
            bool stars = _rankKind > 0;
            var t = slot.Score;
            slot.Star.SetActive(stars);
            t.text = stars ? Coins(points) : "Level " + Coins(points);
            float size = t.resizeTextMaxSize;
            if (!slot.Booth)
            {
                float width = stars ? StarPill : LevelPill;
                Stretch(t.rectTransform, stars ? size * 1.65f : 8f, 0, stars ? size * 0.4f : 8f, 0);
                Center((RectTransform)t.transform.parent.parent, new Vector2(1f, 0.5f), new Vector2(-32f - width / 2f, 0f), new Vector2(width, 62f));
                return;
            }
            // On a counter the star and the number stand together in the middle.
            if (!stars)
            {
                Stretch(t.rectTransform);
                return;
            }
            float star = size * 1.2f, gap = size * 0.28f, number = t.preferredWidth + 4f;
            float from = -(star + gap + number) / 2f;
            Center((RectTransform)slot.Star.transform, new Vector2(0.5f, 0.5f), new Vector2(from + star / 2f, 1f), new Vector2(star, star));
            Center(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(from + star + gap + number / 2f, 0f), new Vector2(number, size * 1.4f));
        }

        static void ShowBooth(RankSlot slot, bool on)
        {
            slot.Avatar.transform.parent.gameObject.SetActive(on);
            slot.Name.gameObject.SetActive(on);
            slot.Score.transform.parent.gameObject.SetActive(on);
        }

        void FillChampions(BSBackend.ChampionList past, bool failed)
        {
            int n = past?.months != null ? Mathf.Min(past.months.Length, ChampionMonths) : 0;
            for (int m = 0; m < ChampionMonths; m++)
            {
                _championCards[m].gameObject.SetActive(m < n);
                if (m >= n) continue;
                _championMonthTxt[m].text = BSRankData.MonthName(past.months[m].month);
                for (int i = 0; i < 3; i++)
                {
                    var slot = _champions[m, i];
                    bool on = i < past.months[m].rows.Length;
                    slot.Avatar.transform.parent.gameObject.SetActive(on);
                    slot.Name.gameObject.SetActive(on);
                    slot.Score.transform.parent.parent.gameObject.SetActive(on);
                    if (slot.Star != null) slot.Star.SetActive(on);
                    if (on) Fill(slot, past.months[m].rows[i]);
                }
            }
            _championView.GetComponent<ScrollRect>().content.sizeDelta = new Vector2(0f, n * 440f + 10f);
            _rankEmpty = past == null;
            _rankNote.text = past == null ? "Loading..." : n == 0 ? "The first champions are known when this month ends!" : "";
        }

        static void Fill(RankSlot slot, BSBackend.Row e)
        {
            slot.Avatar.sprite = Fest("avatar_" + e.avatar) ?? Fest("avatar_" + DefaultAvatar);
            slot.Name.text = e.name;
            slot.Score.text = Coins(e.points);
        }

        void TickRank()
        {
            if (_rankPopup != null && _rankPopup.activeSelf) TickRankTimer();
        }

        void TickRankTimer()
        {
            var left = _rankKind == 1 ? BSRankData.WeekLeft : BSRankData.MonthLeft;
            // A new week or month began while looking: its list is asked for at once.
            if (_rankLeft >= System.TimeSpan.Zero && left > _rankLeft && _rankKind > 0)
            {
                _rankLeft = left;
                FillRank();
            }
            _rankLeft = left;
            if (left.Minutes == _rankMinute) return;
            _rankMinute = left.Minutes;
            _rankTimerTxt.text = BSRankData.Short(left);
        }

        // ------------------------------------------------------------------ The climb after a level won

        /// The leaderboard opens on the list the player rose in, their row climbs past those it overtook (into a booth, when
        /// among the first three), then the home page comes back by itself, unless the page is touched.
        IEnumerator RankRise(BSBackend.Climb c)
        {
            int kindWas = _rankKind;
            _rankKind = System.Array.IndexOf(RankKinds, c.kind);
            _rankCountry = c.country;
            SelectTab(2);
            int asked = ++_rankAsked; // an answer on its way does not fill the list anew
            bool Here() => _tab == 2 && _rankAsked == asked;

            var me = System.Array.Find(c.board.rows, r => r.me);
            var others = new List<BSBackend.Row>(System.Array.FindAll(c.board.rows, r => !r.me));
            int points = c.board.me.points, to = c.to, from = me != null ? Mathf.Min(c.from, others.Count + 1) : c.from;
            bool list = me != null && from > 3;
            int stop = Mathf.Max(to, 4);
            var row = _rankMe.Row.rectTransform;
            var scroll = _rankListView.GetComponent<ScrollRect>();

            void At(float k)
            {
                if (list) PlaceRankRise(Mathf.Lerp(from, stop, k));
                _rankMe.Rank.text = Mathf.RoundToInt(Mathf.Lerp(c.from, list ? stop : to, k)).ToString();
                ScoreOf(_rankMe, Mathf.RoundToInt(Mathf.Lerp(c.was, points, k)));
            }

            if (me == null) FillBoard(c.board); // too far down to be listed: only the number climbs
            else FillBoard(Order(others, me, list ? others.Count + 1 : from, c.was));
            if (me == null) { scroll.verticalNormalizedPosition = 0f; SeeRankRows(); }
            if (list)
            {
                Stretch(scroll.viewport, 24f, 26f, 24f, 26f);
                scroll.enabled = false;
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = Vector2.one;
                row.pivot = new Vector2(0.5f, 0.5f);
            }
            if (list || me == null) At(0f);
            yield return new WaitForSecondsRealtime(0.8f);

            if (Here()) BSAudioManager.Instance?.PlayUi("whoosh");
            if (list || me == null)
            {
                string shown = _rankMe.Rank.text;
                float seconds = Mathf.Clamp(0.8f + (c.from - stop) * 0.11f, 1.1f, 2.8f);
                for (float t = 0f; t < seconds && Here(); t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    At(0.5f - 0.5f * Mathf.Cos(t / seconds * Mathf.PI));
                    row.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t / seconds * Mathf.PI));
                    if (_rankMe.Rank.text != shown)
                    {
                        shown = _rankMe.Rank.text;
                        BSAudioManager.Instance?.Play("toggleOn", 0.6f, 0.02f, 0.07f); BSAudioManager.Instance?.Tick();
                    }
                    yield return null;
                }
                if (Here()) At(1f);
            }
            if (to <= 3 && list && Here())
            {
                // From the top of the list up to the booth.
                Vector3 start = row.position, end = _booths[to - 1].Avatar.transform.position;
                for (float t = 0f; t < 0.45f && Here(); t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    float k = t / 0.45f;
                    k *= k;
                    row.position = Vector3.Lerp(start, end, k);
                    row.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, k);
                    yield return null;
                }
            }
            else if (to <= 3)
                for (int place = from - 1; place > to && Here(); place--)
                {
                    FillBoard(Order(others, me, place, points));
                    BSAudioManager.Instance?.Play("toggleOn", 0.6f, 0.02f, 0.07f); BSAudioManager.Instance?.Tick();
                    yield return Jump(BoothBox(place), 0.1f, 0.4f);
                }
            if (Here())
            {
                if (to <= 3) FillBoard(c.board);
                yield return Slam(to <= 3 ? BoothBox(to) : row, to <= 3 ? 0.16f : 0.12f);
            }

            yield return Linger(Here);
            if (_stays && Here())
            {
                float y = scroll.content.anchoredPosition.y;
                FillBoard(c.board);
                scroll.content.anchoredPosition = new Vector2(0f, y);
                SeeRankRows();
            }
            else if (Here())
            {
                SelectTab(1);
                while (_rankPopup.activeSelf && _tab == 1) yield return null;
                if (_tab == 1) _rankKind = kindWas;
            }
            while (_tab == 2) yield return null;
            _letGo = false;
        }

        RectTransform BoothBox(int place) => (RectTransform)_booths[place - 1].Avatar.transform.parent.parent;

        /// The list with the player at `place` with `points`.
        static BSBackend.Board Order(List<BSBackend.Row> others, BSBackend.Row me, int place, int points)
        {
            var rows = new List<BSBackend.Row>(others);
            rows.Insert(place - 1, new BSBackend.Row { name = me.name, avatar = me.avatar, points = points, me = true });
            for (int i = 0; i < rows.Count; i++)
                if (!rows[i].me) rows[i] = new BSBackend.Row { name = rows[i].name, avatar = rows[i].avatar, points = rows[i].points, rank = i + 1 };
                else rows[i].rank = i + 1;
            return new BSBackend.Board { rows = rows.ToArray(), me = new BSBackend.Place { rank = place, points = points } };
        }

        /// The player's row at `place` (4 or below, between two while it climbs): those it passed have moved down by one.
        void PlaceRankRise(float place)
        {
            float mine = place - 4f;
            var scroll = _rankListView.GetComponent<ScrollRect>();
            float seen = scroll.viewport.rect.height, y = 8f + mine * RankRowStep + RankRowH * 0.5f;
            float top = Mathf.Clamp(y - seen * 0.5f, 0f, Mathf.Max(0f, scroll.content.rect.height - seen));
            scroll.content.anchoredPosition = new Vector2(0f, top);
            _rankRise = mine;
            SeeRankRows();
            _rankMe.Row.rectTransform.anchoredPosition = new Vector2(0f, top - y - 26f);
        }

        // ------------------------------------------------------------------ "How it works"

        void BuildRankInfo(Transform root) => _rankInfo = MakeGuide(root, "RankInfo", "Leaderboard",
            ("info_step_cans", "Beat levels!"),
            ("info_step_stars", "Stars for every level: 1, hard 2, super hard 3!"),
            ("info_step_winner", "Finish the week or the month in the top 10 and win prizes!"));

        void OpenRankInfo() => OpenGuide(_rankInfo);
    }
}
