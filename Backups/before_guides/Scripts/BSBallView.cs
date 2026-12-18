using UnityEngine;

namespace BoomSmash
{
    /// What the player sees of a fired ball: it leaves the painted cannon's mouth and joins the real ball on its way.
    /// The rigidbody is never touched, so flight, hits and power stay exactly as they are.
    public class BSBallView : MonoBehaviour
    {
        const float StartDepth = 9f;
        const float StartScale = 0.32f;

        Transform _view;
        TrailRenderer _trail;
        Vector3 _scale;
        Vector3 _offset;
        float _fromZ, _toZ;

        public static BSBallView Attach(GameObject ball, Camera cam, Vector3 mouth, float targetZ)
        {
            var v = ball.AddComponent<BSBallView>();
            v._view = new GameObject("BallView").transform;
            v._view.SetParent(ball.transform, false);
            foreach (var r in ball.GetComponentsInChildren<MeshRenderer>())
            {
                var copy = new GameObject(r.name);
                copy.transform.SetParent(v._view, false);
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform == ball.transform ? Vector3.one : r.transform.localScale;
                copy.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                r.enabled = false;
            }
            // Leftover sparks of the old ball: their material is broken and shows as white squares.
            foreach (var r in ball.GetComponentsInChildren<ParticleSystemRenderer>(true)) r.enabled = false;

            Vector3 eye = cam.transform.position;
            Vector3 dir = mouth - eye;
            float depth = Mathf.Max(0.1f, Vector3.Dot(dir, cam.transform.forward));
            v._scale = v._view.localScale;
            v._offset = eye + dir * (StartDepth / depth) - ball.transform.position;
            v._fromZ = ball.transform.position.z;
            v._toZ = Mathf.Max(v._fromZ + 1f, targetZ - 4f);
            v.LateUpdate();
            return v;
        }

        public GameObject View => _view.gameObject;

        public void Follow(TrailRenderer trail)
        {
            _trail = trail;
            LateUpdate();
        }

        void LateUpdate()
        {
            float k = Mathf.Clamp01((transform.position.z - _fromZ) / (_toZ - _fromZ));
            float size = Mathf.Lerp(StartScale, 1f, k);
            _view.position = transform.position + _offset * (1f - k);
            _view.localScale = _scale * size;
            if (_trail != null) _trail.widthMultiplier = size;
            if (k >= 1f) enabled = false;
        }
    }
}
