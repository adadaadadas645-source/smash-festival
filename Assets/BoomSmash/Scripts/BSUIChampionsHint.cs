using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Once, the Leaderboard's "Champions" button is shown to the player (the owner's wish, Dec 26 2026): at a quiet moment
    /// on the home page after a level won (no coins flying, no balloon climbing, no card, no ad; never on the same win as the
    /// rating prompt), the Leaderboard opens on the Month list, everything but the button goes dark, the button glows and
    /// breathes, and a line says what it is. A tap on it opens the champions; a tap anywhere else closes the hint.
    public partial class BSUIController
    {
        const string ChampionsHintKey = "bs_hint_champions";
        /// Not before this level: by then the Month list means something to the player.
        const int ChampionsHintFrom = 20;
        GameObject _champHint;
        bool _champHintOn;

        public static bool ChampionsHintDue(int level) => level >= ChampionsHintFrom && PlayerPrefs.GetInt(ChampionsHintKey, 0) == 0;

        public IEnumerator ChampionsHintWhenCalm(BSGameManager gm)
        {
            if (!ChampionsHintDue(gm.CurrentLevel) || BSAds.JustShown) yield break;
            yield return new WaitForSecondsRealtime(2.5f);
            float began = Time.realtimeSinceStartup, still = 0f;
            while (Time.realtimeSinceStartup - began < 45f)
            {
                if (gm == null || gm.State != BSGameState.Menu) yield break;
                still = FreeForReview ? still + Time.unscaledDeltaTime : 0f;
                if (still >= 2.5f) break;
                yield return null;
            }
            if (still < 2.5f) yield break;
            PlayerPrefs.SetInt(ChampionsHintKey, 1);
            PlayerPrefs.Save();
            BSPerf.Log("HINT champions shown");

            SelectTab(2);
            ShowRank(2, false);
            for (float t = 0f; t < TabFade + 0.35f; t += Time.unscaledDeltaTime) yield return null;
            // The page explains itself the first time it opens: the hint waits for that card to close.
            for (float t = 0f; _rankInfo != null && _rankInfo.activeSelf && t < 60f; t += Time.unscaledDeltaTime) yield return null;
            if (_tab != 2 || _rankPast == null || !_rankPast.activeInHierarchy || (_rankInfo != null && _rankInfo.activeSelf)) yield break;
            yield return ChampionsHint();
        }

        IEnumerator ChampionsHint()
        {
            var button = (RectTransform)_rankPast.transform;
            var root = _canvasRt;
            int baseOrder = root.GetComponentInParent<Canvas>().rootCanvas.sortingOrder;

            // The dark over everything, on its own layer above the page.
            _champHint = new GameObject("ChampionsHint", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            _champHint.transform.SetParent(root, false);
            var layer = _champHint.GetComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = baseOrder + 40;
            var hintRt = (RectTransform)_champHint.transform;
            Stretch(hintRt);
            var group = _champHint.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var dark = new GameObject("Dark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            dark.transform.SetParent(hintRt, false);
            Stretch(dark.rectTransform);
            dark.color = new Color(0f, 0f, 0f, 0.72f);
            dark.gameObject.AddComponent<Button>().onClick.AddListener(() => EndChampionsHint(false));

            // A glow behind the button, in the dark's layer, where the button stands.
            var glow = MakeArt(hintRt, "Glow", "Festival/fx_coin_glow", new Color(1f, 0.86f, 0.35f, 0.9f), false);
            glow.raycastTarget = false;
            Vector3 world = button.TransformPoint(button.rect.center);
            Vector2 at = hintRt.InverseTransformPoint(world);
            glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            glow.rectTransform.anchoredPosition = at;
            glow.rectTransform.sizeDelta = button.rect.size * new Vector2(1.7f, 2.6f);

            // The button itself above the dark, still its own button: a tap opens the champions.
            var lift = button.gameObject.AddComponent<Canvas>();
            lift.overrideSorting = true;
            lift.sortingOrder = baseOrder + 41;
            var hits = button.gameObject.AddComponent<GraphicRaycaster>();
            var btn = button.GetComponent<Button>();
            UnityEngine.Events.UnityAction open = () => EndChampionsHint(true);
            btn?.onClick.AddListener(open);

            // The line under it, and a hand pointing up at it.
            var say = MakeTxt(hintRt, "Say", "See the Monthly Champions here!\nWho were the best of each month?", 46, Color.white);
            say.horizontalOverflow = HorizontalWrapMode.Wrap;
            say.raycastTarget = false;
            say.rectTransform.anchorMin = say.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            say.rectTransform.sizeDelta = new Vector2(900f, 150f);
            float sayX = Mathf.Clamp(at.x, -hintRt.rect.width / 2f + 470f, hintRt.rect.width / 2f - 470f);
            say.rectTransform.anchoredPosition = new Vector2(sayX, at.y - button.rect.height / 2f - 280f);
            // The hand of the very first shot (BSUIFirstShot): its fingertip just under the button.
            var arrow = MakeArt(hintRt, "Hand", "Festival/icon_hand", Color.white);
            arrow.raycastTarget = false;
            arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.sizeDelta = new Vector2(150f, 172f);
            arrow.rectTransform.pivot = new Vector2(0.24f, 0.95f);
            Vector2 arrowAt = new Vector2(at.x, at.y - button.rect.height / 2f - 6f);

            _champHintOn = true;
            BSAudioManager.Instance?.PlayUi("popupOpen");
            Vector3 size = button.localScale;
            float t0 = Time.unscaledTime;
            while (_champHintOn && _tab == 2 && _champHint != null)
            {
                float t = Time.unscaledTime - t0;
                group.alpha = Mathf.Clamp01(t / 0.3f);
                float beat = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
                button.localScale = size * (1f + 0.07f * beat);
                glow.color = new Color(1f, 0.86f, 0.35f, 0.55f + 0.4f * beat);
                glow.rectTransform.localScale = Vector3.one * (0.92f + 0.16f * beat);
                arrow.rectTransform.anchoredPosition = arrowAt + new Vector2(0f, -14f * beat);
                yield return null;
            }

            // Everything back as it was.
            if (button != null) button.localScale = size;
            // The button's extra listener stays: it does nothing once the hint is over (EndChampionsHint).
            if (hits != null) Destroy(hits);
            if (lift != null) Destroy(lift);
            if (_champHint != null)
            {
                for (float t = 0f; t < 0.2f && group != null; t += Time.unscaledDeltaTime)
                {
                    group.alpha = 1f - t / 0.2f;
                    yield return null;
                }
                Destroy(_champHint);
                _champHint = null;
            }
        }

        void EndChampionsHint(bool open)
        {
            if (!_champHintOn) return;
            _champHintOn = false;
            BSPerf.Log("HINT champions " + (open ? "opened" : "closed"));
            // The button's own tap already turns to the champions; a tap on the dark only closes the hint.
        }
    }
}
