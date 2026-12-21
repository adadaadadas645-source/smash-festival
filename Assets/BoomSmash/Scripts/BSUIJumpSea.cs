using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Jump Race's sea: the live water under the race (JumpTrackSea.shader), the floats riding its swell with foam round
    /// their feet, the players standing on them, and the hard fall into the water with its splash.
    /// New pictures drop in by name (see Design/jump_rush_art_prompts.md); until they exist the old ones are used.
    public partial class BSUIController
    {
        const int SeaFloats = 22, SeaSplashes = 6; // as FLOATS and SPLASHES in JumpTrackSea.shader
        const float OldSeaHorizon = 0.70f; // jump_track_bg: the water starts under the hanging flags, 30% from the top
        const float NewSeaHorizon = 0.73f; // jump_sea_bg: exact horizon line (y=391/1448 -> UV 0.730)
        const float StageSeaHorizon = 0.74f; // jump_sea_bg_sunset / _night: the horizon a quarter from the top (prompts 289, 290)

        Image _jumpSeaBg;
        Material _jumpTrackSea;
        RectTransform _jumpFx;
        readonly Vector4[] _seaFloats = new Vector4[SeaFloats];
        readonly Vector4[] _seaSplash = new Vector4[SeaSplashes];
        int _seaSplashNext;
        float _jumpShake;
        bool _jumpPrizing;
        string _jumpSplashSound;

        // Where each player stands (without the swell), on which float (0 pier, 1..7 pads, 8 the prize stage), and who is in the air.
        readonly Dictionary<RectTransform, Vector2> _tokRest = new Dictionary<RectTransform, Vector2>();
        readonly Dictionary<RectTransform, int> _tokOn = new Dictionary<RectTransform, int>();
        readonly HashSet<RectTransform> _tokAir = new HashSet<RectTransform>();
        readonly List<RectTransform> _jumpDecos = new List<RectTransform>();
        readonly List<Vector2> _jumpDecoRest = new List<Vector2>();

        static readonly Vector2[] JumpDecoPos = { new Vector2(-380f, -560f), new Vector2(395f, -330f), new Vector2(-400f, -20f), new Vector2(392f, 250f) };

        /// The new picture if it was added, else the old one.
        static string JumpArt(string newer, string older) => Fest(newer) != null ? newer : older;

        // ------------------------------------------------------------------ Build

        void BuildJumpSea(Transform page)
        {
            string art = JumpArt("jump_sea_bg", "jump_track_bg");
            var sp = Fest(art);
            float aspect = sp != null ? sp.rect.width / sp.rect.height : 850f / 1850f;
            _jumpSeaBg = MakeCoverBg(page, art, aspect);
            _jumpSeaBg.raycastTarget = false;
            var shader = Resources.Load<Shader>("Shaders/JumpTrackSea");
            if (shader != null)
            {
                _jumpTrackSea = new Material(shader);
                var waterTex = Resources.Load<Texture2D>("Gameplay/tex_water");
                if (waterTex != null) _jumpTrackSea.SetTexture("_WaterTex", waterTex);
                _jumpTrackSea.SetFloat("_Horizon", art == "jump_sea_bg" ? NewSeaHorizon : OldSeaHorizon);
                _jumpTrackSea.SetVectorArray("_Floats", _seaFloats);
                _jumpTrackSea.SetVectorArray("_Splashes", _seaSplash);
                _jumpSeaBg.material = _jumpTrackSea;
            }
            _jumpSplashSound = Resources.Load<AudioClip>("Audio/splash") != null ? "splash" : "fallJelly";
        }

        /// Small things floating at the sides (a beach ball, a duck...), only if their pictures were added.
        void BuildJumpDecos(RectTransform board)
        {
            for (int i = 0; i < JumpDecoPos.Length; i++)
            {
                if (Fest("jump_float_deco_" + (i + 1)) == null) continue;
                var d = MakeArt(board, "Deco" + (i + 1), "Festival/jump_float_deco_" + (i + 1), Color.white);
                d.raycastTarget = false;
                float size = Mathf.Lerp(170f, 120f, (JumpDecoPos[i].y + 600f) / 900f);
                Center(d.rectTransform, new Vector2(0.5f, 0.5f), JumpDecoPos[i], new Vector2(size, size));
                _jumpDecos.Add(d.rectTransform);
                _jumpDecoRest.Add(JumpDecoPos[i]);
            }
        }

        void BuildJumpFx(RectTransform board)
        {
            _jumpFx = new GameObject("Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            _jumpFx.SetParent(board, false);
            Stretch(_jumpFx);
        }

        // ------------------------------------------------------------------ The swell

        /// How a float rides the swell where it lies: its lift and drift, and its tilt.
        static Vector2 FloatBob(Vector2 at, float amp, float t, int seed, out float tilt)
        {
            float x = at.x * 0.0035f, z = (at.y + 1000f) * 0.0035f;
            float up = Swell(x, z, t);
            tilt = (Swell(x + 0.06f, z, t) - Swell(x - 0.06f, z, t)) * amp * 0.55f;
            return new Vector2(Mathf.Sin(t * 0.7f + seed * 1.9f) * amp * 0.45f, up * amp);
        }

        float FloatAmp(int on) => on <= 0 ? 3f : on > _jumpSteps ? 3.5f : 7f * PadScale(on);

        Vector2 FloatRest(int on) => on <= 0 ? JumpPierPos : on > _jumpSteps ? JumpStagePos : _padPos[on - 1];

        /// Each stage its own sea: day, sunset, night (designs 04, 17), the day's if the others were not added.
        void SetJumpSea(int stage)
        {
            string[] names = { "jump_sea_bg", "jump_sea_bg_sunset", "jump_sea_bg_night" };
            string art = Fest(names[Mathf.Clamp(stage, 0, 2)]) != null ? names[Mathf.Clamp(stage, 0, 2)] : JumpArt("jump_sea_bg", "jump_track_bg");
            var sp = Fest(art);
            if (sp == null || _jumpSeaBg.sprite == sp) return;
            _jumpSeaBg.sprite = sp;
            var fit = _jumpSeaBg.GetComponent<BSCoverFit>();
            if (fit != null) { fit.Aspect = sp.rect.width / sp.rect.height; fit.Fit(); }
            if (_jumpTrackSea != null)
                _jumpTrackSea.SetFloat("_Horizon", art == "jump_sea_bg" ? NewSeaHorizon : art == "jump_track_bg" ? OldSeaHorizon : StageSeaHorizon);
        }

        /// Where a float is just now, swell included.
        Vector2 FloatNow(int on, float t, out float tilt)
        {
            var rest = FloatRest(on);
            return rest + FloatBob(rest, FloatAmp(on), t, on, out tilt);
        }

        void MoveJumpTrackSea()
        {
            float t = Time.unscaledTime;
            float tilt;
            for (int i = 0; i < _jumpSteps; i++)
            {
                _jumpPads[i].anchoredPosition = FloatNow(i + 1, t, out tilt);
                _jumpPads[i].localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            _jumpStartPier.anchoredPosition = FloatNow(0, t, out tilt);
            _jumpStageNode.anchoredPosition = FloatNow(_jumpSteps + 1, t, out tilt);
            if (_jumpPadGlow != null && _jumpPadGlow.gameObject.activeSelf)
            {
                int next = Mathf.Clamp(_jumpMyToken != null && _tokOn.TryGetValue(_jumpMyToken, out int on) ? on : 0, 0, _jumpSteps - 1);
                _jumpPadGlow.rectTransform.anchoredPosition = _jumpPads[next].anchoredPosition + new Vector2(0f, -10f);
                _jumpPadGlow.color = new Color(1f, 0.86f, 0.36f, 0.55f + 0.3f * Mathf.Sin(t * 3.2f));
            }
            _jumpStageNode.localRotation = Quaternion.Euler(0f, 0f, tilt * 0.4f);
            for (int i = 0; i < _jumpDecos.Count; i++)
            {
                _jumpDecos[i].anchoredPosition = _jumpDecoRest[i] + FloatBob(_jumpDecoRest[i], 9f, t, 20 + i, out tilt);
                _jumpDecos[i].localRotation = Quaternion.Euler(0f, 0f, tilt * 1.6f);
            }

            // The players stand on their floats and go up and down with them.
            foreach (var kv in _tokRest)
            {
                var rt = kv.Key;
                if (rt == null || !rt.gameObject.activeSelf || _tokAir.Contains(rt)) continue;
                int on = _tokOn[rt];
                var rest = FloatRest(on);
                rt.anchoredPosition = kv.Value + FloatBob(rest, FloatAmp(on), t, on, out tilt);
                rt.localRotation = Quaternion.Euler(0f, 0f, tilt * 0.5f);
            }

            // A hard fall shakes the whole sea a moment.
            if (_jumpShake > 0f)
            {
                _jumpShake = Mathf.Max(0f, _jumpShake - Time.unscaledDeltaTime * 3.2f);
                float s = _jumpShake * _jumpShake * 16f;
                _jumpTrackBoard.anchoredPosition = new Vector2(Mathf.Sin(t * 61f) * s, Mathf.Sin(t * 47f + 1f) * s * 0.7f);
            }
            else if (_jumpTrackBoard.anchoredPosition != Vector2.zero) _jumpTrackBoard.anchoredPosition = Vector2.zero;

            if (_jumpTrackSea == null) return;
            var r = _jumpSeaBg.rectTransform.rect;
            if (r.height < 1f) return;
            int n = 0;
            for (int i = 0; i < _jumpSteps && n < SeaFloats; i++)
            {
                float sc = _jumpPads[i].rect.width / 276f;
                _seaFloats[n++] = SeaFloat(_jumpPads[i].anchoredPosition + new Vector2(0f, -34f * sc), 118f * sc, r, 1f);
            }
            if (n < SeaFloats) _seaFloats[n++] = SeaFloat(_jumpStartPier.anchoredPosition + new Vector2(0f, -60f), 205f, r, 0.8f);
            if (n < SeaFloats) _seaFloats[n++] = SeaFloat(_jumpStageNode.anchoredPosition + new Vector2(0f, -120f), 250f, r, 0.9f);
            for (int i = 0; i < _jumpDecos.Count && n < SeaFloats; i++)
                _seaFloats[n++] = SeaFloat(_jumpDecos[i].anchoredPosition + new Vector2(0f, -_jumpDecos[i].rect.height * 0.32f), _jumpDecos[i].rect.width * 0.42f, r, 0.7f);
            for (; n < SeaFloats; n++) _seaFloats[n] = Vector4.zero;

            _jumpTrackSea.SetFloat("_T", t);
            _jumpTrackSea.SetFloat("_Aspect", r.width / r.height);
            _jumpTrackSea.SetVectorArray("_Floats", _seaFloats);
            _jumpTrackSea.SetVectorArray("_Splashes", _seaSplash);
        }

        /// A point of the race board in the sea picture's own 0..1 coordinates.
        Vector2 SeaUv(Vector2 boardPos, Rect r)
        {
            var world = _jumpTrackBoard.TransformPoint(boardPos);
            Vector2 local = _jumpSeaBg.rectTransform.InverseTransformPoint(world);
            return new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
        }

        Vector4 SeaFloat(Vector2 foot, float halfWidth, Rect r, float strength)
        {
            var uv = SeaUv(foot, r);
            return new Vector4(uv.x, uv.y, halfWidth / r.height, strength);
        }

        // ------------------------------------------------------------------ Players on the floats

        void SetTok(RectTransform rt, Vector2 rest, int on)
        {
            _tokRest[rt] = rest;
            _tokOn[rt] = on;
            _tokAir.Remove(rt);
        }

        /// A player jumps from where they stand to a place on another float, landing on it as it rides the swell.
        IEnumerator FlyToken(RectTransform rt, Vector2 toRest, int toOn, float delay, float dur, float height)
        {
            _tokAir.Add(rt);
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            // A short crouch before the jump.
            for (float t = 0f; t < 0.1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Sin(t / 0.1f * Mathf.PI);
                rt.localScale = new Vector3(1f + 0.12f * k, 1f - 0.14f * k, 1f);
                yield return null;
            }
            var from = rt.anchoredPosition;
            var target = FloatRest(toOn);
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / dur);
                var to = toRest + FloatBob(target, FloatAmp(toOn), Time.unscaledTime, toOn, out _);
                float arc = 4f * k * (1f - k) * height;
                rt.anchoredPosition = Vector2.Lerp(from, to, k) + new Vector2(0f, arc);
                float stretch = 1f + 0.18f * Mathf.Sin(k * Mathf.PI);
                rt.localScale = new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f);
                rt.localRotation = Quaternion.Euler(0f, 0f, (to.x - from.x) * -0.03f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            SetTok(rt, toRest, toOn);
            // Landing: a squash, and the float gives a little under the feet.
            for (float t = 0f; t < 0.16f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Sin(t / 0.16f * Mathf.PI);
                rt.localScale = new Vector3(1f + 0.14f * k, 1f - 0.16f * k, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        /// A miss: up off the float, then down hard into the sea, a crash of water, and gone under.
        IEnumerator HardFall(RectTransform rt, Vector2 waterAt, float delay, bool isPlayer)
        {
            _tokAir.Add(rt);
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0f; t < 0.1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Sin(t / 0.1f * Mathf.PI);
                rt.localScale = new Vector3(1f + 0.12f * k, 1f - 0.14f * k, 1f);
                yield return null;
            }
            if (isPlayer) BSAudioManager.Instance?.PlayUi("whoosh");

            // A short hop that falls short, then gravity: slow at the top, fast into the water.
            var from = rt.anchoredPosition;
            float side = waterAt.x >= from.x ? -1f : 1f, up = isPlayer ? 120f : 95f, dur = isPlayer ? 0.62f : 0.55f;
            for (float t = 0f; t < dur; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = Mathf.Clamp01(t / dur);
                float x = Mathf.Lerp(from.x, waterAt.x, 1f - (1f - k) * (1f - k));
                float y = Mathf.Lerp(from.y, waterAt.y, k * k) + up * Mathf.Sin(Mathf.Min(k * 1.6f, 1f) * Mathf.PI) * (1f - k);
                rt.anchoredPosition = new Vector2(x, y);
                rt.localRotation = Quaternion.Euler(0f, 0f, side * 38f * k * k);
                float s = Mathf.Lerp(1.04f, 0.86f, k * k);
                rt.localScale = new Vector3(s * (1f - 0.08f * k), s * (1f + 0.12f * k), 1f);
                yield return null;
            }

            SeaSplash(waterAt, isPlayer);

            // Under the water in a blink: pushed down, flattened, gone.
            var g = Group(rt.gameObject);
            var at = rt.anchoredPosition;
            for (float t = 0f; t < 0.16f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.16f;
                rt.anchoredPosition = at + new Vector2(0f, -36f * k);
                rt.localScale = new Vector3(0.86f + 0.2f * k, 0.86f * (1f - 0.55f * k), 1f);
                g.alpha = 1f - k;
                yield return null;
            }
            rt.gameObject.SetActive(false);

            if (isPlayer)
            {
                // The player bobs up once, soaked, and goes under again.
                yield return new WaitForSecondsRealtime(0.45f);
                rt.gameObject.SetActive(true);
                rt.localRotation = Quaternion.Euler(0f, 0f, side * 12f);
                SeaRing(waterAt + new Vector2(0f, 6f), 0.035f);
                for (float t = 0f; t < 1.2f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
                {
                    float k = t / 1.2f, lift = Mathf.Sin(k * Mathf.PI);
                    rt.anchoredPosition = waterAt + new Vector2(Mathf.Sin(t * 5f) * 5f, -40f + 52f * lift);
                    rt.localScale = Vector3.one * (0.78f + 0.06f * lift);
                    rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 9f);
                    g.alpha = Mathf.Clamp01(lift * 1.8f) * 0.95f;
                    yield return null;
                }
                rt.gameObject.SetActive(false);
                SeaRing(waterAt, 0.03f);
            }
            g.alpha = 1f;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            _tokAir.Remove(rt);
            _tokRest.Remove(rt);
            _tokOn.Remove(rt);
        }

        // ------------------------------------------------------------------ Splash

        /// The crash of water where someone falls in: rings in the sea, a crown of water, flying drops, a sound and a knock.
        void SeaSplash(Vector2 at, bool big)
        {
            SeaRing(at, big ? 0.075f : 0.05f);
            _jumpShake = Mathf.Max(_jumpShake, big ? 1f : 0.4f);
            BSAudioManager.Instance?.PlayUi(_jumpSplashSound);
            if (big) BSAudioManager.Instance?.PlayUi("fail");
            BSAudioManager.Instance?.Knock(big ? 1f : 0.35f);
            StartCoroutine(SplashCrown(at, big ? 1.25f : 0.85f));
            int drops = big ? 14 : 7;
            for (int i = 0; i < drops; i++) StartCoroutine(Droplet(at, big ? 1f : 0.75f));
        }

        void SeaRing(Vector2 boardAt, float size)
        {
            if (_jumpTrackSea == null) return;
            var uv = SeaUv(boardAt, _jumpSeaBg.rectTransform.rect);
            _seaSplash[_seaSplashNext] = new Vector4(uv.x, uv.y, Time.unscaledTime, size);
            _seaSplashNext = (_seaSplashNext + 1) % SeaSplashes;
        }

        /// The water thrown up: the drawn splash if it was added, else the white liquid burst, pressed flat onto the sea.
        IEnumerator SplashCrown(Vector2 at, float size)
        {
            bool drawn = Fest("jump_fx_splash") != null;
            var img = MakePanel(_jumpFx, "Splash", drawn ? Fest("jump_fx_splash") : Resources.Load<Sprite>("Gameplay/fx_liquid_burst"),
                drawn ? Color.white : new Color(0.86f, 0.97f, 1f), false);
            img.raycastTarget = false;
            img.preserveAspect = true;
            var rt = img.rectTransform;
            Center(rt, new Vector2(0.5f, 0.5f), at, new Vector2(300f, 300f) * size);
            rt.pivot = new Vector2(0.5f, drawn ? 0.1f : 0.5f);
            rt.anchoredPosition = at;
            for (float t = 0f; t < 0.72f && img != null; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float k = t / 0.72f, grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(k * 2.4f), 3f);
                rt.localScale = drawn
                    ? new Vector3(Mathf.Lerp(0.4f, 1.05f, grow), Mathf.Lerp(0.15f, 1f, grow) * (1f - 0.25f * k), 1f)
                    : new Vector3(Mathf.Lerp(0.3f, 1.1f, grow), Mathf.Lerp(0.15f, 0.55f, grow), 1f);
                img.color = new Color(img.color.r, img.color.g, img.color.b, k < 0.45f ? 1f : 1f - (k - 0.45f) / 0.55f);
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        IEnumerator Droplet(Vector2 at, float power)
        {
            var img = MakePanel(_jumpFx, "Drop", Resources.Load<Sprite>("Gameplay/fx_liquid_drop"), new Color(0.88f, 0.98f, 1f, 0.95f), false);
            img.raycastTarget = false;
            img.preserveAspect = true;
            float size = Random.Range(18f, 36f) * power;
            Center(img.rectTransform, new Vector2(0.5f, 0.5f), at, new Vector2(size * 0.66f, size));
            var v = new Vector2(Random.Range(-300f, 300f), Random.Range(480f, 820f)) * power;
            var p = at + new Vector2(Random.Range(-20f, 20f), 10f);
            float life = Random.Range(0.6f, 0.85f);
            for (float t = 0f; t < life && img != null; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                v.y -= 2100f * dt;
                p += v * dt;
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f + 180f);
                float k = t / life;
                img.color = new Color(0.88f, 0.98f, 1f, 0.95f * (k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f));
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        void ClearJumpFx()
        {
            if (_jumpFx != null)
                for (int c = _jumpFx.childCount - 1; c >= 0; c--) Destroy(_jumpFx.GetChild(c).gameObject);
            for (int i = 0; i < _seaSplash.Length; i++) _seaSplash[i] = Vector4.zero;
            _jumpShake = 0f;
            _tokAir.Clear();
        }
    }
}
