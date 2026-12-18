using UnityEngine;
using UnityEngine.EventSystems;

namespace BoomSmash
{
    /// Fills the parent while keeping the art's aspect ratio; the overflow is cropped by the screen.
    [ExecuteAlways]
    public class BSCoverFit : UIBehaviour
    {
        public float Aspect = 0.5f;

        protected override void OnEnable() => Fit();
        protected override void OnRectTransformDimensionsChange() => Fit();

        public void Fit()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null || Aspect <= 0f) return;
            Vector2 p = parent.rect.size;
            if (p.x <= 1f || p.y <= 1f) return;
            var size = p.y * Aspect >= p.x ? new Vector2(p.y * Aspect, p.y) : new Vector2(p.x, p.x / Aspect);
            var delta = size - p;
            if ((rt.sizeDelta - delta).sqrMagnitude > 0.01f) rt.sizeDelta = delta;
        }
    }
}
