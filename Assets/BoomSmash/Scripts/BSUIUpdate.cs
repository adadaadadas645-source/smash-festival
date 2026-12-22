using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The Update card (BSAppUpdate says when): the seagull captain's picture in the gold-rimmed blue panel, "New Update!" on
    /// the circus plaque, a line or two of words and the shop's green Update button, which opens this game's page in the
    /// phone's own store (the App Store on an iPhone or iPad, Google Play on Android). When the update is only offered, the
    /// red X closes it; when it is required there is no X, the card stays over everything and nothing behind it takes a tap.
    /// It comes on the home page once that has been free a moment, before any event's card opens by itself.
    public partial class BSUIController
    {
        // The panel's picture (update_panel_frame.png, 960 x 1461, sliced: its top with the window keeps its shape, the plain
        // blue under it stretches): its window, cut out so the illustration shows through from behind, in its pixels.
        const float UpdFramePx = 960f, UpdWinL = 100f, UpdWinR = 855f, UpdWinT = 144f, UpdWinB = 660f;
        const float UpdW = 900f, UpdH = 1230f;               // the panel on the card
        const float UpdBannerW = 1060f, UpdBannerAsp = 1500f / 486f, UpdPill = 0.685f; // the plaque, and its blue's middle down it
        const float UpdQuiet = 2f;                           // the home page quiet this long first: after every other card
        const float UpdLongest = 8f;                         // the home page free this long and it comes all the same

        GameObject _update;
        RectTransform _updCard;
        Text _updTitle, _updBody;
        GameObject _updClose;
        float _updWait, _updFreeFor;
        Coroutine _updPop;

        static float UpdBannerH => UpdBannerW / UpdBannerAsp;
        static float UpdAbove => UpdBannerH * UpdPill;           // how far the plaque reaches above the panel's top
        static float UpdSpan => UpdAbove + UpdH;

        void BuildUpdate(Transform root)
        {
            var dim = MakePanel(root, "UpdateCard", null, new Color(0f, 0.02f, 0.08f, 0.78f), false); // takes every tap behind it
            Stretch(dim.rectTransform);
            _update = dim.gameObject;

            var cardGo = new GameObject("Panel", typeof(RectTransform));
            cardGo.transform.SetParent(dim.transform, false);
            _updCard = (RectTransform)cardGo.transform;
            Center(_updCard, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(UpdBannerW, UpdSpan));

            // Everything below is placed from the panel's top edge, which is UpdAbove under the card's top.
            float m = UpdFramePx / UpdW;                         // frame pixels per card unit
            Vector2 FromTop(float x, float down) => new Vector2(x, -UpdAbove - down);
            var top = new Vector2(0.5f, 1f);

            // The picture first, so the panel's gold rim lies over its edges.
            var art = MakeArt(_updCard, "Picture", "Festival/update_illustration", Color.white, false);
            art.raycastTarget = false;
            float wl = UpdWinL / m - UpdW * 0.5f, wr = UpdWinR / m - UpdW * 0.5f, wt = UpdWinT / m, wb = UpdWinB / m;
            const float bleed = 6f;
            Center(art.rectTransform, top, FromTop((wl + wr) * 0.5f, (wt + wb) * 0.5f), new Vector2(wr - wl + 2f * bleed, wb - wt + 2f * bleed));

            var frame = MakePanel(_updCard, "Frame", Fest("update_panel_frame"), Color.white);
            frame.pixelsPerUnitMultiplier = m;                  // the sliced edges at the panel's own scale: the top drawn 1:1
            frame.raycastTarget = true;
            Center(frame.rectTransform, top, FromTop(0f, UpdH * 0.5f), new Vector2(UpdW, UpdH));

            var banner = MakeArt(_updCard, "TitlePlate", "Festival/update_header_banner", Color.white);
            banner.raycastTarget = false;
            Center(banner.rectTransform, top, new Vector2(0f, -UpdBannerH * 0.5f), new Vector2(UpdBannerW, UpdBannerH));
            _updTitle = MakeTxt(banner.transform, "Title", "New Update!", 84, new Color(1f, 0.97f, 0.86f));
            Center(_updTitle.rectTransform, top, new Vector2(0f, -UpdBannerH * UpdPill + 4f), new Vector2(UpdBannerW * 0.6f, UpdBannerH * 0.34f));
            UpdFit(_updTitle, 44);
            UpdShadow(_updTitle);

            _updBody = MakeTxt(_updCard, "Body", "", 52, Color.white);
            Center(_updBody.rectTransform, top, FromTop(0f, wb + 150f), new Vector2(UpdW - 150f, 230f));
            _updBody.lineSpacing = 1.05f;
            UpdFit(_updBody, 32);
            UpdShadow(_updBody);

            // The shop's green button, its word drawn sharp as the shop's prices are.
            var go = MakeBarBtn(_updCard, "Update", "btn_price", "Update", 70, OnUpdateTapped);
            Center(go.GetComponent<RectTransform>(), top, FromTop(0f, UpdH - 222f), new Vector2(560f, 166f));
            SharpLabel(go.GetComponentInChildren<Text>(), new Vector2(480f, 124f), Vector2.zero);

            var close = MakeArtBtn(_updCard, "Close", "btn_close", CloseUpdate);
            Center(close.GetComponent<RectTransform>(), top, new Vector2(UpdW * 0.5f + 8f, -UpdAbove + 4f), new Vector2(118f, 118f));
            _updClose = close.gameObject;

            var lilita = Resources.Load<Font>("Fonts/LilitaOne");     // the cards' round face, where the build has it
            if (lilita != null)
                foreach (var t in _update.GetComponentsInChildren<Text>(true)) { t.font = lilita; t.fontStyle = FontStyle.Normal; }
            _update.SetActive(false);
        }

        static void UpdFit(Text t, int min)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(min, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
        }

        static void UpdShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.02f, 0.05f, 0.18f, 0.8f);
            s.effectDistance = new Vector2(0f, -5f);
        }

        /// The card, its plaque included, fits between the screen's safe edges on any phone or tablet, in the middle of them.
        void FitUpdate()
        {
            if (_updCard == null || _canvasRt == null) return;
            float h = _canvasRt.rect.height, w = _canvasRt.rect.width;
            float above = 0f, below = 0f;
            if (Screen.height > 0)
            {
                var safe = Screen.safeArea;
                above = Mathf.Max(0f, (Screen.height - safe.yMax) / Screen.height * h);
                below = Mathf.Max(0f, safe.yMin / Screen.height * h);
            }
            float fit = Mathf.Min(1f, Mathf.Min((h - above - below - 60f) / UpdSpan, (w - 16f) / UpdBannerW));
            _updRest = fit;
            _updCard.anchoredPosition = new Vector2(0f, (below - above) * 0.5f);
        }

        float _updRest = 1f;

        /// Opens the card when it is due and the home page has been free a moment; keeps a required one on top.
        void TickUpdate()
        {
            if (_update == null) return;
            if (_update.activeSelf)
            {
                // A required one: nothing that opens later lies over it (the clear wall for shows aside).
                if (BSAppUpdate.Current != BSAppUpdate.Need.Forced) return;
                var parent = _update.transform.parent;
                for (int i = _update.transform.GetSiblingIndex() + 1; i < parent.childCount; i++)
                {
                    var above = parent.GetChild(i).gameObject;
                    if (above.activeSelf && above != _showWall) { _update.transform.SetAsLastSibling(); break; }
                }
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool free = BSAppUpdate.Due && HomeIsFree() && (_showWall == null || !_showWall.activeSelf);
            _updFreeFor = free ? _updFreeFor + dt : 0f;
            _updWait = free && HomeQuiet() ? _updWait + dt : 0f;
            // Last in the home page's line: only once nothing else is on its way. Should something never let go, a page
            // left free this long has had every other card already (they open within a second or two).
            if (_updWait < UpdQuiet && _updFreeFor < UpdLongest) return;
            _updWait = _updFreeFor = 0f;
            OpenUpdate();
        }

        /// Nothing on the home page is moving or about to open by itself: no coins flying into the counter, no ducks, climbs or
        /// "+1" going into a badge, no race result, prize, loss, balloon, Jump Race card (its stage unlock included) or ad
        /// waiting its turn. The update card never cuts into any of them; it comes after all of them.
        bool HomeQuiet()
        {
            if (_holdOn || _cupRising || _balComing || _balBadgeWaits || _balPrizing || _raceNext || _prizeDemo || DemoPrizesAsked) return false;
            if (_balRun != null || BalloonShowing() || _claimFor > 0f || (_claimWall != null && _claimWall.activeSelf)) return false;
            if (BSBackend.RaceEnded != null || BSBackend.NextPrize != null || BSDuckRace.LostFrom > 0 || BSBalloon.FallWaits) return false;
            if (_coinsFlying > 0 && Time.unscaledTime - _coinsSince < 6f) return false;
            if (BSAdNetwork.Busy) return false;
            bool waits = false;
            FeatureWaits(ref waits);
            return !waits;
        }

        void OpenUpdate()
        {
            bool forced = BSAppUpdate.Current == BSAppUpdate.Need.Forced;
            _updTitle.text = forced ? "Update Required!" : "New Update!";
            _updBody.text = forced
                ? "A new version of the game is here!\nUpdate now to keep playing."
                : "New events and levels are here!\nUpdate the game and enjoy\nthe latest version!";
            _updClose.SetActive(!forced);
            BSAppUpdate.Shown();
            BSPerf.Log("UPDATE card shown: " + (forced ? "required" : "offered"));
            FitUpdate();
            FadeIn(_update, ShadeIn);
            _update.transform.SetAsLastSibling();
            if (_updPop != null) StopCoroutine(_updPop);
            _updPop = StartCoroutine(PopUpdate());
        }

        /// The panel comes in with a firm pop and a light knock in the hand, as the event cards do.
        IEnumerator PopUpdate()
        {
            BSAudioManager.Instance?.PlayUi("popupOpen");
            BSAudioManager.Instance?.Knock(0.3f);
            var g = Group(_updCard.gameObject);
            for (float t = 0f; t < 0.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                g.alpha = Mathf.Min(1f, t / 0.08f);
                _updCard.localScale = Vector3.one * _updRest * (0.55f + 0.45f * Popped(t));
                yield return null;
            }
            g.alpha = 1f;
            _updCard.localScale = Vector3.one * _updRest;
            _updPop = null;
        }

        void OnUpdateTapped()
        {
            BSAppUpdate.OpenStore();
            // A required one stays: coming back without the new version, the card is still there.
            if (BSAppUpdate.Current != BSAppUpdate.Need.Forced) CloseUpdate();
        }

        void CloseUpdate()
        {
            if (BSAppUpdate.Current == BSAppUpdate.Need.Forced) return;
            CloseCard(_update);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// For a test (BoomSmash > Update Card): opens the card at once, as the server's answer would.
        public void TestUpdate()
        {
            if (_update == null) return;
            if (_update.activeSelf) HideNow(_update);
            OpenUpdate();
        }
#endif
    }
}
