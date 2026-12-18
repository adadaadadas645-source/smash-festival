using UnityEngine;
using UnityEngine.EventSystems;

namespace BoomSmash
{
    /// Royal Smash's button feel: it sinks the moment the finger lands, stays down a blink, then springs back past its size.
    public class BSPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Sink = 0.07f, Mass = 0.6f;

        RectTransform _rt;
        bool _down, _moving;
        float _scale = 1f, _speed, _from, _since, _to, _hold, _damping, _stiffness;
        Vector3 _shift;

        public void OnPointerDown(PointerEventData e)
        {
            if (_rt == null) _rt = (RectTransform)transform;
            // The big ones sink less, as there.
            bool big = _rt.rect.width > 300f;
            _to = big ? 0.95f : 0.91f;
            _hold = big ? 0.07f : 0.09f;
            _damping = big ? 6f : 7f;
            _stiffness = big ? 280f : 320f;
            _from = _scale;
            _since = _speed = 0f;
            _down = _moving = true;
        }

        public void OnPointerUp(PointerEventData e) => _down = false;

        public void OnPointerExit(PointerEventData e) => _down = false;

        void Update()
        {
            if (!_moving) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _since += dt;
            if (_down || _since < _hold)
            {
                float k = Mathf.Clamp01(_since / Sink);
                Apply(Mathf.Lerp(_from, _to, k * k * (3f - 2f * k)));
                return;
            }
            for (int i = 0; i < 8; i++)
            {
                _speed += ((1f - _scale) * _stiffness - _speed * _damping) / Mass * dt / 8f;
                _scale += _speed * dt / 8f;
            }
            if (Mathf.Abs(1f - _scale) < 0.001f && Mathf.Abs(_speed) < 0.02f)
            {
                _scale = 1f;
                _moving = false;
            }
            Apply(_scale);
        }

        /// About its middle, wherever its pivot is.
        void Apply(float s)
        {
            _scale = s;
            transform.localScale = new Vector3(s, s, 1f);
            Vector3 shift = (Vector3)_rt.rect.center * (1f - s);
            transform.localPosition += shift - _shift;
            _shift = shift;
        }

        void OnDisable()
        {
            if (!_moving) return;
            _down = _moving = false;
            Apply(1f);
        }
    }
}
