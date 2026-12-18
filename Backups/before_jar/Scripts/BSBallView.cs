using UnityEngine;

namespace BoomSmash
{
    /// The ball as it is seen, Royal Smash's way: it leaves the cannon's mouth, flies on one straight line to its target at one
    /// size in the world (so it only grows smaller by going away), in a coloured glow, and is gone the moment it strikes.
    /// The body that gives the blow is left alone.
    public class BSBallView : MonoBehaviour
    {
        const float Across = 0.55f, GlowAcross = 1.5f;

        static readonly Color32[] Glows =
        {
            new Color32(0xFF, 0x2A, 0x42, 255), new Color32(0xFF, 0xB8, 0x00, 255), new Color32(0x21, 0x76, 0xFF, 255), new Color32(0x00, 0xD4, 0xFF, 255),
            new Color32(0x00, 0xE0, 0x70, 255), new Color32(0xB0, 0x38, 0xFF, 255), new Color32(0xFF, 0x33, 0x99, 255), new Color32(0xFF, 0x7A, 0x00, 255),
        };
        static int _next;
        static Sprite _glowPicture;

        Transform _view, _glow;
        Camera _cam;
        Vector3 _scale, _offset;
        float _fromZ, _toZ, _across;

        public static BSBallView Attach(GameObject ball, Camera cam, Vector3 mouth, float targetZ, float startDepth)
        {
            var v = ball.AddComponent<BSBallView>();
            v._cam = cam;
            v._view = new GameObject("BallView").transform;
            v._view.SetParent(ball.transform, false);
            float real = 0.01f;
            foreach (var r in ball.GetComponentsInChildren<MeshRenderer>())
            {
                var copy = new GameObject(r.name);
                copy.transform.SetParent(v._view, false);
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform == ball.transform ? Vector3.one : r.transform.localScale;
                var mesh = copy.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                var shown = copy.AddComponent<MeshRenderer>();
                shown.sharedMaterials = r.sharedMaterials;
                shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                real = Mathf.Max(real, mesh.bounds.size.x * r.transform.lossyScale.x);
                r.enabled = false;
            }
            // Leftover sparks of the old ball: their material is broken and shows as white squares.
            foreach (var r in ball.GetComponentsInChildren<ParticleSystemRenderer>(true)) r.enabled = false;

            // The giant one keeps being as much bigger as its body is.
            var body = ball.GetComponent<BSBall>();
            v._across = Across * (body != null ? body.Scale : 1f);
            v._scale = v._view.localScale * (v._across / real);

            Vector3 eye = cam.transform.position, dir = mouth - eye;
            float depth = Mathf.Max(0.1f, Vector3.Dot(dir, cam.transform.forward));
            v._offset = eye + dir * (startDepth / depth) - ball.transform.position;
            v._fromZ = ball.transform.position.z;
            v._toZ = Mathf.Max(v._fromZ + 1f, targetZ);
            v.LateUpdate();
            return v;
        }

        public GameObject View => _view.gameObject;

        /// Each ball in turn glows in the next of the colours.
        public void Glow()
        {
            if (_glowPicture == null) _glowPicture = Picture();
            var go = new GameObject("Glow");
            _glow = go.transform;
            _glow.SetParent(transform, false);
            var s = transform.lossyScale;
            float size = _across * GlowAcross;
            _glow.localScale = new Vector3(size / s.x, size / s.y, size / s.z);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = _glowPicture;
            r.color = Glows[_next++ % Glows.Length];
            LateUpdate();
        }

        /// It struck: nothing of it is seen from here on.
        public void Vanish()
        {
            if (_view != null) _view.gameObject.SetActive(false);
            if (_glow != null) _glow.gameObject.SetActive(false);
            enabled = false;
        }

        void LateUpdate()
        {
            float k = Mathf.Clamp01((transform.position.z - _fromZ) / (_toZ - _fromZ));
            _view.position = transform.position + _offset * (1f - k);
            _view.localScale = _scale;
            if (_glow == null) return;
            // Behind the ball, its face to the player however the ball turns.
            _glow.position = _view.position + (_view.position - _cam.transform.position).normalized * (_across * 0.5f);
            _glow.rotation = _cam.transform.rotation;
        }

        static Sprite Picture()
        {
            const int n = 128;
            const float disc = 0.38f / 0.75f;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                    float a = r <= disc ? 0.55f : 0.77f * Mathf.Pow(Mathf.Clamp01(1f - (r - disc) / (1f - disc)), 2f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f, n);
        }
    }
}
