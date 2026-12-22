using UnityEngine;

namespace BoomSmash
{
    /// A cloud that drifts across the sky and comes back in from the other side, bobbing a little as it goes.
    public class BSCloudDrift : MonoBehaviour
    {
        public float Speed;     // units a second, to the right when positive
        public float Width;     // the width it wraps over (the page's)
        float _baseY, _phase;
        RectTransform _rt;

        void Start()
        {
            _rt = (RectTransform)transform;
            _baseY = _rt.anchoredPosition.y;
            _phase = Random.value * 10f;
        }

        void Update()
        {
            if (_rt == null) return;
            float half = _rt.rect.width * 0.5f;
            var p = _rt.anchoredPosition;
            p.x += Speed * Time.unscaledDeltaTime;
            if (Speed > 0f && p.x - half > Width) p.x = -half;
            else if (Speed < 0f && p.x + half < 0f) p.x = Width + half;
            p.y = _baseY + Mathf.Sin(Time.unscaledTime * 0.35f + _phase) * 10f;
            _rt.anchoredPosition = p;
        }
    }
}
