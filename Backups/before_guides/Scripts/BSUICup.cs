using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The Duck Race's page: the pond with the three leaders, the multiplier's buoys, the racers' list, its info and prize cards.
    public partial class BSUIController
    {
        const float PondH = 900f, CupListTop = 1200f;

        GameObject _cupPage, _cupInfo, _cupPrize;
        Text _cupTimer, _cupBadgeTxt, _cupPrizeTxt, _cupPrizeCoins;
        ScrollRect _cupScroll;
        readonly RectTransform[] _ducks = new RectTransform[3];
        readonly Vector2[] _duckRest = new Vector2[3];
        readonly Text[] _duckNames = new Text[3];
        readonly Image[] _buoys = new Image[5];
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
            MakeDuck(view, 1, "cup_duck_silver", new Vector2(-318f, -668f), 292f, new Vector2(0.4925f, 0.275f), 0.885f);
            MakeDuck(view, 2, "cup_duck_bronze", new Vector2(318f, -668f), 280f, new Vector2(0.4975f, 0.262f), 0.93f);
            MakeDuck(view, 0, "cup_duck_gold", new Vector2(0f, -632f), 356f, new Vector2(0.495f, 0.228f), 0.955f);

            var plate = MakeArt(page, "Title", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(580f, 168f));
            Stretch(MakeTxt(plate.transform, "Text", "Duck Race", 64, Color.white).rectTransform, 0, 12, 0, 0);
            var timer = MakeBar(page, "Timer", "ui_timer");
            timer.raycastTarget = false;
            Center(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -306f), new Vector2(256f, 70f));
            var clock = MakeArt(timer.transform, "Clock", "Festival/icon_clock", Color.white);
            clock.raycastTarget = false;
            Center(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(62f, 62f));
            _cupTimer = MakeTxt(timer.transform, "Left", "", 34, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_cupTimer.rectTransform, 66, 0, 12, 0);
            var info = MakeArtBtn(page, "Info", "btn_info", () => OpenCard(_cupInfo));
            Place(info.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(34f, -128f), new Vector2(124f, 124f));
            var close = MakeArtBtn(page, "Close", "btn_close", () => ClosePage(_cupPage));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-34f, -128f), new Vector2(124f, 124f));

            BuildBuoys(page);
            BuildCupList(page);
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
            var sign = MakeBar(pond, "Name" + (place + 1), "ui_name_field");
            sign.raycastTarget = false;
            Center(sign.rectTransform, new Vector2(0.5f, 1f), new Vector2(at.x, at.y - size * (foot - 0.5f) - 40f), new Vector2(place == 0 ? 310f : 280f, 66f));
            _duckNames[place] = MakeTxt(sign.transform, "Text", "", 34, Color.white);
            Fit(_duckNames[place], 34);
            Stretch(_duckNames[place].rectTransform, 22, 4, 22, 4);
        }

        void BuildBuoys(Transform page)
        {
            var hint = MakeTxt(page, "Hint", "Win in a row to grow your multiplier!", 40, Color.white);
            Center(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -950f), new Vector2(940f, 56f));
            var rope = MakePanel(page, "Rope", null, new Color(0.96f, 0.80f, 0.46f), false);
            rope.raycastTarget = false;
            Center(rope.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1080f), new Vector2(760f, 14f));
            for (int i = 0; i < _buoys.Length; i++)
            {
                _buoys[i] = MakeArt(page, "Buoy" + i, "Festival/cup_buoy_off", Color.white);
                _buoys[i].raycastTarget = false;
                Center(_buoys[i].rectTransform, new Vector2(0.5f, 1f), new Vector2((i - 2) * 187f, -1080f), new Vector2(172f, 172f));
                BuoyText(_buoys[i].transform, 46);
            }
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

        static void DressBuoy(Image buoy, int multiplier, bool on)
        {
            buoy.sprite = Fest(on ? "cup_buoy_on" : "cup_buoy_off");
            var t = buoy.transform.Find("X").GetComponent<Text>();
            t.text = "x" + multiplier;
            t.color = on ? Color.white : Navy;
            t.GetComponent<Outline>().enabled = on;
        }

        void BuildCupList(Transform page)
        {
            var panel = MakePanel(page, "Panel", Fest("rank_panel"), Color.white);
            panel.pixelsPerUnitMultiplier = 1.4f;
            Stretch(panel.rectTransform, 12f, 36f, 12f, CupListTop);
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
            int prize = place == 0 ? 0 : BSDuckRace.PrizeOf(place);
            Stretch(slot.Name.rectTransform, 216, 0, prize > 0 ? 452 : 262, 0);
            if (place >= 1 && place <= 3)
            {
                var badge = slot.Rank.transform.parent.GetComponent<Image>();
                badge.sprite = Fest("rank_star_" + (place == 1 ? "gold" : place == 2 ? "silver" : "bronze"));
                badge.color = Color.white;
                badge.rectTransform.sizeDelta = new Vector2(88f, 88f);
            }
            if (prize == 0) return slot;
            var right = new Vector2(1f, 0.5f);
            var coin = MakeArt(slot.Row.transform, "PrizeCoin", "Festival/icon_coin", Color.white);
            coin.raycastTarget = false;
            Center(coin.rectTransform, right, new Vector2(-412f, 0f), new Vector2(58f, 58f));
            var t = MakeTxt(slot.Row.transform, "Prize", prize.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture), 34, new Color(1f, 0.88f, 0.30f), TextAnchor.MiddleLeft);
            Center(t.rectTransform, right, new Vector2(-322f, 0f), new Vector2(112f, 50f));
            return slot;
        }

        void OpenCup()
        {
            FillCup();
            OpenPage(_cupPage);
        }

        void FillCup()
        {
            var me = new BSRankEntry { Name = PlayerName, Avatar = PlayerAvatar, IsMe = true };
            var board = BSDuckRace.Board(me);
            for (int i = 0; i < board.Count; i++)
            {
                Fill(_cupRows[i], board[i]);
                _cupRows[i].Rank.text = (i + 1).ToString();
                _cupRows[i].Row.sprite = Fest(board[i].IsMe ? "rank_row_me" : "rank_row");
                if (i < 3) _duckNames[i].text = board[i].Name;
            }
            Fill(_cupMe, me);
            _cupMe.Rank.text = (board.IndexOf(me) + 1).ToString();
            for (int i = 0; i < _buoys.Length; i++)
            {
                bool on = i == BSDuckRace.Step;
                DressBuoy(_buoys[i], BSDuckRace.Steps[i], on);
                _buoys[i].rectTransform.localScale = Vector3.one * (on ? 1.1f : 1f);
                if (on) _buoys[i].transform.SetAsLastSibling();
            }
            _cupScroll.verticalNormalizedPosition = 1f;
        }

        void TickCup()
        {
            if (_cupPage == null) return;
            if (_cupPage.activeSelf) MovePond();

            var left = BSDuckRace.Left;
            if (left.Seconds == _cupSecond) return;
            _cupSecond = left.Seconds;
            _cupTimer.text = _cupBadgeTxt.text = left.Days > 0 ? $"{left.Days}d {left.Hours}h" : $"{left.Hours}h {left.Minutes}m";
            // A race that ended: its prize is handed over on the home page, when nothing else is going on there.
            if (_menuRoot.activeInHierarchy && _nav.blocksRaycasts && !_cupPrize.activeSelf && !_cupPage.activeSelf && !_balPage.activeSelf && BSDuckRace.PrizePlace > 0)
            {
                _cupPrizeTxt.text = $"You finished number {BSDuckRace.PrizePlace}!";
                _cupPrizeCoins.text = "+" + BSDuckRace.PrizeOf(BSDuckRace.PrizePlace).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
                OpenCard(_cupPrize);
            }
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
            var card = TitledCard(root, "CupInfo", "How to Play", 1300f, out _cupInfo);
            AddRankStep(card, 0, "info_step_cans", "Win levels\nto collect ducks");
            AddRankStep(card, 1, "cup_buoy_on", "Win in a row\nto grow the\nmultiplier");
            AddRankStep(card, 2, "info_step_winner", "Reach top 10\nand win coins");
            BuoyText(card.Find("Step2/Art"), 74).text = "x100";
            var ok = MakeBarBtn(card, "Ok", "btn_green_large", "Got It", 60, () => CloseCard(_cupInfo));
            Place(ok.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(500f, 148f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => CloseCard(_cupInfo));
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
        }

        void BuildCupPrize(Transform root)
        {
            var card = TitledCard(root, "CupPrize", "Race Over!", 900f, out _cupPrize);
            var duck = MakeArt(card, "Duck", "Festival/icon_duck", Color.white);
            Center(duck.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(300f, 300f));
            _cupPrizeTxt = MakeTxt(card, "Place", "", 54, Color.white);
            Center(_cupPrizeTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -500f), new Vector2(780f, 80f));
            var coin = MakeArt(card, "Coin", "Festival/icon_coin", Color.white);
            Center(coin.rectTransform, new Vector2(0.5f, 1f), new Vector2(-110f, -600f), new Vector2(96f, 96f));
            _cupPrizeCoins = MakeTxt(card, "Coins", "", 66, new Color(1f, 0.88f, 0.30f), TextAnchor.MiddleLeft);
            Center(_cupPrizeCoins.rectTransform, new Vector2(0.5f, 1f), new Vector2(84f, -600f), new Vector2(260f, 90f));
            var claim = MakeBarBtn(card, "Claim", "btn_green_large", "Claim", 62, () =>
            {
                int coins = BSDuckRace.TakePrize();
                CloseCard(_cupPrize);
                if (coins == 0) return;
                BSGameManager.Instance.ClaimBonusCoins(coins);
                FlyCoins(coins, BSGameManager.Instance.Coins);
            });
            Place(claim.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(500f, 156f));
        }

        // ------------------------------------------------------------------ After a win

        public void ShowDucksWon(int ducks)
        {
            if (ducks > 0) StartCoroutine(DucksWon(ducks));
        }

        /// "+25" and a duck drop into the race's badge on the home page.
        IEnumerator DucksWon(int ducks)
        {
            yield return new WaitForSecondsRealtime(0.7f);
            var badge = (RectTransform)_menuRoot.transform.Find("EventDuck");
            var duck = MakeArt(badge, "Won", "Festival/icon_duck", Color.white);
            duck.raycastTarget = false;
            Center(duck.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            var n = MakeTxt(duck.transform, "N", "+" + ducks, 64, Color.white, TextAnchor.MiddleLeft);
            Center(n.rectTransform, new Vector2(1f, 0.5f), new Vector2(130f, 0f), new Vector2(240f, 90f));
            var g = Group(duck.gameObject);
            g.blocksRaycasts = false;
            for (float t = 0f; t < 1.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float pop = Mathf.Clamp01(t / 0.25f), go = Mathf.Clamp01((t - 1.1f) / 0.5f);
                go *= go;
                duck.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(190f, 0f), Vector2.zero, go);
                duck.rectTransform.localScale = Vector3.one * (pop * (1f + 0.3f * Mathf.Sin(pop * Mathf.PI)) * Mathf.Lerp(1f, 0.5f, go));
                g.alpha = 1f - Mathf.Clamp01((go - 0.8f) / 0.2f);
                yield return null;
            }
            Destroy(duck.gameObject);
            for (float t = 0f; t < 0.25f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                badge.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(t / 0.25f * Mathf.PI));
                yield return null;
            }
            badge.localScale = Vector3.one;
        }
    }
}
