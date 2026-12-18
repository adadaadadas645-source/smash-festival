using UnityEngine;

namespace BoomSmash
{
    public class BSBlocker : MonoBehaviour
    {
        BSLevelBlockerData _data;
        float _t;
        int _dir = 1;
        Transform _rotatingPart;

        public void Initialize(BSLevelBlockerData data)
        {
            _data = data;
            _t = Mathf.Clamp01(data.startNormalized);
            _dir = 1;

            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                if (tr != transform && (tr.name.ToLowerInvariant().Contains("blade") || tr.name.ToLowerInvariant().Contains("rot") || tr.name.ToLowerInvariant().Contains("part")))
                {
                    _rotatingPart = tr;
                    break;
                }
            }
            if (_rotatingPart == null) _rotatingPart = transform;

            float w = Mathf.Max(0.8f, data.width);
            transform.localScale = new Vector3(w, 1f, 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, data.initRotEuler);
            UpdatePosition();

            foreach (var col in GetComponentsInChildren<Collider>(true))
            {
                if (col is MeshCollider mc && !mc.convex) mc.convex = true;
            }
        }

        void Update()
        {
            if (_data == null) return;
            float dt = Time.deltaTime;

            if (_data.posHalfCycleDuration > 0.01f)
            {
                _t += _dir * (dt / _data.posHalfCycleDuration);
                if (_t >= 1f) { _t = 1f; _dir = -1; }
                else if (_t <= 0f) { _t = 0f; _dir = 1; }
                UpdatePosition();
            }

            if (Mathf.Abs(_data.rotInSecEuler) > 0.01f && _rotatingPart != null)
            {
                _rotatingPart.Rotate(0f, 0f, _data.rotInSecEuler * dt, Space.Self);
            }
        }

        void UpdatePosition()
        {
            Vector2 p = Vector2.Lerp(_data.minPos.ToVector2(), _data.maxPos.ToVector2(), _t);
            transform.localPosition = new Vector3(p.x, p.y, _data.initZ);
        }
    }
}
