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
        GameObject _failDucks, _failStreak, _failBalloon;
        Image _failBuoy, _failBuoyTo;
        Text _failStreakTxt, _failCoinsTxt, _failBalloonTxt;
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
            _failBuoyTo = to;

            _failStreak = MakeLostBadge(info, "Streak", "badge_streak", out _failStreakTxt);
            _failBalloon = MakeLostBadge(info, "Balloon", "badge_balloon", out _failBalloonTxt);
            Center(MakeTxt(info, "Txt", "You will <color=#D9201A>lose</color> your progress!", 44, Navy, TextAnchor.MiddleCenter, false).rectTransform, new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(700f, 60f));

            // The store offers stay under both.
            BuildOffers(all);
            _failPopup.SetActive(false);
        }

        GameObject MakeLostBadge(Transform info, string name, string art, out Text txt)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(info, false);
            Center(MakeArt(go.transform, "Disc", "Festival/" + art, Color.white).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(190f, 196f));
            var label = MakeBar(go.transform, "Pill", "ui_badge_label");
            Center(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -82f), new Vector2(190f, 54f));
            txt = MakeTxt(label.transform, "Txt", "", 32, Brown, TextAnchor.MiddleCenter, false);
            Stretch(txt.rectTransform);
            Center(MakeArt(go.transform, "Lost", "Festival/icon_lost", Color.white).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(82f, 72f), new Vector2(82f, 82f));
            return go;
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
            // The multiplier falls back to x1; with none yet, there is nothing of the race to lose.
            bool ducks = BSDuckRace.Step > 0 && BSGameManager.Instance.FirstTry && !BSGameManager.Instance.Reviewing;
            DressBuoy(_failBuoy, "x" + BSDuckRace.Multiplier, true);
            DressBuoy(_failBuoyTo, "x" + BSDuckRace.Multipliers[0], false);
            _failDucks.SetActive(ducks);
            _failStreak.SetActive(streak > 0);
            _failStreakTxt.text = "Streak x" + streak;
            bool balloon = BSBalloon.Step > BSBalloon.Floor;
            _failBalloon.SetActive(balloon);
            _failBalloonTxt.text = $"{BSBalloon.Step}/{BSBalloon.NextStop}";
            // Side by side, smaller when there are three.
            LayLost((_failDucks, 452f), (_failStreak, 214f), (_failBalloon, 214f));

            FillOffers();
            _failOffer.gameObject.SetActive(true);
            _failAsk.gameObject.SetActive(false);
            _failOffer.anchoredPosition = new Vector2(0f, 170f);
            _failTouch.blocksRaycasts = true;
            OpenCard(_failPopup);
        }

        static void LayLost(params (GameObject go, float w)[] things)
        {
            float all = 0f;
            foreach (var (go, w) in things) if (go.activeSelf) all += w;
            float k = Mathf.Min(1f, 716f / Mathf.Max(1f, all)), x = -all * k / 2f;
            foreach (var (go, w) in things)
            {
                if (!go.activeSelf) continue;
                Center((RectTransform)go.transform, new Vector2(0.5f, 0.59f), new Vector2(x + w * k / 2f, 0f), Vector2.zero);
                go.transform.localScale = Vector3.one * k;
                x += w * k;
            }
        }

        /// With nothing to lose there is nothing to ask.
        void TurnDownOffer()
        {
            if (_failDucks.activeSelf || _failStreak.activeSelf || _failBalloon.activeSelf) StartCoroutine(SlideToAsk(_failPopup, _failTouch, _failOffer, _failAsk));
            else GiveUpLevel();
        }

        IEnumerator SlideToAsk(GameObject popup, CanvasGroup touch, RectTransform first, RectTransform then)
        {
            touch.blocksRaycasts = false;
            float y = first.anchoredPosition.y;
            float off = ((RectTransform)popup.transform).rect.width + 60f;
            then.gameObject.SetActive(true);
            const float seconds = 0.42f;
            for (float t = 0f; t < seconds; t += Mathf.Min(Time.deltaTime, 0.05f))
            {
                float k = t / seconds;
                k = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(2f - 2f * k, 3f) * 0.5f;
                first.anchoredPosition = new Vector2(off * k, y);
                then.anchoredPosition = new Vector2(off * (k - 1f), y);
                yield return null;
            }
            then.anchoredPosition = new Vector2(0f, y);
            first.gameObject.SetActive(false);
            touch.blocksRaycasts = true;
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
