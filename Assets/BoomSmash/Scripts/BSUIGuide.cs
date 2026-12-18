using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BoomSmash
{
    /// "How it works", as Royal Smash shows it: no card, the screen goes dark and the steps come one after another, left and
    /// right in turn, a golden arrow growing from each to the next. A tap brings the next step at once; once all are there, it closes.
    public partial class BSUIController
    {
        class Tap : MonoBehaviour, IPointerClickHandler
        {
            public bool Tapped;
            public void OnPointerClick(PointerEventData e) => Tapped = true;
        }

        const float GuideStepSeconds = 1.4f;
        Coroutine _guideRun;

        GameObject MakeGuide(Transform root, string name, string title, params (string art, string text)[] steps)
        {
            var shade = MakePanel(root, name, null, new Color(0.01f, 0.02f, 0.07f, 0.975f), false);
            Stretch(shade.rectTransform, -4f, -4f, -4f, -4f);
            shade.gameObject.AddComponent<Tap>();
            var plate = MakeArt(shade.transform, "Title", "Festival/ui_popup_title", Color.white);
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(700f, 202f));
            var t = MakeTxt(plate.transform, "Text", title, 60, Color.white);
            Fit(t, 60);
            Stretch(t.rectTransform, 86f, 14f, 86f, 0f);

            for (int i = 0; i < steps.Length; i++)
            {
                var pic = MakeArt(shade.transform, "Step" + i, "Festival/" + steps[i].art, Color.white);
                pic.raycastTarget = false;
                var txt = MakeTxt(shade.transform, "Text" + i, steps[i].text, 46, Color.white);
                Fit(txt, 46); // three lines on a narrow phone
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (i == steps.Length - 1) continue;
                var arrow = MakeArt(shade.transform, "Arrow" + i, "Festival/info_arrow", Color.white);
                arrow.raycastTarget = false;
            }
            var hint = MakeTxt(shade.transform, "Hint", "Tap to continue", 42, Color.white);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(800f, 60f));
            shade.gameObject.SetActive(false);
            return shade.gameObject;
        }

        /// A light card under the steps for what the player has to look out for; it comes after the last of them.
        void GuideWarning(GameObject guide, string art, string text)
        {
            var card = MakePanel(guide.transform, "Warning", Fest("ui_offer_panel"), Color.white);
            card.raycastTarget = false;
            Place(card.rectTransform, new Vector2(0.5f, 0f), new Vector2(34f, 190f), new Vector2(790f, 176f));
            var pic = MakeArt(card.transform, "Art", "Festival/" + art, Color.white);
            pic.raycastTarget = false;
            Center(pic.rectTransform, new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(238f, 195f));
            var txt = MakeTxt(card.transform, "Txt", text, 46, Navy, TextAnchor.MiddleLeft, false);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(txt.rectTransform, 176f, 14f, 30f, 14f);
        }

        /// The first time a page is opened by the player it explains itself, before anything on it is looked at.
        void FirstGuide(GameObject guide)
        {
            string key = "bs_seen_" + guide.name;
            if (PlayerPrefs.GetInt(key, 0) == 1) return;
            PlayerPrefs.SetInt(key, 1);
            OpenGuide(guide);
            ShowNow(guide);
        }

        void OpenGuide(GameObject guide)
        {
            var shade = guide.transform;
            // Laid out for the screen's real size.
            var full = _canvasRt.rect;
            const float top = 372f;
            int n = 0;
            while (shade.Find("Step" + n) != null) n++;
            var warning = shade.Find("Warning");
            if (warning != null) Group(warning.gameObject).alpha = 0f;
            float step = Mathf.Min((full.height - top - (warning != null ? 400f : 210f)) / n, 540f), s = Mathf.Min(step * 0.64f, 330f);
            for (int i = 0; i < n; i++)
            {
                bool left = i % 2 == 0;
                float cx = full.width * (left ? -0.2f : 0.2f), y = -top - i * step;
                var upper = new Vector2(0.5f, 1f);
                var pic = (RectTransform)shade.Find("Step" + i);
                Center(pic, upper, new Vector2(cx, y - s / 2f), new Vector2(s, s));
                pic.localScale = Vector3.zero;
                var txt = shade.Find("Text" + i).GetComponent<Text>();
                Center(txt.rectTransform, upper, new Vector2(cx, y - s - 64f), new Vector2(full.width * 0.56f, 118f));
                Group(txt.gameObject).alpha = 0f;
                var arrow = (RectTransform)shade.Find("Arrow" + i);
                if (arrow == null) continue;
                // Drawn pointing down to the right: from a left step to the next; mirrored, from a right one back.
                Center(arrow, upper, new Vector2(cx + (left ? 1f : -1f) * (s / 2f + 120f), y - s * 0.72f), new Vector2(176f, 154f));
                arrow.localScale = Vector3.zero;
            }
            Group(shade.Find("Hint").gameObject).alpha = 0f;
            shade.GetComponent<Tap>().Tapped = false;
            FadeIn(guide, ShadeIn);
            if (_guideRun != null) StopCoroutine(_guideRun);
            _guideRun = StartCoroutine(GuideRun(guide, n));
        }

        IEnumerator GuideRun(GameObject guide, int n)
        {
            var tap = guide.GetComponent<Tap>();
            var shade = guide.transform;
            yield return new WaitForSecondsRealtime(0.25f);
            for (int i = 0; i < n; i++)
            {
                tap.Tapped = false;
                StartCoroutine(GuideStep(shade, i));
                for (float t = 0f; t < GuideStepSeconds && !tap.Tapped; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) yield return null;
            }
            var warning = shade.Find("Warning");
            if (warning != null)
            {
                BSAudioManager.Instance?.PlayUi("popupOpen");
                var seen = Group(warning.gameObject);
                for (float t = 0f; t < 0.5f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    seen.alpha = Mathf.Clamp01(t / 0.15f);
                    warning.localScale = Vector3.one * (1f - 0.3f * Mathf.Exp(-9f * t) * Mathf.Cos(15f * t));
                    yield return null;
                }
                seen.alpha = 1f;
                warning.localScale = Vector3.one;
            }
            tap.Tapped = false;
            var hint = Group(shade.Find("Hint").gameObject);
            for (float t = 0f; !tap.Tapped; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                if (!guide.activeSelf) yield break;
                hint.alpha = t < 0.5f ? t * 2f : 0.725f + 0.275f * Mathf.Cos((t - 0.5f) * 5f);
                yield return null;
            }
            BSAudioManager.Instance?.PlayUi("popupClose");
            CloseCard(guide);
        }

        /// The picture springs in, its words rise under it, then the arrow grows toward the next one.
        IEnumerator GuideStep(Transform shade, int i)
        {
            BSAudioManager.Instance?.PlayUi("popupOpen");
            var pic = shade.Find("Step" + i);
            var txt = (RectTransform)shade.Find("Text" + i);
            var arrow = shade.Find("Arrow" + i);
            var words = Group(txt.gameObject);
            Vector2 rest = txt.anchoredPosition;
            bool whoosh = false;
            for (float t = 0f; t < 1.15f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                pic.localScale = Vector3.one * (1f - Mathf.Exp(-7f * t) * Mathf.Cos(13f * t));
                float w = Mathf.Clamp01((t - 0.14f) / 0.26f);
                words.alpha = w;
                txt.anchoredPosition = rest - new Vector2(0f, (1f - w) * 32f);
                if (arrow != null && t > 0.7f)
                {
                    if (!whoosh) { whoosh = true; BSAudioManager.Instance?.PlayUi("whoosh"); }
                    float k = Mathf.Clamp01((t - 0.7f) / 0.38f) - 1f;
                    float a = 1f + k * k * (2.6f * k + 1.6f);
                    arrow.localScale = new Vector3(i % 2 == 0 ? a : -a, a, 1f);
                }
                yield return null;
            }
            pic.localScale = Vector3.one;
            words.alpha = 1f;
            txt.anchoredPosition = rest;
            if (arrow != null) arrow.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, 1f, 1f);
        }
    }
}
