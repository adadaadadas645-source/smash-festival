using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Keeps the end caps of a horizontally sliced image in proportion to its height.
    [ExecuteAlways, RequireComponent(typeof(Image))]
    public class BSSliceFit : UIBehaviour
    {
        protected override void OnEnable() => Fit();
        protected override void OnRectTransformDimensionsChange() => Fit();

        void Fit()
        {
            var img = GetComponent<Image>();
            float h = ((RectTransform)transform).rect.height;
            if (img == null || img.sprite == null || h <= 1f) return;
            img.pixelsPerUnitMultiplier = img.sprite.rect.height / h;
        }
    }
}
