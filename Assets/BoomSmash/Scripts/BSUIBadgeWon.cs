using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// What a level won brought to an event's home badge, shown as the Duck Race shows its ducks: the event's own icon pops out
    /// beside the badge with its "+1", flies into it, the badge punches out hard and lands with a knock, sparks burst round it,
    /// and the phone gives a light tap as the icon comes and a light knock as the badge lands.
    public partial class BSUIController
    {
        /// <paramref name="icon"/> is the picture under UI/Festival; <paramref name="fallback"/> stands in until it is added.
        IEnumerator BadgeWon(RectTransform badge, string icon, string fallback, string text)
        {
            if (badge == null) yield break;
            var mid = new Vector2(0.5f, 0.5f);
            Vector2 rest = new Vector2(200f, 30f), into = new Vector2(0f, 24f);
            var all = new GameObject("Won", typeof(RectTransform)).GetComponent<RectTransform>();
            all.SetParent(badge, false);
            Center(all, mid, Vector2.zero, Vector2.zero);
            Group(all.gameObject).blocksRaycasts = false;
            string art = Fest(icon) != null ? icon : fallback;
            var pic = MakeArt(all, "Icon", "Festival/" + art, Color.white);
            pic.raycastTarget = false;
            var it = pic.rectTransform;
            Center(it, mid, rest, new Vector2(150f, 150f));
            var n = MakeTxt(all, "N", text, 84, Color.white, TextAnchor.MiddleLeft);
            n.rectTransform.pivot = new Vector2(0f, 0.5f);
            Center(n.rectTransform, mid, rest + new Vector2(82f, 0f), new Vector2(260f, 110f));
            n.rectTransform.anchoredPosition = rest + new Vector2(82f, 0f);
            var words = Group(n.gameObject);
            BSAudioManager.Instance?.PlayUi("popupOpen");
            BSAudioManager.Instance?.Tick();

            // The icon pops out with a bounce and stays a moment.
            for (float t = 0f; t < 0.75f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float pop = Mathf.Clamp01(t / 0.25f);
                it.localScale = Vector3.one * (pop * (1f + 0.3f * Mathf.Sin(pop * Mathf.PI)));
                n.rectTransform.localScale = it.localScale;
                yield return null;
            }

            // It goes in; its number fades behind it.
            BSAudioManager.Instance?.PlayUi("whoosh");
            for (float t = 0f; t < 0.42f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.42f, go = k * k;
                it.anchoredPosition = Vector2.Lerp(rest, into, go) + new Vector2(0f, Mathf.Sin(go * Mathf.PI) * 46f);
                it.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, go);
                words.alpha = 1f - k;
                n.rectTransform.anchoredPosition = rest + new Vector2(82f - 60f * go, 0f);
                yield return null;
            }
            it.gameObject.SetActive(false);
            n.gameObject.SetActive(false);

            // The badge punches out hard and comes down with a knock, the sparks bursting round it.
            const int Sparks = 12;
            var sparks = new RectTransform[Sparks];
            for (int i = 0; i < Sparks; i++)
            {
                var s = MakeArt(all, "Spark", "Festival/icon_score_star", Color.white);
                s.raycastTarget = false;
                sparks[i] = s.rectTransform;
                Center(sparks[i], mid, into, Vector2.one * (i % 2 == 0 ? 44f : 30f));
            }
            for (float t = 0f; t < 0.12f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.12f;
                badge.localScale = Vector3.one * (1f + 0.32f * (1f - (1f - k) * (1f - k)));
                yield return null;
            }
            BSAudioManager.Instance?.PlayUi("coins");
            BSAudioManager.Instance?.Knock(0.3f);
            var burst = Group(all.gameObject);
            for (float t = 0f; t < 0.5f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.5f, far = 1f - (1f - k) * (1f - k);
                for (int i = 0; i < Sparks; i++)
                {
                    float a = (i + 0.5f) / Sparks * Mathf.PI * 2f;
                    sparks[i].anchoredPosition = into + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (far * (i % 2 == 0 ? 150f : 112f));
                    sparks[i].localRotation = Quaternion.Euler(0f, 0f, k * 200f);
                    sparks[i].localScale = Vector3.one * (1f - k * 0.6f);
                }
                burst.alpha = 1f - k * k;
                // Down from its punch with a hard landing and a little bounce.
                float land = Mathf.Clamp01(k / 0.25f);
                badge.localScale = Vector3.one * (k < 0.25f ? Mathf.Lerp(1.32f, 0.9f, land * land) : 1f - 0.1f * Mathf.Exp(-6f * (k - 0.25f)) * Mathf.Cos((k - 0.25f) * 14f));
                yield return null;
            }
            badge.localScale = Vector3.one;
            Destroy(all.gameObject);
        }
    }
}
