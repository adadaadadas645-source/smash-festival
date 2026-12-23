using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// The festival's six obstacles, in front of the stack: shield, propeller, hammer, hanging bridge, gears and mace.
    /// They stand clear of all the pieces and the table sweep, and never touch them: they only stop balls.
    public static class BSObstacles
    {
        const int Layer = 30;

        static Transform _stage;
        static Camera _cam;
        static Bounds _stack;   // the pieces, wherever their tables take them
        static float _front;    // nothing of the level comes nearer the camera than this
        static float _pace;
        static Transform _body; // whose colliders are being made
        static bool _second;    // the second of two: one only, and nearer the camera than the first
        const float Clearance = 0.6f; // on super hard levels nothing comes down to the table's edge
        const float SecondGap = 3.6f; // the second obstacle stands this much nearer the camera, clear of the first's swing

        public static void Build(Transform stage, Camera cam, BSObstacleKind kind, List<BSLevelBlockerData> laid, List<BSTable> tables, List<BSSmashObject> items, int level,
            bool clear = false, bool second = false)
        {
            if (kind == BSObstacleKind.None || cam == null || tables.Count == 0) return;
            for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(Layer, i);
            Physics.SyncTransforms();
            _stage = stage;
            _cam = cam;
            _pace = Mathf.Lerp(1f, 1.5f, Mathf.InverseLerp(60f, 700f, level));
            _second = second;
            Measure(tables, items);
            if (clear) KeepOffTable(tables);
            if (second) _front -= SecondGap;

            if (laid != null && laid.Count > 0 && (kind == BSObstacleKind.Shield || kind == BSObstacleKind.Propeller))
            {
                foreach (var d in laid) AsLaid(kind, d);
                return;
            }
            switch (kind)
            {
                case BSObstacleKind.Shield: Shields(); break;
                case BSObstacleKind.Propeller: Propeller(); break;
                case BSObstacleKind.Hammer: Hammer(); break;
                case BSObstacleKind.Bridge: Bridge(); break;
                case BSObstacleKind.Gears: Gears(); break;
                case BSObstacleKind.Mace: Mace(); break;
            }
        }

        // ------------------------------------------------------------------ Where

        static void Measure(List<BSTable> tables, List<BSSmashObject> items)
        {
            bool any = false;
            _front = float.MaxValue;
            foreach (var t in tables) _front = Mathf.Min(_front, t.transform.position.z - BSTableSkin.DepthOf(t.Data.dim.y) * 0.5f);
            foreach (var t in tables)
                if (t.Spin != 0f)
                    _front = Mathf.Min(_front, t.transform.position.z - new Vector2(t.Data.dim.x * 0.5f + BSTableSkin.Rim, BSTableSkin.DepthOf(t.Data.dim.y) * 0.5f).magnitude);
            foreach (var o in items)
                foreach (var c in o.GetComponentsInChildren<Collider>())
                {
                    var b = c.bounds;
                    var t = o.Table;
                    if (t != null && t.Spin != 0f)
                    {
                        Vector3 axis = t.transform.position;
                        float far = new Vector2(Mathf.Max(Mathf.Abs(b.min.x - axis.x), Mathf.Abs(b.max.x - axis.x)), Mathf.Max(Mathf.Abs(b.min.z - axis.z), Mathf.Abs(b.max.z - axis.z))).magnitude;
                        _front = Mathf.Min(_front, axis.z - far);
                    }
                    _front = Mathf.Min(_front, b.min.z);
                    if (!any) { _stack = b; any = true; }
                    else _stack.Encapsulate(b);
                }
            if (!any) _stack = new Bounds(tables[0].transform.position + Vector3.up * 1.5f, new Vector3(4f, 3f, 2f));
            _front -= 0.15f;
        }

        /// Everything placed from the stack's foot starts a little higher, and over a table that rises, above its highest point:
        /// seen from the cannon no obstacle then reaches down to a table.
        static void KeepOffTable(List<BSTable> tables)
        {
            float rise = 0f;
            foreach (var t in tables) rise = Mathf.Max(rise, t.Rise);
            _stack.SetMinMax(_stack.min + Vector3.up * (Clearance + rise), Vector3.Max(_stack.max, _stack.min + Vector3.up * (Clearance + rise + 1f)));
        }

        /// A height meant at the pieces' depth, for something nearer the camera: where it is seen at the same spot.
        static float Seen(float y, float z, float fromZ)
        {
            Vector3 eye = _cam.transform.position;
            float dz = fromZ - eye.z;
            return Mathf.Abs(dz) < 0.01f ? y : eye.y + (y - eye.y) * (z - eye.z) / dz;
        }

        static float Seen(float y, float z) => Seen(y, z, _stack.center.z);

        static float ScreenTop(float z)
        {
            var ray = _cam.ViewportPointToRay(new Vector3(0.5f, 1f, 0f));
            return new Plane(Vector3.forward, new Vector3(0f, 0f, z)).Raycast(ray, out float d) ? ray.GetPoint(d).y : 14f;
        }

        static float ScreenSide(Vector3 at)
        {
            float d = _cam.transform.InverseTransformPoint(at).z;
            return d * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * _cam.aspect;
        }

        // ------------------------------------------------------------------ Parts

        static BSBlocker Root(string name, Vector3 at, string sound)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(_stage, false);
            go.transform.position = at;
            _body = go.transform;
            var b = go.AddComponent<BSBlocker>();
            b.Sound = sound;
            return b;
        }

        static Transform Node(Transform parent, string name, Vector3 at)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go.transform;
        }

        static void Box(Transform t, Vector3 size, Vector3 center = default)
        {
            var c = t.gameObject.AddComponent<BoxCollider>();
            c.size = size;
            c.center = center;
        }

        static Transform Picture(Transform parent, string art, float width, int order, Vector3 at)
        {
            var sr = BSGameplayArt.NewSprite(parent, art, BSGameplayArt.Art(art), order);
            sr.transform.localPosition = at;
            sr.transform.localScale = Vector3.one * (width / sr.sprite.bounds.size.x);
            return sr.transform;
        }

        static float Shape(string art)
        {
            var s = BSGameplayArt.Art(art).bounds.size;
            return s.y / s.x;
        }

        static Material Gold => BSTableSkin.Plain("gold", new Color(1f, 0.74f, 0.20f));

        /// The striped pole that holds it, from beyond the screen's side (−1 left, 1 right) or, with 0, from above it.
        static void Pole(Transform root, int side, float travel)
        {
            const float radius = 0.11f, tile = 1.6f;
            Vector3 at = root.position;
            float length = side == 0 ? ScreenTop(at.z) - at.y + travel + 2f : ScreenSide(at) + Mathf.Abs(at.x) + travel + 2f;
            var pole = BSTableSkin.Round(root, "Pole", radius, length, BSTableSkin.Skin("pole", new Vector2(1f, Mathf.Round(length / tile)), 0.4f), 0f);
            pole.localRotation = side == 0 ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f);
            pole.localPosition = (side == 0 ? Vector3.up : Vector3.right * side) * (length * 0.5f) + Vector3.forward * 0.22f;
        }

        // ------------------------------------------------------------------ As the level file lays them

        /// Where the old striped planks were, moving as they moved.
        static void AsLaid(BSObstacleKind kind, BSLevelBlockerData d)
        {
            float z = Mathf.Min(d.initZ, _front - 1.1f);
            Vector3 a = new Vector3(d.minPos.x, Seen(d.minPos.y, z, d.initZ), z), b = new Vector3(d.maxPos.x, Seen(d.maxPos.y, z, d.initZ), z);
            bool goes = d.posHalfCycleDuration > 0.01f && (b - a).sqrMagnitude > 0.01f;
            // No obstacle stands still (Dec 23 2026, on the owner's word): a shield the level file leaves standing goes to and
            // fro along its own path, or, with none, from its place across the stack's middle; always in front of the stack.
            float still = 0f;
            if (!goes && kind == BSObstacleKind.Shield)
            {
                if ((b - a).sqrMagnitude <= 0.01f) b = new Vector3(2f * _stack.center.x - a.x, a.y, a.z);
                if (Mathf.Abs(b.x - a.x) < 1f) b.x = a.x + (a.x > _stack.center.x ? -1f : 1f) * Mathf.Max(1f, _stack.extents.x);
                goes = true;
                still = 2f;
            }
            // Not under the table, nor up where the shots are counted.
            float low = Seen(_stack.min.y + 0.8f, z), top = ScreenTop(z) - 3f;
            a.y = Mathf.Clamp(a.y, low, Mathf.Max(low, top));
            b.y = Mathf.Clamp(b.y, low, Mathf.Max(low, top));
            BSBlocker m;
            if (kind == BSObstacleKind.Propeller)
                m = MakePropeller(a, Mathf.Clamp(d.width * 1.1f, 2.5f, 3.6f), Mathf.Abs(d.rotInSecEuler) > 0.01f ? -Mathf.Clamp(d.rotInSecEuler, -130f, 130f) : -70f);
            else
                m = MakeShield(a, Mathf.Clamp(d.width * 0.8f, 2f, 2.8f));
            if (goes)
            {
                m.From = a;
                m.To = b;
                m.HalfCycle = Mathf.Max(1.3f, (still > 0f ? still / _pace : d.posHalfCycleDuration) * 1.2f);
                m.Phase = Mathf.Clamp01(d.startNormalized);
            }
            bool upright = kind == BSObstacleKind.Propeller || Mathf.Abs(b.y - a.y) > Mathf.Abs(b.x - a.x);
            Pole(m.transform, upright ? 0 : a.x + b.x > 0.1f ? 1 : -1, (b - a).magnitude);
            m.Place();
        }

        // ------------------------------------------------------------------ Shield

        static BSBlocker MakeShield(Vector3 at, float width)
        {
            var m = Root("Shield", at, "propellerHit");
            float h = width * Shape("prop_shield");
            Picture(m.transform, "prop_shield", width, 2, Vector3.zero);
            Box(m.transform, new Vector3(width * 0.9f, h * 0.62f, 0.3f), new Vector3(0f, h * 0.13f, 0f));
            Box(m.transform, new Vector3(width * 0.5f, h * 0.9f, 0.3f));
            return m;
        }

        static void Shields()
        {
            float h = Mathf.Clamp(_stack.size.y * 0.45f, 2.3f, 3.2f), w = h / Shape("prop_shield"); // never small beside the stack
            // Two on a tall stack, from opposite sides and out of step.
            int count = _stack.size.y >= 7.5f && !_second ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                float z = _front - 1f - i * 0.5f, y = Seen(_stack.min.y + h * 0.55f + i * Mathf.Max(h * 1.15f, _stack.size.y * 0.45f), z);
                float span = Mathf.Max(1f, _stack.extents.x - w * 0.25f);
                Vector3 mid = new Vector3(_stack.center.x, y, z);
                var m = MakeShield(mid, w);
                m.From = mid + Vector3.left * span;
                m.To = mid + Vector3.right * span;
                m.HalfCycle = 2.5f / _pace;
                m.Phase = i * 0.5f;
                Pole(m.transform, i == 0 ? -1 : 1, span);
                m.Place();
            }
        }

        // ------------------------------------------------------------------ Propeller

        static BSBlocker MakePropeller(Vector3 at, float half, float spin)
        {
            var m = Root("Propeller", at, "propellerHit");
            var turn = Node(m.transform, "Turn", Vector3.zero);
            float hub = Mathf.Clamp(half * 0.17f, 0.28f, 0.46f), len = half - hub * 0.5f, tall = len * Shape("prop_blade");
            for (int i = 0; i < 2; i++)
            {
                var blade = Node(turn, "Blade", Vector3.zero);
                blade.localRotation = Quaternion.Euler(0f, 0f, i * 180f);
                Picture(blade, "prop_blade", len, 2, new Vector3(hub * 0.5f + len * 0.5f, 0f, 0f));
                Box(blade, new Vector3(len * 0.96f, tall * 0.72f, 0.3f), new Vector3(hub * 0.5f + len * 0.52f, 0f, 0f));
            }
            BSTableSkin.Lying(turn, "Hub", hub, 0.3f, Gold, -0.05f);
            BSTableSkin.Lying(turn, "Cap", hub * 0.8f, 0.04f, BSTableSkin.Skin("hammer_face", Vector2.one, 0.4f), -0.21f);
            m.Turning = new[] { turn };
            m.TurnSpeed = new[] { spin };
            return m;
        }

        static void Propeller()
        {
            float half = Mathf.Clamp(Mathf.Max(_stack.extents.x * 1.05f, _stack.size.y * 0.4f), 2.5f, 3.8f), z = _front - 1.2f; // a narrow stack still gets a big one
            var m = MakePropeller(new Vector3(_stack.center.x, Seen(_stack.min.y + Mathf.Max(half * 0.75f, _stack.size.y * 0.5f), z), z), half, -70f * _pace);
            Pole(m.transform, 0, 0f);
        }

        // ------------------------------------------------------------------ Hanging things

        /// A hinge above the screen; what hangs from it reaches down to `y` and swings `reach` to each side.
        static BSBlocker Hinge(string name, float y, float z, float reach, float period, out float length)
        {
            float top = Mathf.Max(_stack.max.y + 4f, ScreenTop(z) + 2f);
            length = top - y;
            var m = Root(name, new Vector3(_stack.center.x, top, z), "hammerHit");
            m.Swing = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(reach / length, 0.05f, 0.6f)) * Mathf.Rad2Deg, 6f, 30f);
            m.Period = period / _pace;
            return m;
        }

        static void Hammer()
        {
            const float radius = 0.78f, across = 2.3f;
            float z = _front - 2f, y = Seen(_stack.min.y + Mathf.Max(radius + 0.35f, _stack.size.y * 0.42f), z);
            var m = Hinge("Hammer", y, z, Mathf.Clamp(_stack.extents.x + 0.3f, 1.4f, 3.8f), 3.4f, out float length);
            m.Whoosh = true;
            BSTableSkin.Round(m.transform, "Handle", 0.13f, length, BSTableSkin.Skin("pole", new Vector2(1f, Mathf.Round(length / 1.8f)), 0.4f), -length * 0.5f);
            var head = Node(m.transform, "Head", new Vector3(0f, -length, 0f));
            // Turned a little, so its starred end is seen.
            head.localRotation = Quaternion.Euler(0f, 32f, 0f);
            Round(head, "Drum", radius, across, "hammer", new Vector2(1f, 1f));
            for (int e = -1; e <= 1; e += 2)
            {
                var face = BSTableSkin.Round(head, "Face", radius * 0.97f, 0.06f, BSTableSkin.Skin("hammer_face", Vector2.one, 0.4f), 0f);
                face.localPosition = new Vector3(e * (across * 0.5f + 0.02f), 0f, 0f);
                // Its flat end outwards, the star upright.
                face.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right * e);
            }
            BSTableSkin.Round(m.transform, "Collar", 0.26f, 0.22f, Gold, -length + radius + 0.06f);
            Box(head, new Vector3(across, radius * 1.8f, radius * 1.8f));
            var grip = Node(m.transform, "Grip", new Vector3(0f, -length * 0.5f, 0f));
            Box(grip, new Vector3(0.26f, length, 0.26f));
            m.Place();
        }

        static void Round(Transform parent, string name, float radius, float length, string skin, Vector2 tiles)
        {
            var drum = BSTableSkin.Round(parent, name, radius, length, BSTableSkin.Skin(skin, tiles, 0.4f), 0f);
            drum.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        /// A chain from the hinge's height down to `bottom`.
        static void Chain(Transform root, float x, float bottom, float width, float z)
        {
            float length = -bottom;
            var tex = BSGameplayArt.Art("prop_chain").texture;
            var sr = BSGameplayArt.NewSprite(root, "Chain", Links(tex), 1);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1f, length / width);
            sr.transform.localScale = Vector3.one * width;
            sr.transform.localPosition = new Vector3(x, bottom * 0.5f, z);
            var hit = Node(root, "Links", new Vector3(x, bottom * 0.5f, 0f));
            Box(hit, new Vector3(width * 0.8f, length, 0.25f));
        }

        static Sprite _links;

        static Sprite Links(Texture2D tex)
        {
            if (_links == null) _links = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width, 0, SpriteMeshType.FullRect);
            return _links;
        }

        static void Bridge()
        {
            float w = Mathf.Clamp(_stack.size.x * 0.58f, 2.4f, 4f), h = w * Shape("prop_bridge"), z = _front - 1.2f;
            float y = Seen(_stack.min.y + h * 0.5f + _stack.size.y * 0.25f, z);
            var m = Hinge("Bridge", y, z, Mathf.Max(1.3f, _stack.size.x * 0.38f), 4.6f, out float length);
            var plank = Node(m.transform, "Plank", new Vector3(0f, -length, 0f));
            Picture(plank, "prop_bridge", w, 2, Vector3.zero);
            Box(plank, new Vector3(w * 0.97f, h * 0.94f, 0.3f));
            for (int side = -1; side <= 1; side += 2) Chain(m.transform, side * w * 0.355f, -length + h * 0.46f, 0.36f, 0.06f);
            m.Place();
        }

        static void Mace()
        {
            float r = Mathf.Clamp(Mathf.Max(_stack.size.x * 0.16f, _stack.size.y * 0.12f), 0.9f, 1.35f), z = _front - r * 1.5f - 0.3f;
            float y = Seen(_stack.min.y + Mathf.Max(r * 1.4f, _stack.size.y * 0.45f), z);
            float reach = Mathf.Min(Mathf.Max(1.3f, _stack.extents.x * 0.9f), ScreenSide(new Vector3(0f, y, z)) - r * 1.3f);
            var m = Hinge("Mace", y, z, reach, 3.8f, out float length);
            m.Whoosh = true;
            var ball = Node(m.transform, "Ball", new Vector3(0f, -length, 0f));
            var iron = BSTableSkin.Part(ball, "Iron", Globe(), Vector3.zero);
            iron.transform.localScale = Vector3.one * r;
            iron.sharedMaterial = BSTableSkin.Skin("mace", Vector2.one, 0.5f);
            // Gold points all round it, but none over the jewelled cross that faces the player.
            var spike = Cone(r * 0.17f, r * 0.46f);
            const int spikes = 26;
            for (int i = 0; i < spikes; i++)
            {
                float up = 1f - 2f * (i + 0.5f) / spikes, ring = Mathf.Sqrt(1f - up * up), a = i * 2.39996f;
                var dir = new Vector3(Mathf.Cos(a) * ring, up, Mathf.Sin(a) * ring);
                if (dir.z < -0.5f && Mathf.Min(Mathf.Abs(dir.x), Mathf.Abs(dir.y)) < 0.2f) continue;
                var s = BSTableSkin.Part(ball, "Spike", spike, dir * (r * 0.96f));
                s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                s.sharedMaterial = Gold;
            }
            ball.gameObject.AddComponent<SphereCollider>().radius = r * 1.12f;
            Chain(m.transform, 0f, -length + r * 0.9f, 0.44f, 0f);
            m.Place();
        }

        // ------------------------------------------------------------------ Gears

        static void Gears()
        {
            const int teeth = 12;
            float r = Mathf.Clamp(_stack.size.x * 0.17f, 0.85f, 1.35f), z = _front - 1.2f;
            float lift = Mathf.Clamp(_stack.size.y * 0.4f, 1.1f, 2.6f), low = Seen(_stack.min.y + r * 1.2f, z), pitch = r * 2.16f;
            var m = Root("Gears", new Vector3(_stack.center.x, low, z), "propellerHit");
            var wheels = new Transform[2];
            var tooth = BSBlockMesh.Rounded(new Vector3(r * 0.30f, r * 0.34f, 0.28f), 0.06f);
            for (int i = 0; i < 2; i++)
            {
                var place = Node(m.transform, "Gear", new Vector3((i - 0.5f) * pitch, 0f, 0f));
                Pole(place, 0, lift);
                var g = wheels[i] = Node(place, "Turn", Vector3.zero);
                // The second half a tooth on, so their teeth mesh.
                g.localRotation = Quaternion.Euler(0f, 0f, i * 180f / teeth);
                Picture(g, "prop_gear", r * 1.96f, 2, new Vector3(0f, 0f, -0.15f));
                for (int k = 0; k < teeth; k++)
                {
                    var way = Quaternion.Euler(0f, 0f, k * 360f / teeth);
                    var t = BSTableSkin.Part(g, "Tooth", tooth, way * Vector3.up * (r * 0.98f));
                    t.transform.localRotation = way;
                    t.sharedMaterials = new[] { Gold, Gold, Gold };
                }
                var c = g.gameObject.AddComponent<CapsuleCollider>();
                c.direction = 2;
                c.radius = r * 1.04f;
                c.height = 0.1f;
            }
            m.Turning = wheels;
            m.TurnSpeed = new[] { -50f * _pace, 50f * _pace };
            // Up and down together on their poles.
            m.From = m.transform.position;
            m.To = m.From + Vector3.up * lift;
            m.HalfCycle = 2.6f / _pace;
            m.Place();
        }

        // ------------------------------------------------------------------ Shapes

        static Mesh _globe;

        /// A ball of radius one, its picture wrapped once round with the middle towards the camera.
        static Mesh Globe()
        {
            if (_globe != null) return _globe;
            const int across = 48, up = 24;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= across; i++)
                {
                    float a = (i / (float)across - 0.5f) * Mathf.PI * 2f, b = (j / (float)up - 0.5f) * Mathf.PI;
                    v.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), -Mathf.Cos(a) * Mathf.Cos(b)));
                    uv.Add(new Vector2(i / (float)across, j / (float)up));
                    if (i == across || j == up) continue;
                    int k = j * (across + 1) + i;
                    t.AddRange(new[] { k, k + across + 1, k + 1, k + 1, k + across + 1, k + across + 2 });
                }
            _globe = new Mesh { name = "Globe" };
            _globe.SetVertices(v);
            _globe.SetNormals(v);
            _globe.SetUVs(0, uv);
            _globe.SetTriangles(t, 0);
            return _globe;
        }

        static readonly Dictionary<string, Mesh> Cones = new Dictionary<string, Mesh>();

        static Mesh Cone(float radius, float height)
        {
            string key = $"{radius:F2}|{height:F2}";
            if (Cones.TryGetValue(key, out var m) && m != null) return m;
            const int n = 16;
            var v = new List<Vector3>();
            var no = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var normal = (d * height + Vector3.up * radius).normalized;
                v.Add(d * radius);
                v.Add(Vector3.up * height);
                no.Add(normal);
                no.Add(normal);
                uv.Add(new Vector2(i / (float)n, 0f));
                uv.Add(new Vector2(i / (float)n, 1f));
                if (i < n) t.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 2 });
            }
            m = new Mesh { name = "Cone" };
            m.SetVertices(v);
            m.SetNormals(no);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            Cones[key] = m;
            return m;
        }
    }
}
