using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// On a big coloured button: its words drawn at twice their size and shown at half, so that they stay sharp on any screen,
    /// and when the button pulses or is pressed and grows. Done once, when the button first shows, after it was laid out.
    public class BSSharpLabels : MonoBehaviour
    {
        bool _done;

        void Start() => Sharpen();

        public void Sharpen()
        {
            if (_done) return;
            _done = true;
            foreach (var t in GetComponentsInChildren<Text>(true))
            {
                var rt = t.rectTransform;
                if (rt.localScale.x != 1f) continue; // made sharp already
                Double(rt);
                t.fontSize *= 2;
                t.resizeTextMinSize *= 2;
                t.resizeTextMaxSize *= 2;
                foreach (var s in t.GetComponents<Shadow>()) s.effectDistance *= 2f; // Outline is one too
            }
        }

        /// Twice as big round the same middle, whether pinned to points or stretched over its button, and shown at half. Again
        /// after the words were laid out anew.
        public static void Double(RectTransform rt)
        {
            Vector2 aMid = (rt.anchorMin + rt.anchorMax) * 0.5f, aHalf = (rt.anchorMax - rt.anchorMin) * 0.5f;
            Vector2 oMid = (rt.offsetMin + rt.offsetMax) * 0.5f, oSpan = rt.offsetMax - rt.offsetMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchorMin = aMid - aHalf * 2f;
            rt.anchorMax = aMid + aHalf * 2f;
            rt.offsetMin = oMid - oSpan;
            rt.offsetMax = oMid + oSpan;
            rt.localScale = Vector3.one * 0.5f;
        }
    }
}
