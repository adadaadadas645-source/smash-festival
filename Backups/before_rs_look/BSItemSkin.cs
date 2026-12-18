using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// What a piece looks like: for each kind of piece in the levels, Royal Smash's own piece of that kind, one look each,
    /// whatever its size, so that the player learns by sight what each one takes to fall.
    /// Picture only: the piece's collider, weight and way of breaking stay those of its prefab.
    public static class BSItemSkin
    {
        enum Look { Can, Box, Wood, Stone, Ice, Jar }

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static readonly string[] Jams = { "blue", "pink", "yellow", "red", "orange", "purple" };
        static Shader _shader;

        public static void Dress(GameObject go, int type, Vector3Int cells)
        {
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/ItemToon");
            if (_shader == null || !_shader.isSupported || !Knows(type)) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            cells = Vector3Int.Max(cells, Vector3Int.one);
            var skin = new GameObject("Skin").transform;
            skin.SetParent(go.transform, false);
            var s = go.transform.localScale;
            skin.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

            if (type == 2) Part(skin, Cone(cells.x * 0.5f - 0.02f, cells.y - 0.01f), Picture("cone_side", Look.Can, 0.7f));
            else if (type == 3 || type == 21 || type == 41 || type == 61) Block(skin, type, cells);
            else Round(skin, type, cells);
            SetDown(skin, type, cells);
        }

        /// Set down by hand, not printed: each piece stands a little turned and a little nearer or further than the next, so
        /// its sides and edges show. Always the same for the same place. Only the look: the body stays square.
        static void SetDown(Transform skin, int type, Vector3Int cells)
        {
            var at = skin.parent.localPosition;
            float n = Mathf.Sin(at.x * 12.9898f + at.y * 78.233f + at.z * 37.719f) * 43758.5453f;
            float a = Mathf.Repeat(n, 1f) * 2f - 1f, b = Mathf.Repeat(n * 7.31f, 1f) * 2f - 1f;
            a = Mathf.Sign(a) * Mathf.Lerp(0.45f, 1f, Mathf.Abs(a));
            bool round = type == 1 || type == 2 || type == 22 || type == 42 || type == 62 || type >= 11 && type <= 16;
            bool upright = cells.x == 1 && cells.z == 1 && Mathf.Abs(skin.parent.up.y) > 0.9f;
            float turn = round ? (upright ? 14f : 0f) : 5f / Mathf.Max(1, Mathf.Max(cells.x, cells.z));
            skin.localRotation = Quaternion.Euler(0f, a * turn, 0f) * skin.localRotation;
            if (!round) skin.localPosition = new Vector3(0f, 0f, b * 0.035f);
        }

        static bool Knows(int type) => type >= 1 && type <= 3 || type >= 11 && type <= 16 || type == 21 || type == 22 || type == 41 || type == 42 || type == 61 || type == 62;

        static void Block(Transform skin, int type, Vector3Int c)
        {
            float edge = type == 3 ? 0.17f : type == 61 ? 0.12f : 0.09f;
            var mesh = BSBlockMesh.Rounded(new Vector3(c.x - 0.03f, c.y - 0.01f, c.z - 0.03f), edge, 3);
            // Top and bottom, front and back, the two ends: each wears the picture of its own measure.
            Part(skin, mesh, Face(type, c.x, c.z, c, false), Face(type, c.x, c.y, c, true), Face(type, c.z, c.y, c, true));
        }

        static Material Face(int type, int w, int h, Vector3Int c, bool front)
        {
            string cells = $"{w}x{h}";
            switch (type)
            {
                case 3: return front ? Picture("box_" + cells, Look.Box, 0.6f) : Paint("box_side", new Color32(0xF2, 0xB0, 0x1C, 255), Look.Box, 0.55f);
                case 21: return Picture("stone", Look.Stone, 0.3f, w, h);
                case 41: return Picture(w == 1 && h == 1 && c.x * c.y * c.z > 1 ? "wood_end" : "wood_" + cells, Look.Wood, 0.3f);
                default: return Picture("ice_" + cells, Look.Ice, 0.9f);
            }
        }

        static void Round(Transform skin, int type, Vector3Int c)
        {
            int length = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
            if (c.x > 1) skin.localRotation = Quaternion.Euler(0f, 0f, 90f);
            else if (c.z > 1) skin.localRotation = Quaternion.Euler(-90f, 0f, 0f); // its round end upright to the player

            switch (type)
            {
                case 1:
                    Part(skin, Can(0.49f, length - 0.01f, 0.13f), Picture("can_side_" + Mathf.Min(length, 5), Look.Can, 0.62f), Picture("can_top", Look.Can, 0.66f));
                    return;
                case 22:
                    Part(skin, Can(0.49f, length - 0.01f, 0.13f), Picture("column_side", Look.Stone, 0.78f, 1, length), Picture("column_top", Look.Stone, 0.78f));
                    return;
                case 42:
                    Part(skin, Can(0.49f, length - 0.01f, 0.09f), Picture("log_side", Look.Wood, 0.3f, 1, length), Picture("log_top", Look.Wood, 0.25f));
                    return;
                case 62:
                    Part(skin, Can(0.49f, length - 0.01f, 0.13f), Picture("icecol_side", Look.Ice, 0.92f, 1, length), Picture("icecol_top", Look.Ice, 0.95f));
                    return;
            }
            // A jam jar: glossy glass in its jam's colour, a checked cloth tied over the top.
            const float cloth = 0.2f;
            var glass = Picture("jar_" + Jams[type - 11] + (length > 1 ? "_" + Mathf.Min(length, 3) : ""), Look.Jar, 0.92f);
            Part(skin, Can(0.488f, length - 0.01f, 0.14f), glass, glass);
            var lid = Part(skin, Can(0.498f, cloth, 0.04f), Picture("jar_cloth_side", Look.Box, 0.4f), Picture("jar_cloth_top", Look.Box, 0.4f));
            lid.localPosition = new Vector3(0f, length * 0.5f - cloth * 0.5f + 0.005f, 0f);
        }

        /// What flies from a bursting jar: its jam, its glass, its cloth.
        public static Material Jam(int which, Color colour) => Paint("jam_" + which, colour, Look.Jar, 0.95f);
        public static Material Glass() => Paint("jar_glass", new Color(0.86f, 0.95f, 1f), Look.Ice, 0.98f);
        public static Material Cloth() => Picture("jar_cloth_top", Look.Box, 0.4f);

        /// A firework rocket, as on its button: a striped body, a red cap and fins, a wooden stick. Its nose up, its middle at the origin.
        public static Transform Rocket(Transform parent)
        {
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/ItemToon");
            var r = new GameObject("Rocket").transform;
            r.SetParent(parent, false);
            if (!Materials.TryGetValue("rocket", out var stripes) || stripes == null)
            {
                stripes = Make("rocket", Look.Box, 0.7f);
                stripes.SetTexture("_BaseMap", Stripes());
            }
            var red = Paint("rocket_red", new Color32(0xE8, 0x1C, 0x22, 255), Look.Box, 0.85f);
            var wood = Paint("rocket_wood", new Color32(0xE0, 0x9A, 0x48, 255), Look.Wood, 0.3f);
            Part(r, Can(0.36f, 1.15f, 0.05f), stripes, red);
            Part(r, Cone(0.5f, 0.85f), red).localPosition = new Vector3(0f, 0.95f, 0f);
            Part(r, Can(0.07f, 0.75f, 0.02f), wood, wood).localPosition = new Vector3(0f, -0.9f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var turn = Quaternion.Euler(0f, 90f + i * 120f, 0f);
                var fin = Part(r, BSBlockMesh.Rounded(new Vector3(0.1f, 0.6f, 0.3f), 0.045f, 3), red, red, red);
                fin.localPosition = turn * new Vector3(0f, -0.5f, 0.42f);
                fin.localRotation = turn * Quaternion.Euler(-16f, 0f, 0f);
            }
            return r;
        }

        static Texture2D Stripes()
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var px = new Color32[n * n];
            Color white = new Color(0.97f, 0.97f, 1f), blue = new Color(0.1f, 0.4f, 0.95f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float f = Mathf.Repeat((x * 2f + y * 2f) / n, 1f), edge = Mathf.Abs(f - 0.5f) - 0.25f;
                    px[y * n + x] = Color.Lerp(white, blue, Mathf.Clamp01(0.5f + edge * 60f));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Transform Part(Transform parent, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }

        // ---------------------------------------------------------------- materials: Royal Smash's recipes

        static Material Picture(string art, Look look, float gloss, int across = 1, int up = 1)
        {
            string key = $"{art}|{across}|{up}";
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = Make(key, look, gloss);
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Items/" + art));
            m.SetTextureScale("_BaseMap", new Vector2(across, up));
            if (art.EndsWith("_side") || art.Contains("_side_") || art.EndsWith("_top") || art.StartsWith("jar_"))
            {
                m.SetFloat("_Round", 1f);
                m.SetFloat("_Sheen", 0f); // painted light is for flat faces; down a log it showed as a band on every cell
            }
            return m;
        }

        static Material Paint(string key, Color colour, Look look, float gloss)
        {
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/ItemToon");
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = Make(key, look, gloss);
            m.SetColor("_BaseColor", colour);
            return m;
        }

        static Material Make(string key, Look look, float gloss)
        {
            var m = new Material(_shader) { name = "Item " + key };
            m.SetFloat("_Gloss", gloss);
            switch (look)
            {
                case Look.Can: Set(m, "metal", 0.35f, new Vector4(1.6f, 1.6f, 1.6f, 0.18f), 3f, new Vector4(0.29f, 0.306f, 0.51f), 0.55f); break;
                case Look.Wood: Set(m, "lacquer", 0.2f, new Vector4(1.4f, 1.3f, 1.1f, 0.16f), 3f, new Vector4(0.643f, 0.231f, 0f), 0.4f); break;
                case Look.Stone: Set(m, "lacquer", 0.3f, new Vector4(0.8f, 0.8f, 0.85f, 0.22f), 3f, new Vector4(0.172f, 0.212f, 0.278f), 0.5f); break;
                case Look.Ice:
                    Set(m, "glass", 0.3f, new Vector4(0.8f, 1.2f, 1.5f, 0.3f), 2.5f, new Vector4(0.2f, 0.32f, 0.55f), 0.5f);
                    m.SetTexture("_SparkleTex", Resources.Load<Texture2D>("Items/sparkle_noise"));
                    m.SetFloat("_Sparkle", 0.6f);
                    break;
                default: Set(m, "metal", 0.4f, new Vector4(1.5f, 1.5f, 1.5f, 0.22f), 2.5f, new Vector4(0.35f, 0.3f, 0.55f), 0.5f); break;
            }
            m.SetFloat("_Bright", 0.86f);
            if (look == Look.Wood) m.SetFloat("_Vivid", 1.08f);
            m.SetFloat("_Edge", 0.3f);
            if (look == Look.Ice) { m.SetFloat("_Relief", 0.7f); m.SetFloat("_Vivid", 1.15f); m.SetColor("_BaseColor", new Color(0.86f, 0.91f, 1f)); }
            m.SetFloat("_Sheen", look == Look.Wood || look == Look.Stone || look == Look.Box || look == Look.Ice ? 0.3f : 0f);
            return Materials[key] = m;
        }

        static void Set(Material m, string cap, float strength, Vector4 rim, float rimPower, Vector4 shade, float shadeStrength)
        {
            m.SetTexture("_MatCapTex", Resources.Load<Texture2D>("Items/matcap_" + cap));
            m.SetFloat("_MatCap", strength);
            m.SetVector("_Rim", rim);
            m.SetFloat("_RimPower", rimPower);
            m.SetVector("_Shade", shade);
            m.SetFloat("_ShadeStrength", shadeStrength);
        }

        // ---------------------------------------------------------------- shapes

        const int Segments = 32;

        /// A tin with soft shoulders: its side wrapped once by its picture, its two ends.
        static Mesh Can(float radius, float height, float corner)
        {
            string key = $"can|{radius:F3}|{height:F3}|{corner:F3}";
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;
            float h = height * 0.5f;
            const int arc = 4;
            var outline = new List<Vector2>();
            var facing = new List<Vector2>();
            for (int end = 0; end < 2; end++)
                for (int i = 0; i <= arc; i++)
                {
                    float a = (end - 1 + i / (float)arc) * Mathf.PI * 0.5f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    facing.Add(dir);
                    outline.Add(new Vector2(radius - corner, end == 0 ? corner - h : h - corner) + dir * corner);
                }
            var along = new float[outline.Count];
            for (int i = 1; i < along.Length; i++) along[i] = along[i - 1] + Vector2.Distance(outline[i], outline[i - 1]);

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var side = new List<int>();
            var ends = new List<int>();
            int rings = outline.Count;
            for (int s = 0; s <= Segments; s++)
            {
                float t = s / (float)Segments, x = Mathf.Cos(t * Mathf.PI * 2f), z = Mathf.Sin(t * Mathf.PI * 2f);
                for (int i = 0; i < rings; i++)
                {
                    verts.Add(new Vector3(outline[i].x * x, outline[i].y, outline[i].x * z));
                    normals.Add(new Vector3(facing[i].x * x, facing[i].y, facing[i].x * z));
                    uvs.Add(new Vector2(t, along[i] / along[rings - 1]));
                    if (s == Segments || i == rings - 1) continue;
                    int a = s * rings + i, b = a + 1, c = a + rings, d = c + 1;
                    side.AddRange(new[] { a, b, c, b, d, c });
                }
            }
            Disc(verts, normals, uvs, ends, h, radius - corner, radius, true);
            Disc(verts, normals, uvs, ends, -h, radius - corner, radius, false);
            return Keep(key, verts, normals, uvs, side, ends);
        }

        static Mesh Cone(float radius, float height)
        {
            string key = $"cone|{radius:F3}|{height:F3}";
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;
            float h = height * 0.5f;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var side = new List<int>();
            for (int s = 0; s <= Segments; s++)
            {
                float t = s / (float)Segments;
                var dir = new Vector3(Mathf.Cos(t * Mathf.PI * 2f), 0f, Mathf.Sin(t * Mathf.PI * 2f));
                var normal = new Vector3(dir.x * height, radius, dir.z * height).normalized;
                verts.Add(dir * radius + Vector3.down * h);
                verts.Add(Vector3.up * h);
                normals.Add(normal);
                normals.Add(normal);
                uvs.Add(new Vector2(t, 0f));
                uvs.Add(new Vector2(t, 1f));
                if (s < Segments) side.AddRange(new[] { 2 * s, 2 * s + 1, 2 * s + 2 });
            }
            Disc(verts, normals, uvs, side, -h, radius, radius, false);
            return Keep(key, verts, normals, uvs, side, null);
        }

        static void Disc(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris, float y, float radius, float whole, bool up)
        {
            int centre = verts.Count;
            for (int s = -1; s <= Segments; s++)
            {
                float a = s / (float)Segments * Mathf.PI * 2f, r = s < 0 ? 0f : radius;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                verts.Add(new Vector3(x, y, z));
                normals.Add(up ? Vector3.up : Vector3.down);
                uvs.Add(new Vector2(0.5f + x / (2f * whole), 0.5f + z / (2f * whole)));
                if (s < 0 || s == Segments) continue;
                tris.Add(centre);
                tris.Add(centre + (up ? 2 : 1) + s);
                tris.Add(centre + (up ? 1 : 2) + s);
            }
        }

        static Mesh Keep(string key, List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> first, List<int> second)
        {
            var mesh = new Mesh { name = "Item " + key, subMeshCount = second == null ? 1 : 2 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(first, 0);
            if (second != null) mesh.SetTriangles(second, 1);
            mesh.RecalculateBounds();
            return Meshes[key] = mesh;
        }
    }
}
