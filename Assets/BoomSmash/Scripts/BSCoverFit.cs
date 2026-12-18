using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Sizes a background so it covers its parent, whatever the screen's shape.
    [ExecuteAlways]
    public class BSCoverFit : UIBehaviour
    {
        public float Aspect = 0.5f;
        public float Focus = 0.5f;  // on a tablet, the height of the picture, from its top, that is kept in the middle when it is cut
        public float Window = 1f;   // on a tablet, the share of the picture's height that fills the screen (1: as much as fits)

        protected override void OnEnable() => Fit();
        protected override void OnRectTransformDimensionsChange() => Fit();

        public void Fit()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null || Aspect <= 0f) return;
            Vector2 p = parent.rect.size;
            if (p.x <= 1f || p.y <= 1f) return;
            float high = p.y;
            bool wide = BSCanvasFit.IsWide(p);
            if (wide) high = p.y / Window;
            var size = high * Aspect >= p.x ? new Vector2(high * Aspect, high) : new Vector2(p.x, p.x / Aspect);
            var delta = size - p;
            if ((rt.sizeDelta - delta).sqrMagnitude > 0.01f) rt.sizeDelta = delta;
            float slack = (size.y - p.y) * 0.5f;
            var at = new Vector2(0f, wide ? Mathf.Clamp((Focus - 0.5f) * size.y, -slack, slack) : 0f);
            if ((rt.anchoredPosition - at).sqrMagnitude > 0.01f) rt.anchoredPosition = at;
        }
    }

    /// Phones measure the interface as they always did. A wider screen (a tablet, an opened foldable) gets a page as tall as a
    /// phone's, so that everything keeps a phone's share of the height and the extra width becomes room at the sides.
    public class BSCanvasFit : UIBehaviour
    {
        const float PhoneAspect = 0.5625f, TabletAspect = 0.70f;
        const float PhoneHigh = 1920f, TabletHigh = 2120f;

        public static bool IsWide(Vector2 size) => size.y > 1f && size.x / size.y > 0.6f;

        protected override void OnRectTransformDimensionsChange() => Fit();

        public void Fit()
        {
            var canvas = GetComponent<Canvas>();
            var scaler = GetComponent<CanvasScaler>();
            if (canvas == null || scaler == null) return;
            Vector2 px = canvas.renderingDisplaySize;
            if (px.x <= 1f || px.y <= 1f) return;
            float aspect = px.x / px.y;
            bool wide = aspect > PhoneAspect + 0.001f;
            float high = wide ? Mathf.Lerp(PhoneHigh, TabletHigh, Mathf.InverseLerp(PhoneAspect, TabletAspect, aspect)) : PhoneHigh;
            float match = wide ? 1f : 0.5f;
            if (scaler.matchWidthOrHeight != match) scaler.matchWidthOrHeight = match;
            if (!Mathf.Approximately(scaler.referenceResolution.y, high)) scaler.referenceResolution = new Vector2(1080f, high);
        }
    }

    /// A panel as wide as the screen on a phone stops growing at this width on a tablet, and stays in the middle.
    public class BSMaxWidth : UIBehaviour
    {
        public float Max = 1180f;
        float _left, _right;
        bool _known, _busy;

        protected override void OnRectTransformDimensionsChange() => Fit();

        public static void Limit(RectTransform rt, float max)
        {
            var fit = rt.gameObject.AddComponent<BSMaxWidth>();
            fit._left = rt.offsetMin.x;
            fit._right = rt.offsetMax.x;
            fit.Max = max;
            fit._known = true;
            fit.Fit();
        }

        void Fit()
        {
            var rt = (RectTransform)transform;
            if (!_known || _busy || !(rt.parent is RectTransform parent)) return;
            _busy = true; // each change below calls here again
            float more = Mathf.Max(0f, (parent.rect.width + _right - _left - Max) * 0.5f);
            float l = _left + more, r = _right - more;
            if (Mathf.Abs(rt.offsetMin.x - l) > 0.5f) rt.offsetMin = new Vector2(l, rt.offsetMin.y);
            if (Mathf.Abs(rt.offsetMax.x - r) > 0.5f) rt.offsetMax = new Vector2(r, rt.offsetMax.y);
            _busy = false;
        }
    }
}
