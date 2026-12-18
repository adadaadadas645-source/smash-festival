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

        public void Build(float width, float depth)
        {
            Material source = null;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (source == null && r.name == "Top") source = r.sharedMaterial;
                r.enabled = false;
            }
            if (source == null) source = new Material(Shader.Find("Universal Render Pipeline/Lit"));

            width += 0.12f + Rim * 2f;
            depth = DepthOf(depth);

            var slab = Part(transform, "Slab", BSBlockMesh.Rounded(new Vector3(width, Thick, depth), 0.07f), new Vector3(0f, -Thick * 0.5f + 0.004f, 0f));
            slab.sharedMaterials = new[]
            {
                Skin(source, "table_top", new Vector2(width / WoodTile, depth / WoodTile), 0.35f),
                Skin(source, "table_front", new Vector2(Mathf.Max(1f, Mathf.Round(width / BandTile * 2f) / 2f), 1f), 0.3f),
                Skin(source, "table_front", new Vector2(Mathf.Max(0.5f, Mathf.Round(depth / BandTile * 2f) / 2f), 1f), 0.3f),
            };

            // The stand is round and stays put however the top is turned.
            var stand = new GameObject("Stand").transform;
            stand.SetParent(transform, false);
            stand.SetPositionAndRotation(new Vector3(transform.position.x, GroundY, transform.position.z), Quaternion.identity);
            float top = transform.position.y - Thick - GroundY;
            float length = Mathf.Max(0.5f, top);
            var gold = Plain(source, "gold", new Color(1f, 0.74f, 0.20f));
            Round(stand, "Column", 0.36f, length, Skin(source, "table_column", new Vector2(2f, length / (Mathf.PI * 0.36f)), 0.3f), length * 0.5f);
            Round(stand, "Collar", 0.50f, 0.16f, gold, top - 0.08f);
            Round(stand, "Band", 0.42f, 0.12f, gold, 0.75f);
            Round(stand, "FootRing", 1.15f, 0.16f, Skin(source, "table_base_side", new Vector2(8f, 1f), 0.3f), 0.08f);
            Round(stand, "FootRingTop", 1.14f, 0.01f, Skin(source, "table_base_top", Vector2.one, 0.3f), 0.165f);
            Round(stand, "Foot", 0.92f, 0.34f, Skin(source, "table_foot_side", new Vector2(3f, 1f), 0.3f), 0.33f);
            Round(stand, "FootTop", 0.90f, 0.01f, Skin(source, "table_foot", Vector2.one, 0.3f), 0.505f);

            var patch = BSGameplayArt.NewSprite(stand, "Ground", BSGameplayArt.Art("prop_table_ground"), -30);
            _ground = patch.transform;
            _groundScale = GroundWidth / patch.sprite.bounds.size.x;
            // What keeps it from floating: the table's own shadow on the ground, and the foot's on its patch.
            _shadeWidth = Mathf.Max(GroundWidth * 1.45f, width * 1.15f);
            _shade = Shade(stand, "GroundShade", -31, 0.62f);
            _footShade = Shade(stand, "FootShade", -29, 0.60f);
            LateUpdate();
        }

        /// The patch is a picture seen at this camera's angle: it faces the camera, just behind the foot that stands in its middle.
        void LateUpdate()
        {
            if (_ground == null) return;
            if (_cam == null) _cam = BSGameManager.Instance != null ? BSGameManager.Instance.MainCamera : Camera.main;
            if (_cam == null) return;
            Vector3 eye = _cam.transform.position, foot = _ground.parent.position;
            float away = 1f + 1.5f / Mathf.Max(1f, (foot - eye).magnitude);
            _ground.SetPositionAndRotation(eye + (foot - eye) * away, _cam.transform.rotation);
            _ground.localScale = Vector3.one * (_groundScale * away);
            Lay(_shade, new Vector3(0.45f, -0.22f, 0f), _shadeWidth * away, 0.40f);
            Lay(_footShade, new Vector3(0.16f, -0.10f, 0f), 3.5f * away, 0.42f);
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

        static Material Skin(Material source, string art, Vector2 tiles, float smooth)
        {
            string key = $"{art}|{tiles.x:F2}|{tiles.y:F2}";
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = Plain(source, key, Color.white);
            var tex = Resources.Load<Texture2D>("Gameplay/tex_" + art + "3d");
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiles);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        static Material Plain(Material source, string key, Color color)
        {
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(source) { name = "Table " + key };
            m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.45f);
            Materials[key] = m;
            return m;
        }

        static MeshRenderer Part(Transform parent, string name, Mesh mesh, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return go.AddComponent<MeshRenderer>();
        }

        static Mesh _cylinder;

        static void Round(Transform parent, string name, float radius, float height, Material material, float middle)
        {
            if (_cylinder == null)
            {
                var shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _cylinder = shape.GetComponent<MeshFilter>().sharedMesh;
                DestroyImmediate(shape);
            }
            var r = Part(parent, name, _cylinder, new Vector3(0f, middle, 0f));
            r.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            r.sharedMaterial = material;
        }
    }
}
