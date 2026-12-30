using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Out of balls: a band comes down and says so, then "Continue?" drops in with the coins at its side and the store's offers
    /// under it. Its cross first shows, in the same card, what would be lost; the second time all of it falls away and the
    /// level's own card comes, to try again. The shop opens over it when the coins do not reach, and leads back to it.
    public partial class BSUIController
    {
        const float FailCardY = 170f, FailPillX = 54f;

        GameObject _failPopup, _failBand, _lostPopup;
        RectTransform _failCard, _failPill, _failBandBox, _failPlus, _failLose, _failCaptain, _failBubble, _failGo, _failVideo;
        GameObject _failDucks, _failBalloon;
        Image _failBuoy, _failBuoyTo;
        Text _failSay, _failCoinsTxt, _failBalloonTxt, _lostTitle, _lostTxt, _failPlusTxt, _failVideoTxt;
        CanvasGroup _failTouch;
        Coroutine _failMove;
        bool _failWarned, _failFeatureWarned;
        RectTransform _failFeature;
        Text _failTitle, _failCostTxt;

        // An event's own "you will lose" step (the Jump Race's, in its own folder): asked after the ducks and the balloon,
        // or alone when they have nothing to lose. Without the folder these do nothing and the step never comes.
        partial void FeatureLoss(ref bool has);
        partial void BuildFeatureLoss(Transform info, bool exit);
        partial void DressFeatureLoss();

        void BuildFailPopup(Transform root)
        {
            BuildFailBand(root);

            var dim = MakePanel(root, "FailPopup", null, new Color(0f, 0.02f, 0.10f, 0.80f), false);
            Stretch(dim.rectTransform);
            _failPopup = dim.gameObject;
            _failTouch = new GameObject("Panel", typeof(RectTransform)).AddComponent<CanvasGroup>();
            var all = (RectTransform)_failTouch.transform;
            all.SetParent(dim.transform, false);
            Stretch(all);

            // The store's offers lie under the card, so the card passes over them.
            BuildOffers(all);
            _failCard = MakeFailCard(all, out var info);

            // The coins, with a plus: the shop.
            var pill = MakeBar(all, "CoinPill", "ui_counter");
            _failPill = pill.rectTransform;
            Place(_failPill, new Vector2(0f, 1f), new Vector2(FailPillX, -120f), new Vector2(250f, 78f));
            var shop = pill.gameObject.AddComponent<Button>();
            shop.onClick.AddListener(() =>
            {
                BSAudioManager.Instance?.PlayUi("tap");
                OpenShopOver();
            });
            var coin = MakeArt(pill.transform, "Coin", "Festival/icon_coin", Color.white);
            coin.raycastTarget = true;
            Center(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(100f, 100f));
            var plus = MakeArt(coin.transform, "Plus", "Festival/btn_plus", Color.white);
            plus.raycastTarget = false;
            Center(plus.rectTransform, new Vector2(1f, 0f), new Vector2(-14f, 14f), new Vector2(50f, 50f));
            _failCoinsTxt = MakeTxt(pill.transform, "Txt", "0", 40, Color.white);
            Stretch(_failCoinsTxt.rectTransform, 80, 0, 14, 0);

            // What five balls bring.
            _failPlus = MakeFailSide(info, "Plus");
            Center(MakeArt(_failPlus, "Plus5", "Festival/offer_plus5", Color.white).rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(340f, 252f));
            _failPlusTxt = MakeTxt(_failPlus, "Txt", "Add " + BSEconomy.CoinBalls + " balls to keep playing!", 44, Navy, TextAnchor.MiddleCenter, false);
            // Kept well inside the cream panel's rounded edges; a long line breaks in two and shrinks to fit.
            Center(_failPlusTxt.rectTransform, new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(560f, 96f));
            _failPlusTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            _failPlusTxt.verticalOverflow = VerticalWrapMode.Truncate;
            _failPlusTxt.lineSpacing = 0.9f;
            _failPlusTxt.resizeTextForBestFit = true;
            _failPlusTxt.resizeTextMinSize = 26;
            _failPlusTxt.resizeTextMaxSize = 40;

            // What goes without them: the captain says it.
            _failLose = MakeFailSide(info, "Lose");
            var gull = MakeArt(_failLose, "Captain", "Festival/leave_level", Color.white);
            _failCaptain = gull.rectTransform;
            Center(_failCaptain, new Vector2(0f, 0f), new Vector2(160f, 186f), new Vector2(232f, 216f));
            _failBubble = new GameObject("Bubble", typeof(RectTransform)).GetComponent<RectTransform>();
            _failBubble.SetParent(_failLose, false);
            Place(_failBubble, new Vector2(0f, 0.5f), new Vector2(284f, 0f), new Vector2(428f, 312f));
            _failBubble.pivot = new Vector2(0f, 0.5f); // it grows out of the captain's beak
            _failBubble.anchoredPosition = new Vector2(284f, 0f);
            var line = new Color(0.16f, 0.42f, 0.86f);
            var flat = CreateRoundedSprite(128, 128, 30, false);
            foreach (bool edge in new[] { true, false })
            {
                var tail = MakePanel(_failBubble, "Tail", null, edge ? line : Color.white, false);
                tail.raycastTarget = false;
                Center(tail.rectTransform, new Vector2(0f, 0.5f), new Vector2(edge ? 14f : 22f, 16f), new Vector2(46f, 46f));
                tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var face = MakePanel(_failBubble, "Face", flat, edge ? line : Color.white);
                face.raycastTarget = false;
                float m = edge ? 8f : 14f;
                Stretch(face.rectTransform, m + 6f, m, m, m);
                if (!edge) tail.transform.SetAsLastSibling();
            }

            _failDucks = new GameObject("Ducks", typeof(RectTransform));
            _failDucks.transform.SetParent(_failBubble, false);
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
            _failBalloon = MakeLostBadge(_failBubble, "Balloon", "badge_balloon", out _failBalloonTxt);
            var say = _failSay = MakeTxt(_failBubble, "Txt", "You will <color=#D9201A>lose</color>\nyour progress!", 38, Navy, TextAnchor.MiddleCenter, false);
            Center(say.rectTransform, new Vector2(0.5f, 0.19f), new Vector2(4f, 0f), new Vector2(420f, 100f));

            // The event's step, filled by the event itself.
            _failFeature = MakeFailSide(info, "Feature");
            BuildFeatureLoss(_failFeature, false);
            _failFeature.gameObject.SetActive(false);

            _failPopup.SetActive(false);
            BuildLostPopup(root);
        }

        static RectTransform MakeFailSide(Transform info, string name)
        {
            var side = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            side.SetParent(info, false);
            Stretch(side);
            return side;
        }

        /// The band over the whole width: "Out of Balls!".
        void BuildFailBand(Transform root)
        {
            var cover = MakePanel(root, "FailBand", null, Color.clear, false); // nothing is touched while it is there
            Stretch(cover.rectTransform);
            _failBand = cover.gameObject;
            var band = MakePanel(cover.transform, "Band", null, new Color(0.02f, 0.16f, 0.62f), false);
            _failBandBox = band.rectTransform;
            _failBandBox.anchorMin = new Vector2(0f, 0.5f);
            _failBandBox.anchorMax = new Vector2(1f, 0.5f);
            _failBandBox.sizeDelta = new Vector2(40f, 290f);
            foreach (float y in new[] { 0f, 1f })
            {
                var rim = MakePanel(band.transform, "Rim", null, new Color(0.80f, 0.45f, 0.02f), false);
                rim.rectTransform.anchorMin = new Vector2(0f, y);
                rim.rectTransform.anchorMax = new Vector2(1f, y);
                rim.rectTransform.sizeDelta = new Vector2(0f, 30f);
                rim.rectTransform.anchoredPosition = Vector2.zero;
                var gold = MakePanel(rim.transform, "Gold", null, new Color(1f, 0.79f, 0.16f), false);
                Stretch(gold.rectTransform, 0f, 8f, 0f, 4f);
            }
            Stretch(MakeTxt(band.transform, "Txt", "Out of Balls!", 96, Color.white).rectTransform);
            _failBand.SetActive(false);
        }

        /// The level's card once it is lost: try again, or the cross to the home page.
        void BuildLostPopup(Transform root)
        {
            var dim = MakePanel(root, "LostPopup", null, new Color(0f, 0.02f, 0.10f, 0.80f), false);
            Stretch(dim.rectTransform);
            _lostPopup = dim.gameObject;
            var card = MakePanel(dim.transform, "Panel", Fest("ui_popup_panel"), Color.white).rectTransform;
            Center(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 900f));
            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            _lostTitle = MakeTxt(plate.transform, "Title", "", 68, Color.white);
            Stretch(_lostTitle.rectTransform, 0, 16, 0, 0);
            var info = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(info.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 490f));
            Center(MakeArt(info.transform, "Heart", "Festival/icon_heart_broken", Color.white).rectTransform, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(320f, 237f));
            Center(MakeTxt(info.transform, "Failed", "Level Failed!", 60, Navy, TextAnchor.MiddleCenter, false).rectTransform, new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(700f, 80f));
            _lostTxt = MakeTxt(info.transform, "Txt", "", 40, Brown, TextAnchor.MiddleCenter, false);
            Center(_lostTxt.rectTransform, new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(700f, 56f));
            var again = MakeBarBtn(card, "Again", "btn_green_large", "Try Again", 62, () => BSGameManager.Instance.TryAgain());
            Center(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(640f, 172f));
            var close = MakeArtBtn(card, "Close", "btn_close", () => BSGameManager.Instance.LeaveLost());
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
            _lostPopup.SetActive(false);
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

        RectTransform MakeFailCard(Transform root, out Transform info)
        {
            var card = MakePanel(root, "Card", Fest("ui_popup_panel"), Color.white).rectTransform;
            Center(card, new Vector2(0.5f, 0.5f), new Vector2(0f, FailCardY), new Vector2(880f, 830f));
            var plate = MakeArt(card, "TitlePlate", "Festival/ui_popup_title", Color.white);
            Place(plate.rectTransform, TopMid, new Vector2(0f, 110f), new Vector2(800f, 232f));
            _failTitle = MakeTxt(plate.transform, "Title", "Continue?", 64, Color.white);
            Stretch(_failTitle.rectTransform, 0, 16, 0, 0);
            var panel = MakePanel(card, "Info", Fest("ui_offer_panel"), Color.white);
            Place(panel.rectTransform, TopMid, new Vector2(0f, -140f), new Vector2(760f, 420f));
            info = panel.transform;

            var mid = new Vector2(0.5f, 0.5f);
            var go = MakeBarBtn(card, "Continue", "btn_green_large", null, 0, ContinueLevel);
            _failGo = go.GetComponent<RectTransform>();
            Center(MakeTxt(go.transform, "Lbl", "Continue", 56, Color.white).rectTransform, mid, new Vector2(-120f, 4f), new Vector2(300f, 80f));
            Center(MakeArt(go.transform, "Coin", "Festival/icon_coin", Color.white).rectTransform, mid, new Vector2(86f, 4f), new Vector2(86f, 86f));
            _failCostTxt = MakeTxt(go.transform, "Cost", BSGameManager.ContinueCost.ToString(), 60, Color.white);
            Center(_failCostTxt.rectTransform, mid, new Vector2(196f, 4f), new Vector2(150f, 80f));
            // Three balls for a video, once in a try.
            var ad = MakeBarBtn(card, "Video", "btn_purple_large", null, 0, ContinueForVideo);
            _failVideo = ad.GetComponent<RectTransform>();
            Center(_failVideo, new Vector2(0.5f, 0f), new Vector2(-256f, 152f), new Vector2(240f, 140f));
            Center(MakeArt(ad.transform, "Pic", "Festival/icon_video", Color.white).rectTransform, mid, new Vector2(-46f, 4f), new Vector2(78f, 78f));
            _failVideoTxt = MakeTxt(ad.transform, "Lbl", "+" + BSAds.ContinueBalls, 54, Color.white);
            Center(_failVideoTxt.rectTransform, mid, new Vector2(44f, 4f), new Vector2(100f, 80f));
            var close = MakeArtBtn(card, "Close", "btn_close", TurnDownOffer);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(18f, 40f), new Vector2(116f, 116f));
            return card;
        }

        // ------------------------------------------------------------------ Coming and going

        public void ShowFailOffer(int coins)
        {
            HideGameMenu();
            CloseCard(_exitAsk);
            _failCoinsTxt.text = coins.ToString();
            // The multiplier falls back to x1; with none yet, there is nothing of the race to lose.
            bool ducks = BSDuckRace.Step > 0 && BSGameManager.Instance.FirstTry && !BSGameManager.Instance.Reviewing;
            DressBuoy(_failBuoy, "x" + BSDuckRace.Multiplier, true);
            DressBuoy(_failBuoyTo, "x" + BSDuckRace.Multipliers[0], false);
            _failDucks.SetActive(ducks);
            bool balloon = BSBalloon.Step > BSBalloon.Floor;
            _failBalloon.SetActive(balloon);
            _failBalloonTxt.text = $"{BSBalloon.Step}/{BSBalloon.NextStop}";
            LayLost(340f, 0.64f, (_failDucks, 452f), (_failBalloon, 286f));
            if (!ducks) _failBalloon.transform.localScale = Vector3.one * 0.75f;
            // Both: the ducks above, the balloon under them, and the words in one line.
            bool both = ducks && balloon;
            if (both)
            {
                Center((RectTransform)_failDucks.transform, new Vector2(0.5f, 0f), new Vector2(6f, 230f), Vector2.zero);
                _failDucks.transform.localScale = Vector3.one * 0.52f;
                Center((RectTransform)_failBalloon.transform, new Vector2(0.5f, 0f), new Vector2(6f, 122f), Vector2.zero);
                _failBalloon.transform.localScale = Vector3.one * 0.50f;
            }
            _failSay.text = "You will <color=#D9201A>lose</color>" + (both ? " " : "\n") + "your progress!";
            _failSay.fontSize = both ? 25 : 36;
            Center(_failSay.rectTransform, new Vector2(0.5f, both ? 0.14f : 0.21f), new Vector2(4f, 0f), new Vector2(400f, both ? 44f : 96f));

            FillOffers();
            _failWarned = _failFeatureWarned = false;
            _failTitle.text = "Continue?";
            _failCostTxt.text = BSGameManager.Instance.NextContinueCost.ToString();
            _failPlus.gameObject.SetActive(true);
            _failLose.gameObject.SetActive(false);
            _failFeature.gameObject.SetActive(false);
            RunFail(FailComes());
        }

        void RunFail(IEnumerator move)
        {
            if (_failMove != null) StopCoroutine(_failMove);
            _failMove = StartCoroutine(move);
        }

        /// Everything of it put away at once (the level goes on, or another page comes).
        void StopFail()
        {
            if (_failMove != null) StopCoroutine(_failMove);
            _failMove = null;
            _failBand.SetActive(false);
        }

        static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        /// 0 to 1, quick at first, a little past its place and back.
        static float Land(float k, float past = 1.1f)
        {
            k = Mathf.Clamp01(k) - 1f;
            return 1f + (past + 1f) * k * k * k + past * k * k;
        }

        float FailHigh => ((RectTransform)_failPopup.transform.parent).rect.height;

        IEnumerator FailComes()
        {
            // The band falls in, stays a second, hops and falls out below.
            float edge = FailHigh * 0.5f + 190f;
            _failBandBox.anchoredPosition = new Vector2(0f, edge);
            _failBand.SetActive(true);
            BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.36f; t += Step())
            {
                _failBandBox.anchoredPosition = new Vector2(0f, edge * (1f - Land(t / 0.36f, 0.9f)));
                yield return null;
            }
            _failBandBox.anchoredPosition = Vector2.zero;
            for (float t = 0f; t < 1.0f; t += Step()) yield return null;
            yield return HopAndFall(y => _failBandBox.anchoredPosition = new Vector2(0f, y), edge);
            _failBand.SetActive(false);
            for (float t = 0f; t < 0.18f; t += Step()) yield return null;
            yield return FailDrops();
        }

        /// The card from above, then the coins from the left and the offers from below.
        IEnumerator FailDrops()
        {
            _failCoinsTxt.text = BSGameManager.Instance.Coins.ToString();
            // What is left on the table says what is offered: a video's three or five balls when that should do, else coins and the shop.
            var gm = BSGameManager.Instance;
            int left = Mathf.Max(0, gm.TotalObjects - gm.ClearedObjects), videoBalls = gm.VideoBalls;
            // A video on "Continue?" only when our server turns it on (BSEconomy.Video; off as in 1.10: coins only), once in a try,
            // and while it would bring balls.
            bool video = BSEconomy.Video && !gm.VideoBallsUsed && videoBalls > 0 && !gm.Reviewing;
            BSPerf.Log($"FAIL offer level {gm.CurrentLevel}: {left} blocks left, about {gm.ShotsNeeded} shots ({gm.ShotRate:0.0} a shot), video +{videoBalls}{(video ? "" : " not offered")}, coins {gm.Coins}");
            _failVideo.gameObject.SetActive(video);
            _failVideoTxt.text = "+" + videoBalls;
            _failPlusTxt.text = video
                ? "Only " + left + (left == 1 ? " block" : " blocks") + " left! Just " + videoBalls + " more balls!"
                : "Add " + BSEconomy.CoinBalls + " balls to keep playing!";
            Center(_failGo, new Vector2(0.5f, 0f), new Vector2(video ? 130f : 0f, 152f), new Vector2(640f, 172f));
            _failGo.localScale = Vector3.one * (video ? 0.76f : 1f);

            float high = FailHigh, above = high * 0.5f + 700f, below = -high * 0.5f - 320f;
            float hud = Group(_hudRoot).alpha;
            PlaceFail(above, -400f, below);
            _failTouch.blocksRaycasts = false;
            if (!_failPopup.activeSelf) FadeIn(_failPopup, 0.10f);
            BSAudioManager.Instance?.PlayUi("popupOpen");
            for (float t = 0f; t < 0.66f; t += Step())
            {
                // The shot counter gives its corner to the coins.
                Group(_hudRoot).alpha = hud * (1f - Mathf.Clamp01(t / 0.15f));
                PlaceFail(Mathf.LerpUnclamped(above, FailCardY, Land(t / 0.38f, 0.9f)),
                    Mathf.Lerp(-400f, FailPillX, 1f - Mathf.Pow(1f - Mathf.Clamp01((t - 0.24f) / 0.20f), 3f)),
                    Mathf.LerpUnclamped(below, OfferY, Land((t - 0.28f) / 0.36f)));
                yield return null;
            }
            PlaceFail(FailCardY, FailPillX, OfferY);
            Group(_hudRoot).alpha = 0f;
            _failTouch.blocksRaycasts = true;
            _failMove = null;
        }

        void PlaceFail(float card, float pill, float offers)
        {
            _failCard.anchoredPosition = new Vector2(0f, card);
            _failPill.anchoredPosition = new Vector2(pill, -120f);
            _offers.anchoredPosition = new Vector2(0f, offers);
        }

        /// A small hop up, then down and out; `go` gets the height.
        static IEnumerator HopAndFall(Action<float> go, float far)
        {
            const float hop = 46f;
            for (float t = 0f; t < 0.13f; t += Step())
            {
                float k = 1f - t / 0.13f;
                go(hop * (1f - k * k));
                yield return null;
            }
            for (float t = 0f; t < 0.22f; t += Step())
            {
                float k = t / 0.22f;
                go(Mathf.Lerp(hop, -far, k * k));
                yield return null;
            }
            go(-far);
        }

        /// Card and offers fall out below, the coins leave to the left; the shade stays for what comes next.
        IEnumerator FailFalls(Action then)
        {
            _failTouch.blocksRaycasts = false;
            BSAudioManager.Instance?.PlayUi("popupClose");
            float began = Time.unscaledTime;
            yield return HopAndFall(y => PlaceFail(FailCardY + y, Mathf.Lerp(FailPillX, -400f, (Time.unscaledTime - began) / 0.16f), OfferY + y), FailHigh + 500f);
            for (float t = 0f; t < 0.14f; t += Step()) yield return null;
            _failMove = null;
            then();
        }

        /// The first cross: the card stays, the captain comes in and says what will be gone. With nothing to lose he has nothing to say.
        void TurnDownOffer()
        {
            if (_failMove != null || _ballsComing > 0) return;
            if (!_failWarned && (_failDucks.activeSelf || _failBalloon.activeSelf))
            {
                _failWarned = true;
                RunFail(CaptainSpeaks());
                return;
            }
            bool feature = false;
            FeatureLoss(ref feature);
            if (feature && !_failFeatureWarned)
            {
                _failFeatureWarned = true;
                RunFail(FeatureSpeaks());
                return;
            }
            RunFail(FailFalls(GiveUpLevel));
        }

        /// The event's step in the same card: "Are You Sure?", its badge with a red cross, what goes; Continue stays.
        IEnumerator FeatureSpeaks()
        {
            var was = _failLose.gameObject.activeSelf ? _failLose : _failPlus;
            for (float t = 0f; t < 0.08f; t += Step())
            {
                was.localScale = Vector3.one * (1f - t / 0.08f);
                yield return null;
            }
            was.gameObject.SetActive(false);
            was.localScale = Vector3.one;
            DressFeatureLoss();
            _failTitle.text = "Are You Sure?";
            _failFeature.localScale = Vector3.zero;
            _failFeature.gameObject.SetActive(true);
            BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.3f; t += Step())
            {
                _failFeature.localScale = Vector3.one * Mathf.Max(0f, Land(t / 0.26f, 1.4f));
                yield return null;
            }
            _failFeature.localScale = Vector3.one;
            _failMove = null;
        }

        IEnumerator CaptainSpeaks()
        {
            for (float t = 0f; t < 0.08f; t += Step())
            {
                _failPlus.localScale = Vector3.one * (1f - t / 0.08f);
                yield return null;
            }
            _failPlus.gameObject.SetActive(false);
            _failPlus.localScale = Vector3.one;
            _failBubble.localScale = Vector3.zero;
            _failCaptain.localScale = Vector3.zero;
            _failLose.gameObject.SetActive(true);
            BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.62f; t += Step())
            {
                _failCaptain.localScale = Vector3.one * Mathf.Max(0f, Land(t / 0.22f, 1.6f));
                _failBubble.localScale = Vector3.one * Mathf.Max(0f, t < 0.28f ? 0f : Land((t - 0.28f) / 0.30f, 1.4f));
                yield return null;
            }
            _failCaptain.localScale = _failBubble.localScale = Vector3.one;
            _failMove = null;
        }

        // ------------------------------------------------------------------ What is chosen

        void ContinueLevel()
        {
            if (_failMove != null || _ballsComing > 0) return;
            var gm = BSGameManager.Instance;
            if (!gm.Reviewing && gm.Coins < gm.NextContinueCost) { OpenShopOver(); return; }
            gm.ContinueWithCoins();
        }

        void ContinueForVideo()
        {
            if (_failMove != null || _ballsComing > 0) return;
            WatchAd(() => BSGameManager.Instance.ContinueForVideo());
        }

        void GiveUpLevel() => BSGameManager.Instance.GiveUp();

        /// The level's own card drops in over the shade that is there already.
        public void ShowLevelLost(int level, bool life)
        {
            _lostTitle.text = "Level " + level;
            _lostTxt.text = life ? "You lost a life!" : "Give it another go!";
            ShowNow(_lostPopup);
            HideNow(_failPopup);
            RunFail(LostDrops());
        }

        IEnumerator LostDrops()
        {
            var card = (RectTransform)_lostPopup.transform.Find("Panel");
            var g = Group(card.gameObject);
            g.blocksRaycasts = false;
            BSAudioManager.Instance?.PlayUi("popupOpen");
            float from = FailHigh * 0.5f + 700f;
            for (float t = 0f; t < 0.38f; t += Step())
            {
                card.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(from, 0f, Land(t / 0.38f, 0.9f)));
                yield return null;
            }
            card.anchoredPosition = Vector2.zero;
            g.blocksRaycasts = true;
            _failMove = null;
        }

        static void LayLost(params (GameObject go, float w)[] things) => LayLost(716f, 0.59f, things);

        static void LayLost(float room, float high, params (GameObject go, float w)[] things)
        {
            float all = 0f;
            foreach (var (go, w) in things) if (go.activeSelf) all += w;
            float k = Mathf.Min(1f, room / Mathf.Max(1f, all)), x = -all * k / 2f;
            foreach (var (go, w) in things)
            {
                if (!go.activeSelf) continue;
                Center((RectTransform)go.transform, new Vector2(0.5f, high), new Vector2(x + w * k / 2f, 0f), Vector2.zero);
                go.transform.localScale = Vector3.one * k;
                x += w * k;
            }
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
    }
}
