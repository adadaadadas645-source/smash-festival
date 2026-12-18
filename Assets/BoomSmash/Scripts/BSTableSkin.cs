using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// What a table looks like: Royal Smash's solid table in this game's blue. A thick slab with a banded edge, a round
    /// column on a round foot, and a patch of ground under it. It never touches the table's collider or place.
    public class BSTableSkin : MonoBehaviour
    {
        /// The painted top shows this much round the stack; the surface pieces stand on and fall from is unchanged.
        public const float Rim = 0.32f;
        /// As deep as Royal Smash paints it; any deeper and the top reads as a slope.
        public static float DepthOf(float plan) => Mathf.Max(1f, plan) + 0.6f;

        const float Thick = 0.46f;
        const float GroundY = -2.35f; // painted plaza level under the table
        const float WoodTile = 1.1f, BandTile = Thick * 8f;
        const float GroundWidth = 5.4f;

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        Transform _ground, _shade, _footShade;
        float _shadeWidth;
        static Sprite _soft;
        Camera _cam;
        float _groundScale;

        Transform _stand, _middle;
        float _wheelR, _restTop;

        public void Build(float width, float depth, BSTable table)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            width += 0.12f + Rim * 2f;
            depth = DepthOf(depth);

            var slab = Part(transform, "Slab", BSBlockMesh.Rounded(new Vector3(width, Thick, depth), 0.07f), new Vector3(0f, -Thick * 0.5f + 0.004f, 0f));
            slab.sharedMaterials = new[]
            {
                Skin("table_top", new Vector2(width / WoodTile, depth / WoodTile), 0.35f),
                Skin("table_front", new Vector2(Mathf.Max(1f, Mathf.Round(width / BandTile * 2f) / 2f), 1f), 0.3f),
                Skin("table_front", new Vector2(Mathf.Max(0.5f, Mathf.Round(depth / BandTile * 2f) / 2f), 1f), 0.3f),
            };

            if (table.Wagon)
            {
                BuildWagon(width, depth);
                return;
            }
            // The stand is no part of the top: it and the ground under it stay put however the top slides, turns or rises.
            var stand = _stand = new GameObject("Stand").transform;
            stand.SetParent(transform.parent, false);
            stand.SetPositionAndRotation(new Vector3(transform.position.x + (table.SideTravel.x + table.SideTravel.y) * 0.5f, GroundY, transform.position.z), Quaternion.identity);
            float top = transform.position.y - Thick - GroundY;
            float length = Mathf.Max(0.5f, top);
            _restTop = top;
            var gold = Plain("gold", new Color(1f, 0.74f, 0.20f));
            float sideways = table.SideTravel.y - table.SideTravel.x;
            if (sideways > 0f)
            {
                // The rail it slides along, always under the top.
                const float railH = 0.16f;
                top -= railH;
                length -= railH;
                var rail = Part(stand, "Rail", BSBlockMesh.Rounded(new Vector3(Mathf.Clamp(width - sideways - 0.3f, 1.3f, 3.6f), railH, 0.7f), 0.07f), new Vector3(0f, top + railH * 0.5f, 0f));
                rail.sharedMaterials = new[] { gold, gold, gold };
            }
            Round(stand, "Column", 0.36f, length, Skin("table_column", new Vector2(2f, length / (Mathf.PI * 0.36f)), 0.3f), length * 0.5f);
            Round(stand, "Collar", 0.50f, 0.16f, gold, top - 0.08f);
            if (table.Rise > 0f) BuildLift(stand, top, table.Rise, gold);
            Round(stand, "Band", 0.42f, 0.12f, gold, 0.75f);
            Round(stand, "FootRing", 1.15f, 0.16f, Skin("table_base_side", new Vector2(8f, 1f), 0.3f), 0.08f);
            Round(stand, "FootRingTop", 1.14f, 0.01f, Skin("table_base_top", Vector2.one, 0.3f), 0.165f);
            Round(stand, "Foot", 0.92f, 0.34f, Skin("table_foot_side", new Vector2(3f, 1f), 0.3f), 0.33f);
            Round(stand, "FootTop", 0.90f, 0.01f, Skin("table_foot", Vector2.one, 0.3f), 0.505f);

            LayGround(stand, width);
        }

        void LayGround(Transform stand, float width)
        {
            var patch = BSGameplayArt.NewSprite(stand, "Ground", BSGameplayArt.Art("prop_table_ground"), -30);
            _ground = patch.transform;
            _groundScale = GroundWidth / patch.sprite.bounds.size.x;
            // What keeps it from floating: the table's own shadow on the ground, and the foot's on its patch.
            _shadeWidth = Mathf.Max(GroundWidth * 1.45f, width * 1.15f);
            _shade = Shade(stand, "GroundShade", -31, 0.62f);
            _footShade = Shade(stand, "FootShade", -29, 0.60f);
            LateUpdate();
        }

        /// Two more tubes inside the column: one under the top, one that comes half as far, each with its gold ring.
        void BuildLift(Transform stand, float top, float rise, Material gold)
        {
            float length = Mathf.Min(top - 0.3f, rise + 0.5f);
            var column = Skin("table_column", new Vector2(1f, length / (Mathf.PI * 0.30f)), 0.3f);
            _middle = new GameObject("MiddleTube").transform;
            _middle.SetParent(stand, false);
            Round(_middle, "Tube", 0.29f, length, column, top - length * 0.5f);
            Round(_middle, "Ring", 0.37f, 0.14f, gold, top - 0.07f);
            var sleeve = new GameObject("Sleeve").transform;
            sleeve.SetParent(transform, false);
            Round(sleeve, "Tube", 0.22f, length, column, -Thick - length * 0.5f);
            Round(sleeve, "Cap", 0.46f, 0.12f, gold, -Thick - 0.06f);
        }

        /// The wagon under the top: its long painted side, and four wheels on the ground.
        void BuildWagon(float width, float depth)
        {
            _stand = new GameObject("Wagon").transform;
            _stand.SetParent(transform, false);
            _stand.position = new Vector3(transform.position.x, GroundY, transform.position.z);
            float under = transform.position.y - Thick - GroundY;
            _wheelR = Mathf.Clamp(under * 0.25f, 0.6f, 1.25f);
            float foot = _wheelR * 1.05f, tall = under - foot, wide = width - 0.5f, deep = depth - 0.5f;
            var gold = Plain("gold", new Color(1f, 0.74f, 0.20f));
            var body = Part(_stand, "Body", BSBlockMesh.Rounded(new Vector3(wide, tall, deep), 0.09f), new Vector3(0f, foot + tall * 0.5f, 0f));
            body.sharedMaterials = new[] { gold, Skin("wagon_side", Vector2.one, 0.3f), Skin("wagon_side", Vector2.one, 0.3f) };

            var tire = Plain("tire", new Color(0.98f, 0.93f, 0.82f));
            var face = Skin("wagon_wheel", Vector2.one, 0.35f);
            var wheels = new List<Transform>();
            foreach (int z in new[] { -1, 1 })
                foreach (int x in new[] { -1, 1 })
                {
                    var wheel = new GameObject("Wheel").transform;
                    wheel.SetParent(_stand, false);
                    wheel.localPosition = new Vector3(x * (wide * 0.5f - _wheelR * 1.02f), _wheelR, z * (deep * 0.5f + 0.16f));
                    wheels.Add(wheel);
                    Lying(wheel, "Tire", _wheelR, 0.30f, tire, 0f);
                    Lying(wheel, "Face", _wheelR * 0.985f, 0.02f, face, -0.155f);
                }
            _wheelSet = wheels.ToArray();
            LayGround(_stand, width * 1.1f);
            _ground.GetComponent<SpriteRenderer>().enabled = false;
            _footShade.gameObject.SetActive(false);
        }

        Transform[] _wheelSet;

        /// A round part whose flat end looks at the camera, pictures upright.
        internal static Transform Lying(Transform parent, string name, float radius, float thick, Material material, float z)
        {
            var r = Round(parent, name, radius, thick, material, 0f);
            r.localPosition = new Vector3(0f, 0f, z);
            r.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            return r;
        }

        /// The patch is a picture seen at this camera's angle: it faces the camera, just behind the foot that stands in its middle.
        void LateUpdate()
        {
            if (_ground == null) return;
            if (_middle != null) _middle.localPosition = Vector3.up * ((transform.position.y - Thick - GroundY - _restTop) * 0.5f);
            if (_wheelSet != null)
                foreach (var w in _wheelSet) w.localRotation = Quaternion.Euler(0f, 0f, -transform.position.x / _wheelR * Mathf.Rad2Deg);
            if (_cam == null) _cam = BSGameManager.Instance != null ? BSGameManager.Instance.MainCamera : Camera.main;
            if (_cam == null) return;
            Vector3 eye = _cam.transform.position, foot = _ground.parent.position;
            float away = 1f + 1.5f / Mathf.Max(1f, (foot - eye).magnitude);
            _ground.SetPositionAndRotation(eye + (foot - eye) * away, _cam.transform.rotation);
            // Painted as seen from 22 degrees above it; from lower down it lies flatter.
            float lie = Mathf.Clamp01((eye.y - foot.y) / (foot - eye).magnitude / 0.378f);
            _ground.localScale = new Vector3(1f, lie, 1f) * (_groundScale * away);
            Lay(_shade, new Vector3(0.45f, -0.22f, 0f), _shadeWidth * away, 0.40f * lie);
            Lay(_footShade, new Vector3(0.16f, -0.10f, 0f), 3.5f * away, 0.42f * lie);
        }

        void Lay(Transform shade, Vector3 aside, float width, float flat)
        {
            shade.SetPositionAndRotation(_ground.position + _cam.transform.rotation * aside, _cam.transform.rotation);
            shade.localScale = new Vector3(width, width * flat, 1f);
        }

        static Transform Shade(Transform stand, string name, int order, float strength)
        {
            if (_soft == null)
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int i = 0; i < px.Length; i++)
                {
                    float r = new Vector2(i % n + 0.5f - n * 0.5f, i / n + 0.5f - n * 0.5f).magnitude / (n * 0.5f);
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.35f, 1f, r));
                    px[i] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply();
                _soft = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
            }
            var sr = BSGameplayArt.NewSprite(stand, name, _soft, order);
            sr.color = new Color(0.09f, 0.04f, 0.08f, strength);
            return sr.transform;
        }

        internal static Material Skin(string art, Vector2 tiles, float smooth)
        {
            string key = $"{art}|{tiles.x:F2}|{tiles.y:F2}";
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = Plain(key, Color.white);
            var tex = Resources.Load<Texture2D>("Gameplay/tex_" + art + "3d");
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiles);
            m.SetFloat("_Gloss", smooth);
            return m;
        }

        internal static Material Plain(string key, Color color)
        {
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            // Painted as the pieces on it are: Royal Smash's deep colour, yellow gold and clear-cut shade.
            m = new Material(Resources.Load<Shader>("Shaders/ItemToon")) { name = "Table " + key };
            m.SetColor("_BaseColor", color);
            m.SetTexture("_MatCapTex", Resources.Load<Texture2D>("Items/matcap_lacquer"));
            m.SetFloat("_MatCap", 0.25f);
            m.SetVector("_Rim", new Vector4(0.5f, 0.7f, 1.2f, 0.15f));
            m.SetVector("_Shade", new Vector4(0.16f, 0.17f, 0.42f));
            m.SetFloat("_ShadeStrength", 0.6f);
            m.SetFloat("_Gloss", 0.4f);
            m.SetFloat("_Vivid", 1.5f);
            m.SetFloat("_Bright", 0.86f);
            Materials[key] = m;
            return m;
        }

        internal static MeshRenderer Part(Transform parent, string name, Mesh mesh, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return go.AddComponent<MeshRenderer>();
        }

        static Mesh _cylinder;

        /// One across and two high, as Unity's own, but rounder and without the collider that one brings.
        public static Mesh Cylinder()
        {
            const int n = 48;
            var v = new List<Vector3>();
            var no = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int s = 0; s <= n; s++)
            {
                float a = s / (float)n * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int end = 0; end < 2; end++)
                {
                    v.Add(d * 0.5f + Vector3.up * (end * 2 - 1));
                    no.Add(d);
                    uv.Add(new Vector2(s / (float)n, end));
                }
                if (s < n) t.AddRange(new[] { 2 * s, 2 * s + 1, 2 * s + 2, 2 * s + 1, 2 * s + 3, 2 * s + 2 });
            }
            for (int end = 0; end < 2; end++)
            {
                int first = v.Count;
                var up = Vector3.up * (end * 2 - 1);
                for (int s = 0; s < n; s++)
                {
                    float a = s / (float)n * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f;
                    v.Add(d + up);
                    no.Add(up);
                    uv.Add(new Vector2(0.5f + d.x, 0.5f + d.z));
                    if (s >= 2) t.AddRange(end == 1 ? new[] { first, first + s, first + s - 1 } : new[] { first, first + s - 1, first + s });
                }
            }
            var mesh = new Mesh { name = "Cylinder" };
            mesh.SetVertices(v);
            mesh.SetNormals(no);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            return mesh;
        }

        internal static Transform Round(Transform parent, string name, float radius, float height, Material material, float middle)
        {
            if (_cylinder == null)
            {
                _cylinder = Cylinder();
            }
            var r = Part(parent, name, _cylinder, new Vector3(0f, middle, 0f));
            r.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            r.sharedMaterial = material;
            return r.transform;
        }
    }
}
