using UnityEngine;

namespace BoomSmash
{
    /// A jam jar bursting as Royal Smash's does, only wetter: a white flash of glass, a great splash of the jar's own colour, streaks
    /// and drops of jam flung wide all round, turning shards, the cloth popping off. Only to be seen: it pushes nothing.
    public static class BSJarBurst
    {
        static readonly Color32[] Jams =
        {
            new Color32(0x1E, 0x6E, 0xE6, 255), new Color32(0xE8, 0x3A, 0x86, 255), new Color32(0xFF, 0xAE, 0x10, 255),
            new Color32(0xF2, 0x12, 0x22, 255), new Color32(0xFF, 0x66, 0x14, 255), new Color32(0x8C, 0x2C, 0xD2, 255),
        };

        static Mesh _drop, _shard, _lid;
        static float _crowdAt;
        static int _crowd;

        /// <param name="jam">Which jam, 0 to 5 (its item type from 11).</param>
        public static void Spawn(Vector3 at, int jam)
        {
            Meshes();
            jam = Mathf.Clamp(jam, 0, Jams.Length - 1);
            Color colour = Jams[jam];

            // Many at once (a rocket among the jars): each throws less, the whole is as wet and the phone keeps up.
            if (Time.time - _crowdAt > 0.25f) _crowd = 0;
            if (_crowd++ == 0) _crowdAt = Time.time;
            float share = _crowd <= 6 ? 1f : _crowd <= 16 ? 0.5f : 0.25f;

            Vector3 near = at + Vector3.back * 0.7f;
            BSSpriteFx.Spawn("fx_liquid_burst", near, 1.4f, 5.2f, 0.62f, 18)?.Tint(colour, colour);
            BSSpriteFx.Spawn("fx_liquid_burst", near, 1f, 3.6f, 0.55f, 19)?.Tint(Color.Lerp(colour, Color.white, 0.4f), colour);
            if (_crowd <= 3) BSSpriteFx.Spawn("fx_glass_burst", near, 0.8f, 2.1f, 0.2f, 20, default, 0.8f);
            if (_crowd == 1) BSSpriteFx.Spawn("fx_glass_dust", near, 1.2f, 3f, 0.5f, 17, Vector3.up * 0.4f, 0.6f);

            var root = new GameObject("JarBurst");
            root.transform.position = at;

            var streaks = Sprites(root, "Streaks", "fx_liquid_drop", colour, true, 17);
            Set(streaks, 0.35f, 0.75f, 6f, 17f, 0.2f, 0.5f, 1f, Mathf.RoundToInt(64 * share), 0.25f);
            Shrink(streaks, 0.45f);

            var glitter = Sprites(root, "Glitter", "fx_glass_shard_1", Color.white, false, 21);
            Set(glitter, 0.5f, 0.9f, 3f, 8f, 0.12f, 0.26f, 0.9f, Mathf.RoundToInt(9 * share), 0.3f);
            var spin = glitter.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-14f, 14f);
            Shrink(glitter, 0.6f);

            var juice = BSItemSkin.Jam(jam, colour);
            var drops = Solid(root, "Jam", _drop, juice);
            Set(drops, 0.6f, 1.15f, 4f, 13f, 0.1f, 0.32f, 0.95f, Mathf.RoundToInt(80 * share), 0.32f);
            Shrink(drops, 0.5f);
            Land(drops, 0.2f, 0.6f);

            var shards = Solid(root, "Glass", _shard, BSItemSkin.Glass());
            Set(shards, 0.6f, 1.1f, 2.5f, 7f, 0.4f, 0.9f, 0.8f, Mathf.RoundToInt(8 * share), 0.35f);
            Tumble(shards, 12f);
            Shrink(shards, 0.7f);
            Land(shards, 0.25f, 0.6f);

            var lid = Solid(root, "Cloth", _lid, BSItemSkin.Cloth());
            Set(lid, 1.5f, 1.5f, 5f, 8f, 1f, 1f, 1f, 1, 0.01f);
            lid.transform.position = at + Vector3.up * 0.45f;
            var main = lid.main;
            main.startSize3D = true;
            main.startSizeX = main.startSizeZ = 0.85f;
            main.startSizeY = 0.07f;
            var shape = lid.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            lid.transform.rotation = Quaternion.FromToRotation(Vector3.forward, Vector3.up);
            Tumble(lid, 9f);
            Shrink(lid, 0.85f);
            Land(lid, 0.5f, 0.35f);

            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>()) ps.Play();
            Object.Destroy(root, 2f);
        }

        static void Set(ParticleSystem ps, float lifeA, float lifeB, float speedA, float speedB, float sizeA, float sizeB, float gravity, int count, float radius)
        {
            var main = ps.main;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeA, lifeB);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedA, speedB);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeA, sizeB);
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.Max(1, count);
            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count)) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
        }

        static ParticleSystem Bare(GameObject root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> Pictures = new System.Collections.Generic.Dictionary<string, Material>();

        static ParticleSystem Sprites(GameObject root, string name, string art, Color tint, bool stretch, int order)
        {
            var ps = Bare(root, name);
            var main = ps.main;
            main.startColor = tint;
            if (!stretch) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch)
            {
                r.velocityScale = 0.04f;
                r.lengthScale = 1.5f;
            }
            if (!Pictures.TryGetValue(art, out var m) || m == null)
            {
                var look = BSGameplayArt.NewSprite(root.transform, "Look", null, 0); // whatever the game's own pictures are drawn with
                Pictures[art] = m = new Material(look.sharedMaterial) { mainTexture = BSGameplayArt.Art(art).texture };
                Object.Destroy(look.gameObject);
            }
            r.sharedMaterial = m;
            r.sortingOrder = order;
            return ps;
        }

        static ParticleSystem Solid(GameObject root, string name, Mesh mesh, Material material)
        {
            var ps = Bare(root, name);
            var main = ps.main;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.sharedMaterial = material;
            r.alignment = ParticleSystemRenderSpace.World;
            return ps;
        }

        static void Tumble(ParticleSystem ps, float by)
        {
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-by, by);
        }

        static void Shrink(ParticleSystem ps, float from)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(from, 1f), new Keyframe(1f, 0f)));
        }

        static void Land(ParticleSystem ps, float bounce, float dampen)
        {
            var c = ps.collision;
            c.enabled = true;
            c.type = ParticleSystemCollisionType.Planes; // the painted ground alone: the old invisible one lies above it
            c.AddPlane(BSFloor.PlaneAt(ps.transform.position));
            c.bounce = bounce;
            c.dampen = dampen;
            c.lifetimeLoss = 0f;
            c.sendCollisionMessages = false;
        }

        static void Meshes()
        {
            if (_drop != null) return;
            _drop = Primitive(PrimitiveType.Sphere);
            _lid = BSTableSkin.Cylinder(); // not Unity's own: that one brings a collider the build leaves out
            _shard = CreateSharpGlassShardMesh();
        }

        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            go.SetActive(false);
            Object.Destroy(go);
            return mesh;
        }

        static Mesh CreateSharpGlassShardMesh()
        {
            var front = new[] { new Vector3(-0.1f, -0.2f, 0.012f), new Vector3(0.2f, -0.1f, 0.012f), new Vector3(0f, 0.25f, 0.02f) };
            var back = new[] { new Vector3(-0.08f, -0.18f, -0.012f), new Vector3(0.18f, -0.08f, -0.01f), new Vector3(0f, 0.22f, -0.02f) };
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            // Each face its own vertices, so the normals stay flat (a shard is facets, not a pebble).
            void Face(params Vector3[] q)
            {
                int b = verts.Count;
                verts.AddRange(q);
                for (int i = 1; i + 1 < q.Length; i++) { tris.Add(b); tris.Add(b + i); tris.Add(b + i + 1); }
            }
            Face(front[0], front[2], front[1]);
            Face(back[0], back[1], back[2]);
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3;
                Face(front[i], front[j], back[j], back[i]);
            }
            var m = new Mesh { name = "SharpGlassShard" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            // Shown from both sides: the winding of the sides need not be checked face by face.
            return m;
        }
    }
}
