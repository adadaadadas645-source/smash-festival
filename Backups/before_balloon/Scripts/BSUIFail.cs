using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Out of balls: first the offer of five more; turned down, it slides off to the right and what would be lost slides in.
    public partial class BSUIController
    {
        GameObject _failPopup;
        RectTransform _failOffer, _failAsk;
        GameObject _failDucks, _failStreak;
        Image _failBuoy;
        Text _failStreakTxt, _failCoinsTxt;
        CanvasGroup _failTouch;

        void BuildFailPopup(Transform root)
        {
            var dim = MakePanel(root, "FailPopup", null, new Color(0f, 0.02f, 0.10f, 0.74f), false);
            Stretch(dim.rectTransform);
            _failPopup = dim.gameObject;
            var all = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            all.SetParent(dim.transform, false);
            Stretch(all);

            var pill = MakeBar(all, "CoinPill", "ui_counter");
            Place(pill.rectTransform, new Vector2(0f, 1f), new Vector2(54f, -120f), new Vector2(250f, 78f));
            Center(MakeArt(pill.transform, "Coin", "Festival/icon_coin", Color.white).rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(100f, 100f));
            _failCoinsTxt = MakeTxt(pill.transform, "Txt", "0", 40, Color.white);
            Stretch(_failCoinsTxt.rectTransform, 80, 0, 14, 0);

            _failTouch = new GameObject("Cards", typeof(RectTransform)).AddComponent<CanvasGroup>();
            _failTouch.transform.SetParent(all, false);
            Stretch((RectTransform)_failTouch.transform);
            _failOffer = MakeFailCard("Offer", "Continue?", TurnDownOffer, out var info);
            Center(MakeArt(info, "Plus5", "Festival/offer_plus5", Color.white).rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(340f, 252f));
            Center(MakeTxt(info, "Txt", "Add 5 balls to keep playing!", 44, Navy, TextAnchor.MiddleCenter, false).rectTransform, new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(700f, 60f));

            _failAsk = MakeFailCard("Ask", "Are You Sure?", GiveUpLevel, out info);
            _failDucks = new GameObject("Ducks", typeof(RectTransform));
            _failDucks.transform.SetParent(info, false);
            _failBuoy = MakeArt(_failDucks.transform, "From", "Festival/cup_buoy_on", Color.white);
            Center(_failBuoy.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-134f, 0f), new Vector2(186f, 186f));
            BuoyText(_failBuoy.transform, 48);
            Center(MakeArt(_failBuoy.transform, "Duck", "Festival/icon_duck", Color.white).rectTransform, new Vector2(0.08f, 0.92f), Vector2.zero, new Vector2(92f, 92f));
            var arrow = MakeArt(_failDucks.transform, "Arrow", "Festival/icon_drop_arrow", Color.white);
            Center(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), new Vector2(86f, 86f));
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var to = MakeArt(_failDucks.transform, "To", "Festival/cup_buoy_off", Color.white);
            Center(to.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(138f, 0f), new Vector2(150f, 150f));
            BuoyText(to.transform, 46);
            DressBuoy(to, 1, false);

            _failStreak = new GameObject("Streak", typeof(RectTransform));
            _failStreak.transform.SetParent(info, false);
            var disc = MakeArt(_failStreak.transform, "Disc", "Festival/btn_booster", Color.white);
            Center(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(176f, 176f));
            Center(MakeArt(disc.transform, "Star", "Festival/icon_score_star", Color.white).rectTransform, new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(112f, 112f));
            var label = MakeBar(_failStreak.transform, "Pill", "ui_badge_label");
            Center(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(190f, 54f));
            _failStreakTxt = MakeTxt(label.transform, "Txt", "", 32, Brown, TextAnchor.MiddleCenter, false);
            Stretch(_failStreakTxt.rectTransform);
            Center(MakeArt(_failStreak.transform, "Lost", "Festival/icon_lost", Color.white).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(82f, 66f), new Vector2(82f, 82f));
            Center(MakeTxt(info, "Txt", "You will <color=#D9201A>lose</color> your progress!", 44, Navy, TextAnchor.MiddleCenter, false).rectTransform, new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(700f, 60f));

            // The store offer stays under both.
            AddBundle(all, 0f, "coins_small", "2,500", "x3", "Balls", "Comeback Offer", "TRY 299.99", "offer_plus5");
            Center((RectTransform)all.Find("Comeback Offer"), new Vector2(0.5f, 0.5f), new Vector2(0f, -520f), new Vector2(930f, 482f));
            _failPopup.SetActive(false);
        }

        RectTransform MakeFailCard(string name, string title, UnityEngine.Events.UnityAction no, out Transform info)
        {
            var card = MakePanel(_failTouch.transform, name, Fest("ui_popup_panel"), Color.white).rectTransform;
            Center(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(880f, 830f));
            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            Stretch(MakeTxt(plate.transform, "Title", title, 64, Color.white).rectTransform, 0, 16, 0, 0);
            var panel = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(panel.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 420f));
            info = panel.transform;

            var mid = new Vector2(0.5f, 0.5f);
            var go = MakeBarBtn(card, "Continue", "btn_green_large", null, 0, ContinueLevel);
            Center(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(640f, 172f));
            Center(MakeTxt(go.transform, "Lbl", "Continue", 56, Color.white).rectTransform, mid, new Vector2(-120f, 4f), new Vector2(300f, 80f));
            Center(MakeArt(go.transform, "Coin", "Festival/icon_coin", Color.white).rectTransform, mid, new Vector2(86f, 4f), new Vector2(86f, 86f));
            Center(MakeTxt(go.transform, "Cost", BSGameManager.ContinueCost.ToString(), 60, Color.white).rectTransform, mid, new Vector2(196f, 4f), new Vector2(150f, 80f));
            var close = MakeArtBtn(card, "Close", "btn_close", no);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
            return card;
        }

        public void ShowFailOffer(int coins, int streak)
        {
            HideGameMenu();
            Group(_hudRoot).alpha = 0f; // the coins take the shot counter's corner
            _failCoinsTxt.text = coins.ToString();
            bool ducks = BSDuckRace.Step > 0;
            _failDucks.SetActive(ducks);
            _failStreak.SetActive(streak > 0);
            DressBuoy(_failBuoy, BSDuckRace.Multiplier, true);
            _failStreakTxt.text = "Streak x" + streak;
            Center((RectTransform)_failDucks.transform, new Vector2(0.5f, 0.59f), new Vector2(streak > 0 ? -122f : 0f, 0f), Vector2.zero);
            Center((RectTransform)_failStreak.transform, new Vector2(0.5f, 0.59f), new Vector2(ducks ? 246f : 0f, 0f), Vector2.zero);

            _failOffer.gameObject.SetActive(true);
            _failAsk.gameObject.SetActive(false);
            _failOffer.anchoredPosition = new Vector2(0f, 170f);
            _failTouch.blocksRaycasts = true;
            OpenCard(_failPopup);
        }

        /// With nothing to lose there is nothing to ask.
        void TurnDownOffer()
        {
            if (_failDucks.activeSelf || _failStreak.activeSelf) StartCoroutine(SlideToAsk());
            else GiveUpLevel();
        }

        IEnumerator SlideToAsk()
        {
            _failTouch.blocksRaycasts = false;
            float off = ((RectTransform)_failPopup.transform).rect.width + 60f;
            _failAsk.gameObject.SetActive(true);
            const float seconds = 0.42f;
            for (float t = 0f; t < seconds; t += Mathf.Min(Time.deltaTime, 0.05f))
            {
                float k = t / seconds;
                k = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(2f - 2f * k, 3f) * 0.5f;
                _failOffer.anchoredPosition = new Vector2(off * k, 170f);
                _failAsk.anchoredPosition = new Vector2(off * (k - 1f), 170f);
                yield return null;
            }
            _failAsk.anchoredPosition = new Vector2(0f, 170f);
            _failOffer.gameObject.SetActive(false);
            _failTouch.blocksRaycasts = true;
        }

        void ContinueLevel()
        {
            var gm = BSGameManager.Instance;
            if (!gm.Reviewing && gm.Coins < BSGameManager.ContinueCost) { ShowToast("Not enough coins!"); return; }
            gm.ContinueWithCoins();
        }

        void GiveUpLevel() => BSGameManager.Instance.GiveUp();
    }
}
