using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The very first shot, as in Royal Smash's first level: a glove taps on one piece of the stack and a bubble says what to do.
    /// Here the screen goes dark too, all but that piece, and only a tap on it is taken. It goes with the shot and never comes again.
    public partial class BSUIController
    {
        /// The dark lets a touch through where the piece stands.
        class Hole : MonoBehaviour, ICanvasRaycastFilter
        {
            public Rect Open;

            public bool IsRaycastLocationValid(Vector2 at, Camera cam) =>
                !(RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, at, cam, out var p) && Open.Contains(p));
        }

        GameObject _first;
        RawImage _firstDark;
        Hole _firstHole;
        RectTransform _firstRing, _firstHand, _firstBubble;
        float _firstClock;
        bool _firstOn;

        void BuildFirstShot()
        {
            _first = MakeGroup(_hudRoot.transform, "FirstShot");
            _first.SetActive(false);
            var dark = MakeGroup(_first.transform, "Dark");
            _firstDark = dark.AddComponent<RawImage>();
            _firstDark.texture = HolePicture(false);
            _firstDark.color = new Color(0f, 0.01f, 0.06f, 0.80f);
            _firstHole = dark.AddComponent<Hole>();

            var mid = new Vector2(0.5f, 0.5f);
            var ringArt = HolePicture(true);
            var ring = MakePanel(_first.transform, "Ring", Sprite.Create(ringArt, new Rect(0, 0, ringArt.width, ringArt.height), mid), new Color(1f, 0.82f, 0.16f), false);
            _firstRing = ring.rectTransform;
            Center(_firstRing, mid, Vector2.zero, Vector2.one);

            var bubble = MakePanel(_first.transform, "Bubble", Fest("ui_offer_panel"), Color.white);
            _firstBubble = bubble.rectTransform;
            Center(_firstBubble, mid, Vector2.zero, new Vector2(780f, 250f));
            var words = MakeTxt(bubble.transform, "Txt", "Tap here to fire the cannon!", 56, Navy, TextAnchor.MiddleCenter, false);
            words.horizontalOverflow = HorizontalWrapMode.Wrap;
            Fit(words, 56);
            Stretch(words.rectTransform, 44, 24, 44, 60);
            var face = MakePanel(bubble.transform, "Face", Fest("avatar_seagull"), Color.white, false);
            Center(face.rectTransform, TopMid, new Vector2(0f, 84f), new Vector2(230f, 230f));
            Stretch(MakeArt(face.transform, "Frame", "Festival/ui_avatar_frame", Color.white, false).rectTransform, -10, -10, -10, -10);

            _firstHand = MakeArt(_first.transform, "Hand", "Festival/icon_hand", Color.white).rectTransform;
            Center(_firstHand, mid, Vector2.zero, new Vector2(192f, 220f));
            _firstHand.pivot = new Vector2(0.24f, 0.95f); // the finger's tip

            foreach (var g in _first.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = g == _firstDark;
        }

        /// A square with round corners in the middle half of the picture: open in the dark (its edge then goes on for ever), or
        /// only its line, for the ring.
        static Texture2D HolePicture(bool line)
        {
            const int n = 256;
            const float half = 64f, round = 22f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - n / 2f) - (half - round), dy = Mathf.Abs(y + 0.5f - n / 2f) - (half - round);
                    float away = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
                    float a = line ? Mathf.Clamp01(3.5f - Mathf.Abs(away)) : Mathf.Clamp01((away + 1.5f) / 3f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        bool FirstShotDue(BSGameManager gm)
        {
            if (gm == null || !gm.FirstGame || gm.State != BSGameState.Playing || !_hudRoot.activeSelf) return false;
            if (!TermsAccepted || _splash != null || _consent.activeSelf || _notice.activeSelf || _loadingScreen.activeSelf || _gameMenu.gameObject.activeSelf) return false;
            foreach (var p in Overlays) if (p != null && p.activeSelf) return false;
            return true;
        }

        void TickFirstShot()
        {
            var gm = BSGameManager.Instance;
            Bounds piece = default;
            bool on = FirstShotDue(gm) && gm.FirstPiece(out piece);
            if (on != _firstOn)
            {
                _firstOn = on;
                if (on)
                {
                    if (_first == null) BuildFirstShot();
                    _first.transform.SetAsLastSibling();
                    _firstClock = 0f;
                    FadeIn(_first, 0.3f);
                    BSAudioManager.Instance?.PlayUi("popupOpen");
                }
                else FadeOut(_first, 0.2f);
                BSPerf.Log(on ? "FIRST shot shown" : "FIRST shot over");
            }
            if (!on) return;

            // Where the piece stands on this screen.
            var full = ((RectTransform)_first.transform).rect;
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = piece.center + Vector3.Scale(piece.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                Vector2 v = gm.MainCamera.WorldToViewportPoint(corner);
                Vector2 at = full.min + Vector2.Scale(v, full.size);
                low = Vector2.Min(low, at);
                high = Vector2.Max(high, at);
            }
            Vector2 mid = (low + high) * 0.5f;
            float side = Mathf.Max(high.x - low.x, high.y - low.y) * 1.08f, span = side * 2f; // the picture is twice its hole

            _firstDark.uvRect = new Rect((full.xMin - mid.x) / span + 0.5f, (full.yMin - mid.y) / span + 0.5f, full.width / span, full.height / span);
            float reach = Mathf.Max(side * 1.3f, 200f); // a finger is not that exact
            _firstHole.Open = new Rect(mid - Vector2.one * reach * 0.5f, Vector2.one * reach);

            _firstClock += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _firstRing.anchoredPosition = mid;
            _firstRing.sizeDelta = Vector2.one * span;
            _firstRing.localScale = Vector3.one * (1.03f + 0.04f * Mathf.Sin(_firstClock * 6f));

            // Royal Smash's tapping glove: up, down, a short rest.
            float t = _firstClock % 1.01f, up = t < 0.38f ? t / 0.38f : t < 0.76f ? 1f - (t - 0.38f) / 0.38f : 0f;
            up = 1f - (1f - up) * (1f - up);
            _firstHand.anchoredPosition = mid + new Vector2(0f, -up * 44f);
            _firstHand.localScale = Vector3.one * (0.94f + 0.08f * up);

            // Under the glove, clear of the stack's piece; on a low screen it stays above the edge.
            float y = Mathf.Max(mid.y - side * 0.5f - 560f, full.yMin + 190f);
            _firstBubble.anchoredPosition = new Vector2(0f, y);
            float s = Mathf.Clamp01(_firstClock / 0.35f) - 1f;
            _firstBubble.localScale = Vector3.one * (1f + 2.2f * s * s * s + 1.2f * s * s);
        }
    }
}
