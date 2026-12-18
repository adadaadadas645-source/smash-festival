using UnityEngine;

namespace BoomSmash
{
    /// Beach-festival look of the 3D gameplay scene: backdrop, cannon platform and short sprite effects.
    /// Purely visual: it never adds, moves or removes a collider or rigidbody.
    public class BSGameplayArt : MonoBehaviour
    {
        const float BackdropDistance = 300f;
        const float FloorTop = 0.922f; // from the top of the screen
        const float HorizonFromTop = 0.40f; // where the far edge of the lawn is wanted on a screen that cannot show the whole picture

        static Material _ballMaterial;

        Camera _cam;
        SpriteRenderer _bg;
        SpriteRenderer _platform;
        BSCannonArt _cannon;
        Light _sun;
        Material _paint;
        float _artHorizon;
        float _artZoom;

        public static Sprite Art(string name) => Resources.Load<Sprite>("Gameplay/" + name);

        public static BSGameplayArt Create(Camera cam, BSCannon cannon)
        {
            if (cam == null) return null;
            foreach (var n in new[] { "GroundCollider", "CannonPlatform" })
            {
                var go = GameObject.Find(n);
                var r = go != null ? go.GetComponent<Renderer>() : null;
                if (r != null) r.enabled = false; // the painted plaza replaces it, the collider stays
            }

            var art = new GameObject("GameplayArt").AddComponent<BSGameplayArt>();
            art._cam = cam;
            art._bg = NewSprite(cam.transform, "Backdrop", null, -100);
            art._platform = NewSprite(cam.transform, "CannonPlatformArt", Art("prop_cannon_floor"), -50);
            art._cannon = BSCannonArt.Create(cam, cannon);
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional) art._sun = l;
            var paint = Resources.Load<Shader>("Shaders/Backdrop");
            if (paint != null && paint.isSupported) art._bg.sharedMaterial = art._paint = new Material(paint);
            art.SetLevel(0);
            return art;
        }

        public void SetLevel(int difficulty)
        {
            bool hard = difficulty > 0;
            _bg.sprite = Art(hard ? "bg_gameplay_hard" : "bg_gameplay");
            _artHorizon = 0.349f; // the far edge of the painted lawn, from the top
            _artZoom = 1f;
            if (_paint != null)
            {
                _paint.SetFloat("_Horizon", 0.651f);
                _paint.SetFloat("_Ground", hard ? 1f : 0.88f);
            }
            LightTheStage(hard);
            Layout();
        }

        /// As Royal Smash lights its table: the sun from above and to one side, so the pieces shade each other and the table;
        /// sky, horizon and ground each lend their own tone, and at sunset all of it turns warm like the picture behind.
        void LightTheStage(bool sunset)
        {
            var sun = sunset ? new Color(1f, 0.91f, 0.80f) : new Color(1f, 0.97f, 0.9f);
            // Royal Smash's ambient for a clear day and for a sunset, at the half it uses of it. As plain numbers: the shader
            // works in gamma, where a colour handed over as a colour would arrive changed.
            Shader.SetGlobalVector("_BSSun", sun);
            Shader.SetGlobalVector("_BSSky", sunset ? new Vector4(0.33f, 0.28f, 0.25f) : new Vector4(0.3f, 0.315f, 0.36f));
            Shader.SetGlobalVector("_BSHorizon", sunset ? new Vector4(0.29f, 0.23f, 0.2f) : new Vector4(0.26f, 0.25f, 0.27f));
            Shader.SetGlobalVector("_BSGround", sunset ? new Vector4(0.2f, 0.14f, 0.12f) : new Vector4(0.18f, 0.165f, 0.18f));
            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(38f, -25f, 0f);
                _sun.color = sun;
                _sun.intensity = 1.25f;
                _sun.shadows = LightShadows.Soft;
                _sun.shadowStrength = 0.65f;
                _sun.shadowBias = 0.05f;
                _sun.shadowNormalBias = 0.4f;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sunset ? new Color(0.62f, 0.50f, 0.58f) : new Color(0.60f, 0.64f, 0.74f);
            RenderSettings.ambientEquatorColor = sunset ? new Color(0.54f, 0.42f, 0.44f) : new Color(0.50f, 0.50f, 0.56f);
            RenderSettings.ambientGroundColor = sunset ? new Color(0.38f, 0.26f, 0.26f) : new Color(0.36f, 0.33f, 0.34f);
        }

        void LateUpdate() => Layout();

        void Layout()
        {
            if (_bg == null || _bg.sprite == null) return;
            float h = 2f * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float w = h * _cam.aspect;

            Vector2 art = _bg.sprite.bounds.size;
            float viewH = h * BackdropDistance, viewW = w * BackdropDistance;
            float scale = Mathf.Max(viewH / art.y * _artZoom, viewW / art.x) * 1.01f;
            float artH = art.y * scale;
            // The far edge of the lawn well above the table's, without ever uncovering an edge.
            float slack = (artH - viewH) * 0.5f;
            float y = Mathf.Clamp((0.5f - HorizonFromTop) * viewH - (0.5f - _artHorizon) * artH, -slack, slack);
            _bg.transform.localPosition = new Vector3(0f, y, BackdropDistance);
            _bg.transform.localScale = Vector3.one * scale;

            const float platformDistance = 8.2f;
            // Royal Smash's measures: 1.25 screens wide, its arch rising from behind the wheels.
            float pw = w * platformDistance * 1.25f;
            float ps = pw / _platform.sprite.bounds.size.x;
            float top = (0.5f - FloorTop) * h * platformDistance;
            _platform.transform.localPosition = new Vector3(0f, top - _platform.sprite.bounds.size.y * ps * 0.5f, platformDistance);
            _platform.transform.localScale = Vector3.one * ps;
        }

        public static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return sr;
        }

        public void ShowCannon(int which) => _cannon?.Show(which);

        /// The giant ball's blow: a wide cloud and a few smaller ones round it.
        public static void GiantCloud(Vector3 at)
        {
            BSSpriteFx.Spawn("fx_hit", at + Vector3.back * 0.6f, 1.6f, 5.2f, 0.26f, 22);
            BSSpriteFx.Spawn("fx_smoke", at + Vector3.back * 0.8f, 1.6f, 5f, 0.7f, 21, Vector3.up * 0.8f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                BSSpriteFx.Spawn("fx_smoke", at + way * 0.8f + Vector3.back, 0.8f, 2.4f, 0.6f, 20, way * 3.2f, 0.7f);
            }
        }

        /// Blue skin and glow for a freshly fired ball, and everything the cannon shows for the shot.
        public void Aim(Vector2 screenPos) => _cannon?.Aim(screenPos);

        public void ShowShot(GameObject ball, float targetZ)
        {
            BSBallView view = null;
            if (_cannon != null)
            {
                Vector3 mouth = _cannon.Fire();
                MuzzleFlash(mouth);
                // As far from the eye as its cannon stands, where the cannon is Royal Smash's 1.1 across.
                float depth = Vector3.Dot(mouth - _cam.transform.position, _cam.transform.forward) * 1.1f / _cannon.PictureWidth;
                view = BSBallView.Attach(ball, _cam, mouth, targetZ, depth);
            }
            DressBall(view != null ? view.View : ball);
            if (view != null) view.Glow();
        }

        static void DressBall(GameObject ball)
        {
            if (_ballMaterial == null)
            {
                // Painted as the pieces are, so it shines in its own colours instead of going dark with distance.
                _ballMaterial = new Material(Resources.Load<Shader>("Shaders/ItemToon")) { name = "Ball" };
                _ballMaterial.SetTexture("_BaseMap", Resources.Load<Texture2D>("Gameplay/tex_ball_skin"));
                _ballMaterial.SetTexture("_MatCapTex", Resources.Load<Texture2D>("Items/matcap_metal"));
                _ballMaterial.SetVector("_Shade", new Vector4(0.3f, 0.32f, 0.55f));
                _ballMaterial.SetFloat("_Gloss", 0.8f);
                _ballMaterial.SetFloat("_Bright", 1.15f);
            }
            foreach (var r in ball.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = _ballMaterial;
        }

        // ---------------------------------------------------------------- one-shot effects

        /// The blast, the sparks, the glint and the smoke at the mouth: Royal Smash's own pictures, sizes and times.
        void MuzzleFlash(Vector3 mouth)
        {
            float w = _cannon.PictureWidth;
            Vector3 up = _cam.transform.up;
            BSShotPuff.Spawn(_cam, "fx_shot_blast", mouth, w * 0.65f, 0.26f, 0.35f, 1.45f, 0f, 0.5f, Color.white, 20);
            BSShotPuff.Spawn(_cam, "fx_shot_spark", mouth, w * 0.85f, 0.32f, 0.3f, 1.5f, 0f, -0.7f, Color.white, 21);
            BSShotPuff.Spawn(_cam, "fx_shot_glint", mouth, w * 1.5f, 0.2f, 0.5f, 1.3f, 0f, 0f, new Color(1f, 0.95f, 0.7f, 1f), 22);
            BSShotPuff.Spawn(_cam, "fx_shot_smoke", mouth + up * (w * 0.1f), w * 0.95f, 0.68f, 0.35f, 1.6f, w * 0.32f, 0.3f, Color.white, 23);
        }

        /// A ball's blow: Royal Smash's ring, blast, sparks and dust, at its sizes and times.
        public static void Impact(Vector3 at)
        {
            at += Vector3.back * 0.6f;
            BSSpriteFx.Spawn("fx_impact_ring", at, 0.45f, 3.3f, 0.16f, 21);
            BSSpriteFx.Spawn("fx_shot_blast", at, 0.9f, 3.8f, 0.26f, 22);
            BSSpriteFx.Spawn("fx_shot_spark", at, 0.65f, 3.3f, 0.32f, 23);
            BSSpriteFx.Spawn("fx_impact_dust", at + Vector3.down * 0.15f, 0.35f, 1f, 0.5f, 20, Vector3.up * 0.5f, 0.9f);
        }

        public static void Hit(Vector3 at) =>
            BSSpriteFx.Spawn("fx_hit", at + Vector3.back * 0.6f, 0.9f, 2.6f, 0.20f, 22);

        public static void Dust(Vector3 at) =>
            BSSpriteFx.Spawn("fx_smoke", at + Vector3.back * 0.4f, 0.5f, 1.3f, 0.40f, 12, Vector3.up * 0.7f, 0.65f);
    }

    /// One picture of a shot: grows, turns, rises and fades over its time. It rides with the camera, like the cannon.
    public class BSShotPuff : MonoBehaviour
    {
        SpriteRenderer _sr;
        Vector3 _at;
        Color _tint;
        float _unit, _seconds, _from, _to, _rise, _spin, _born;

        public static void Spawn(Camera cam, string picture, Vector3 at, float width, float seconds, float from, float to, float rise, float spin, Color tint, int order)
        {
            var sprite = BSGameplayArt.Art(picture);
            if (sprite == null) return;
            var sr = BSGameplayArt.NewSprite(cam.transform, picture, sprite, order);
            var p = sr.gameObject.AddComponent<BSShotPuff>();
            p._sr = sr;
            p._at = cam.transform.InverseTransformPoint(at) + Vector3.back * 0.05f;
            p._unit = width / sprite.bounds.size.x;
            p._seconds = seconds; p._from = from; p._to = to; p._rise = rise; p._spin = spin; p._tint = tint;
            p._born = Time.time;
            p.LateUpdate();
        }

        void LateUpdate()
        {
            float t = (Time.time - _born) / _seconds;
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.localPosition = _at + Vector3.up * (_rise * t);
            transform.localRotation = Quaternion.Euler(0f, 0f, _spin * t * Mathf.Rad2Deg);
            transform.localScale = Vector3.one * (_unit * Mathf.Lerp(_from, _to, t));
            var c = _tint;
            c.a *= t < 0.25f ? 1f : 1f - (t - 0.25f) / 0.75f;
            _sr.color = c;
        }
    }

    /// A camera-facing sprite that scales, fades and removes itself.
    public class BSSpriteFx : MonoBehaviour
    {
        SpriteRenderer _sr;
        float _from, _to, _life, _t, _alpha;
        Vector3 _velocity;
        Color _first = Color.white, _last = Color.white;

        /// Its colour as it is born and as it goes.
        public void Tint(Color first, Color last)
        {
            _first = first;
            _last = last;
            Apply();
        }

        public static BSSpriteFx Spawn(string art, Vector3 at, float fromSize, float toSize, float life, int order, Vector3 velocity = default, float alpha = 1f)
        {
            var sprite = BSGameplayArt.Art(art);
            if (sprite == null) return null;
            var sr = BSGameplayArt.NewSprite(null, art, sprite, order);
            sr.transform.position = at;
            var fx = sr.gameObject.AddComponent<BSSpriteFx>();
            float unit = 1f / Mathf.Max(0.01f, sprite.bounds.size.y);
            fx._sr = sr; fx._from = fromSize * unit; fx._to = toSize * unit; fx._life = life; fx._velocity = velocity; fx._alpha = alpha;
            fx.Apply();
            return fx;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t >= _life) { Destroy(gameObject); return; }
            transform.position += _velocity * Time.deltaTime;
            Apply();
        }

        void Apply()
        {
            float k = Mathf.Clamp01(_t / _life);
            float eased = 1f - (1f - k) * (1f - k);
            transform.localScale = Vector3.one * Mathf.Lerp(_from, _to, eased);
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            Color c = Color.Lerp(_first, _last, k);
            c.a = _alpha * Mathf.Clamp01((1f - k) * 2f);
            _sr.color = c;
        }
    }
}
