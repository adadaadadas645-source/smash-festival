using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// What else was in a bundle bought on the home page, one thing after another once its coins are in the counter: each is
    /// shown big in the middle, as a power is in a level. The unlimited lives go up into the heart; a power comes slowly down
    /// to the level button, strikes it hard at the end and goes in, and the button gives way and shakes.
    public partial class BSUIController
    {
        const float GoodsShow = 1.05f, GoodsFall = 0.85f, GoodsRise = 0.55f;

        GameObject _flightWall;
        bool _goodsOut;

        /// From the moment something is bought until its coins and all else in it have landed, nothing on the screen can be
        /// tapped: a clear sheet over everything takes the taps and does nothing with them. It goes by itself with the last.
        void TickFlightWall()
        {
            bool flying = _coinsOnWay > 0 || _goodsOut || _giftLayer.activeSelf;
            if (_flightWall == null)
            {
                if (!flying) return;
                var wall = MakePanel(_giftLayer.transform.parent, "FlightWall", null, Color.clear, false);
                Stretch(wall.rectTransform);
                _flightWall = wall.gameObject;
            }
            else if (_flightWall.activeSelf != flying) _flightWall.SetActive(flying);
            if (flying) _flightWall.transform.SetAsLastSibling();
        }

        /// The home page is what the player looks at (not the shop, not a level).
        bool OnHome => _menuRoot.activeInHierarchy && _tab == 1 && !_shopOver && !_shopPopup.activeInHierarchy && !_failPopup.activeSelf;

        IEnumerator GoodsRun(BSStore.Pack pack)
        {
            var things = new List<(string icon, string label, bool life)>();
            if (pack.LifeMinutes > 0) things.Add(("icon_heart_infinite", pack.LifeMinutes / 60 + "h", true));
            foreach (BSPower p in System.Enum.GetValues(typeof(BSPower)))
                if (pack.Of(p) > 0) things.Add((BSPowers.Of(p).Icon, "x" + pack.Of(p), false));
            if (things.Count == 0) yield break;

            _goodsOut = true;
            while (_giftLayer.activeSelf) yield return null;
            var dim = _giftLayer.GetComponent<Image>();
            var dark = dim.color;
            var icon = _giftIcon.GetComponent<Image>();
            ShowNow(_giftLayer);
            foreach (var (art, label, life) in things)
            {
                icon.sprite = Fest(art);
                icon.color = Color.white;
                _giftTxt.text = label;
                _giftIcon.anchoredPosition = Vector2.zero;
                _giftIcon.localRotation = Quaternion.identity;
                BSAudioManager.Instance?.PlayUi("unlock");
                for (float t = 0f; t < GoodsShow; t += Step())
                {
                    float k = 1f - Mathf.Exp(-9f * t) * Mathf.Cos(12f * t);
                    _giftIcon.localScale = _giftTxt.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, k);
                    _giftGlow.localScale = Vector3.one * Mathf.Clamp01(t / 0.3f);
                    _giftGlow.localRotation = Quaternion.Euler(0f, 0f, t * 34f);
                    dim.color = new Color(dark.r, dark.g, dark.b, dark.a * Mathf.Clamp01(t / 0.18f));
                    yield return null;
                }

                var goal = life ? _menuLivesHeart.rectTransform : _menuPlay;
                Vector3 from = _giftIcon.position, to = goal.TransformPoint(goal.rect.center);
                // Up a little first, as an arm is drawn back before the blow.
                Vector3 back = from + (life ? Vector3.zero : (from - to) * 0.12f);
                float time = life ? GoodsRise : GoodsFall, small = life ? 0.28f : 0.42f;
                BSAudioManager.Instance?.PlayUi("whoosh");
                for (float t = 0f; t < time; t += Step())
                {
                    float k = t / time;
                    if (life)
                    {
                        float e = k * k;
                        _giftIcon.position = Vector3.Lerp(from, to, e);
                        _giftIcon.localScale = Vector3.one * Mathf.Lerp(1f, small, e);
                    }
                    else
                    {
                        // Slow for most of the way, all its speed in the last of it.
                        float draw = Mathf.Clamp01(k / 0.3f), fall = Mathf.Clamp01((k - 0.3f) / 0.7f);
                        draw = draw * draw * (3f - 2f * draw);
                        fall = Mathf.Pow(fall, 2.8f);
                        _giftIcon.position = Vector3.Lerp(Vector3.Lerp(from, back, draw), to, fall);
                        _giftIcon.localScale = Vector3.one * Mathf.Lerp(1f + 0.1f * draw, small, fall);
                    }
                    float gone = Mathf.Clamp01(k / 0.45f);
                    _giftGlow.localScale = Vector3.one * (1f - gone);
                    _giftTxt.rectTransform.localScale = Vector3.one * (1f - gone);
                    dim.color = new Color(dark.r, dark.g, dark.b, dark.a * (1f - gone)); // what it goes into is seen
                    yield return null;
                }
                icon.color = Color.clear; // it is in
                if (life)
                {
                    BSAudioManager.Instance?.PlayUi("coins");
                    yield return Jump(goal, 0.3f, 0.35f);
                }
                else yield return StruckButton(goal);
            }
            icon.color = Color.white;
            dim.color = dark;
            HideNow(_giftLayer);
            _goodsOut = false;
        }

        /// The level button struck from above: pressed flat at once, then it springs back and rocks until it is still.
        IEnumerator StruckButton(RectTransform button)
        {
            BSAudioManager.Instance?.PlayUi("hammerHit");
            BSAudioManager.Instance?.Knock(0.9f);
            const float time = 0.55f;
            for (float t = 0f; t < time; t += Step())
            {
                float left = Mathf.Exp(-6.5f * t), swing = Mathf.Cos(26f * t) * left;
                button.localScale = new Vector3(1f + 0.09f * swing, 1f - 0.17f * swing, 1f);
                button.localRotation = Quaternion.Euler(0f, 0f, 2.6f * Mathf.Sin(30f * t) * left);
                yield return null;
            }
            button.localScale = Vector3.one;
            button.localRotation = Quaternion.identity;
        }
    }
}
