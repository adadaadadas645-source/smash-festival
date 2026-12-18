using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Confetti pouring down from above the top of the screen, number for number as Royal Smash's
    /// ConfettiRain: 110 squares, rectangles and slim strips in a long staggered drizzle that sways,
    /// turns and flutters like paper, and fades at the bottom. Takes no touches; removes itself.
    public class BSConfettiRain : MonoBehaviour
    {
        const int Count = 110;

        static readonly Color32[] Colours =
        {
            new Color32(0xFF, 0xC2, 0x3D, 255), new Color32(0xFF, 0xE2, 0x7A, 255), new Color32(0xE8, 0x20, 0x3A, 255),
            new Color32(0x8C, 0x3F, 0xE0, 255), new Color32(0xB5, 0x7B, 0xFF, 255), new Color32(0x2F, 0x6F, 0xE0, 255),
            new Color32(0x5F, 0xC8, 0xFF, 255), new Color32(0xFF, 0x6F, 0xAE, 255), new Color32(0x3C, 0xC4, 0x6A, 255),
            new Color32(0xFF, 0xFF, 0xFF, 255),
        };

        static readonly float[] FadeAt = { 0f, 0.04f, 0.88f, 1f }, FadeV = { 0f, 1f, 1f, 0f };
        static readonly float[] FlutterAt = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f }, FlutterV = { 1f, 0.35f, 1f, 0.4f, 0.9f, 0.7f };

        struct Piece
        {
            public RectTransform Rt;
            public CanvasRenderer Fade;
            public float StartX, StartY, PeakX, PeakY, EndX, EndY, RotZ, RotX, Delay, Duration;
        }

        Piece[] _pieces;
        float _born, _scale;

        public static void Make(RectTransform canvas)
        {
            var root = new GameObject("ConfettiRain", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<BSConfettiRain>().Build(canvas.rect);
        }

        void Build(Rect page)
        {
            // Royal's page is 390 wide; its measures are kept and scaled to this one.
            const float W = 390f;
            _scale = page.width / W;
            float H = page.height / _scale;
            _pieces = new Piece[Count];
            for (int i = 0; i < Count; i++)
            {
                float startX = W * (0.04f + Random.value * 0.92f);
                float startY = -H * (0.06f + Random.value * 0.22f);
                float sway = (Random.value - 0.5f) * 70f;
                float drift = (Random.value - 0.5f) * 120f;
                float endY = H * (1.02f + Random.value * 0.08f);
                int shape = i % 3;
                float w = 8 + i % 4, h = shape == 0 ? w : shape == 2 ? 16 + i % 5 : 12 + i % 6;

                var img = new GameObject("Bit", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(transform, false);
                img.sprite = Paper();
                img.type = Image.Type.Sliced;
                img.color = Colours[i % Colours.Length];
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(w, h) * _scale;
                _pieces[i] = new Piece
                {
                    Rt = rt,
                    Fade = img.canvasRenderer,
                    StartX = startX,
                    StartY = startY,
                    PeakX = startX + sway,
                    PeakY = startY + (endY - startY) * 0.42f,
                    EndX = Mathf.Clamp(startX + drift, 6f, W - 6f),
                    EndY = endY,
                    RotZ = (Random.value * 2f - 1f) * (200f + Random.value * 260f),
                    RotX = (Random.value * 2f - 1f) * 360f,
                    Delay = i / (float)Count * 2f + Random.value * 0.4f,
                    Duration = 4.2f + Random.value * 1.8f,
                };
            }
            _born = Time.unscaledTime;
            Draw();
        }

        static Sprite _paper;

        /// White, its corners a little rounded.
        static Sprite Paper()
        {
            if (_paper != null) return _paper;
            const int n = 32;
            const float r = 5.5f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - (n - 1) / 2f) - (n / 2f - r)), dy = Mathf.Max(0f, Mathf.Abs(y - (n - 1) / 2f) - (n / 2f - r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            tex.Apply();
            return _paper = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 7f);
        }

        void Update() => Draw();

        void Draw()
        {
            float now = Time.unscaledTime - _born;
            bool alive = false;
            foreach (var p in _pieces)
            {
                float raw = (now - p.Delay) / p.Duration;
                if (raw < 1f) alive = true;
                float t = Ease(Mathf.Clamp01(raw));
                float x = Path(t, p.StartX, p.PeakX, p.PeakX + (p.EndX - p.PeakX) * 0.65f, p.EndX);
                float y = Path(t, p.StartY, p.PeakY, p.PeakY + (p.EndY - p.PeakY) * 0.65f, p.EndY);
                p.Rt.anchoredPosition = new Vector2(x, -y) * _scale;
                p.Rt.localRotation = Quaternion.Euler(0f, 0f, -p.RotZ * t);
                float tumble = Mathf.Abs(Mathf.Cos(p.RotX * t * Mathf.Deg2Rad));
                p.Rt.localScale = new Vector3(Along(t, FlutterAt, FlutterV), Mathf.Max(0.15f, tumble), 1f);
                p.Fade.SetAlpha(raw < 0f ? 0f : Along(t, FadeAt, FadeV));
            }
            transform.SetAsLastSibling(); // over the film, and the home page after it
            if (!alive) Destroy(gameObject);
        }

        /// The curve bezier(0.25, 0.46, 0.45, 0.94).
        static float Ease(float x)
        {
            float t = x;
            for (int k = 0; k < 6; k++)
            {
                float slope = 3f * (1 - t) * (1 - t) * 0.25f + 6f * (1 - t) * t * 0.2f + 3f * t * t * 0.55f;
                if (Mathf.Abs(slope) < 1e-5f) break;
                t = Mathf.Clamp01(t - (Bezier(t, 0.25f, 0.45f) - x) / slope);
            }
            return Bezier(t, 0.46f, 0.94f);
        }

        static float Bezier(float t, float a, float b) => 3f * (1 - t) * (1 - t) * t * a + 3f * (1 - t) * t * t * b + t * t * t;

        static float Path(float t, float a, float b, float c, float d)
        {
            if (t <= 0.45f) return Mathf.Lerp(a, b, t / 0.45f);
            if (t <= 0.78f) return Mathf.Lerp(b, c, (t - 0.45f) / 0.33f);
            return Mathf.Lerp(c, d, (t - 0.78f) / 0.22f);
        }

        static float Along(float t, float[] at, float[] v)
        {
            for (int i = 1; i < at.Length; i++)
                if (t <= at[i]) return Mathf.Lerp(v[i - 1], v[i], (t - at[i - 1]) / (at[i] - at[i - 1]));
            return v[v.Length - 1];
        }
    }
}
