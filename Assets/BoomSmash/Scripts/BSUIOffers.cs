using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The packs under "Continue?", side by side: a finger slides them either way, and left alone they take turns.
    public partial class BSUIController
    {
        const float OfferTurn = 4f, OfferY = -520f;

        RectTransform _offers;
        readonly List<RectTransform> _offerCards = new List<RectTransform>();
        readonly List<Image> _offerDots = new List<Image>();
        int _offerShown;
        float _offerAt, _offerWait; // where the row stands, in cards, and how long until the next one's turn
        bool _offerHeld;

        void BuildOffers(Transform root)
        {
            var strip = MakePanel(root, "Offers", null, Color.clear, false);
            _offers = strip.rectTransform;
            _offers.anchorMin = new Vector2(0f, 0.5f);
            _offers.anchorMax = new Vector2(1f, 0.5f);
            _offers.sizeDelta = new Vector2(0f, 560f);
            _offers.anchoredPosition = new Vector2(0f, OfferY);
            var swipe = strip.gameObject.AddComponent<BSSwipe>();
            swipe.Moved = dx =>
            {
                _offerHeld = true;
                PlaceOffers(Mathf.Clamp(_offerShown - dx / OfferStep, -0.25f, _offerCards.Count - 0.75f));
            };
            swipe.Ended = (dx, speed) =>
            {
                _offerHeld = false;
                _offerWait = OfferTurn * 2f;
                if (dx < -OfferStep * 0.18f || speed < -900f) _offerShown++;
                else if (dx > OfferStep * 0.18f || speed > 900f) _offerShown--;
                _offerShown = Mathf.Clamp(_offerShown, 0, _offerCards.Count - 1);
            };
        }

        float OfferStep => Mathf.Max(1080f, _offers.rect.width);

        /// Those whose powers the player has all opened.
        void FillOffers()
        {
            for (int i = _offers.childCount - 1; i >= 0; i--)
            {
                var old = _offers.GetChild(i).gameObject;
                old.SetActive(false);
                old.transform.SetParent(null, false);
                Destroy(old);
            }
            _offerCards.Clear();
            _offerDots.Clear();
            var shown = OffersInTurn(out var pick);
            foreach (var pack in shown)
            {
                AddPack(_offers, 0f, pack);
                var card = (RectTransform)_offers.GetChild(_offers.childCount - 1);
                Center(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(930f, 482f));
                _offerCards.Add(card);
            }
            for (int i = 0; i < _offerCards.Count && _offerCards.Count > 1; i++)
            {
                var dot = MakePanel(_offers, "Dot", _circleSprite, Color.white, false);
                dot.raycastTarget = false;
                Center(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - (_offerCards.Count - 1) * 0.5f) * 40f, -272f), new Vector2(22f, 22f));
                _offerDots.Add(dot);
            }
            foreach (var b in _offers.GetComponentsInChildren<Button>())
                if (b.GetComponent<BSPress>() == null) b.gameObject.AddComponent<BSPress>();
            _offerShown = 0;
            _offerWait = OfferTurn;
            _offerHeld = false;
            PlaceOffers(0f);
        }

        /// Those on show, the one that fits what is left on the table first, then the rest from the cheapest up. What fits: a few
        /// pieces left (3 or fewer) the Magic Wand clears; up to 8 the Giant Ball breaks; up to 15 Unlimited Balls; more than that
        /// the rockets' Comeback Offer. When that one is not opened yet, the nearest that is; with none, the cheapest.
        List<BSStore.Pack> OffersInTurn(out BSStore.Pack pick)
        {
            var list = new List<BSStore.Pack>();
            foreach (var p in BSStore.Offers) if (p.OnShow) list.Add(p);
            pick = null;
            // Our server may name the offer to show first, for everyone or for this player (BSEconomy.ContinueFirst).
            var first = BSEconomy.ContinueFirst.Length > 0 ? list.Find(p => p.Id == BSEconomy.ContinueFirst) : null;
            if (!BSAds.Set.failPick || list.Count == 0) return First(list, first, ref pick);

            decimal Price(BSStore.Pack p) => BSStore.Amount(p, out var a, out _) ? a : decimal.MaxValue;
            list.Sort((a, b) => Price(a).CompareTo(Price(b)));

            var gm = BSGameManager.Instance;
            int left = gm != null ? Mathf.Max(0, gm.TotalObjects - gm.ClearedObjects) : 0;
            string[] wants = left <= 3 ? new[] { "offer_wand", "offer_giant", "offer_coins" }
                : left <= 8 ? new[] { "offer_giant", "offer_wand", "offer_unlimited", "offer_coins" }
                : left <= 15 ? new[] { "offer_unlimited", "offer_giant", "pack_comeback", "offer_coins" }
                : new[] { "pack_comeback", "offer_unlimited", "offer_giant", "offer_coins" };
            foreach (var id in wants)
            {
                pick = list.Find(p => p.Id == id);
                if (pick != null) break;
            }
            if (pick == null) pick = list[0];
            if (first != null) pick = first;
            list.Remove(pick);
            list.Insert(0, pick);
            BSPerf.Log($"OFFERS {left} pieces left: {pick.Id} first{(first != null ? " (our server's)" : "")}");
            return list;
        }

        static List<BSStore.Pack> First(List<BSStore.Pack> list, BSStore.Pack first, ref BSStore.Pack pick)
        {
            if (first == null) return list;
            pick = first;
            list.Remove(first);
            list.Insert(0, first);
            return list;
        }

        void PlaceOffers(float at)
        {
            _offerAt = at;
            for (int i = 0; i < _offerCards.Count; i++)
            {
                _offerCards[i].anchoredPosition = new Vector2((i - at) * OfferStep, 0f);
                // What is off the screen is not drawn.
                bool near = Mathf.Abs(i - at) < 0.99f;
                if (_offerCards[i].gameObject.activeSelf != near) _offerCards[i].gameObject.SetActive(near);
            }
            for (int i = 0; i < _offerDots.Count; i++)
            {
                float k = 1f - Mathf.Clamp01(Mathf.Abs(i - at));
                _offerDots[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(0.4f, 1f, k));
                _offerDots[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.15f, k);
            }
        }

        void TickOffers()
        {
            if (_failPopup == null || !_failPopup.activeSelf || _offerHeld || _coinsOnWay > 0 || _offerCards.Count < 2) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (Mathf.Abs(_offerAt - _offerShown) > 0.0005f)
            {
                PlaceOffers(Mathf.MoveTowards(Mathf.Lerp(_offerAt, _offerShown, 1f - Mathf.Exp(-11f * dt)), _offerShown, dt * 0.1f));
                return;
            }
            _offerWait -= dt;
            if (_offerWait > 0f || _giftLayer.activeSelf) return;
            _offerWait = OfferTurn;
            _offerShown = (_offerShown + 1) % _offerCards.Count;
        }
    }

    /// A sideways drag: how far it has gone, then how far and how fast at its end. A drag is never a tap, so it buys nothing.
    public class BSSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public System.Action<float> Moved;
        public System.Action<float, float> Ended;
        float _dx, _scale = 1f, _speed;

        public void OnBeginDrag(PointerEventData e)
        {
            _dx = _speed = 0f;
            var canvas = GetComponentInParent<Canvas>();
            _scale = canvas != null ? Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor) : 1f;
        }

        public void OnDrag(PointerEventData e)
        {
            float d = e.delta.x / _scale;
            _dx += d;
            if (Time.unscaledDeltaTime > 0f) _speed = Mathf.Lerp(_speed, d / Time.unscaledDeltaTime, 0.5f);
            Moved?.Invoke(_dx);
        }

        public void OnEndDrag(PointerEventData e) => Ended?.Invoke(_dx, _speed);
    }
}
