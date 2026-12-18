using UnityEngine;

namespace BoomSmash
{
    /// The painted plaza as a real floor, for pieces that are already off the table. Nothing in play ever reaches it:
    /// the ball and the pieces still standing stop at the old ground above.
    public static class BSFloor
    {
        public const float Y = -2.15f;

        /// Seen from above the painted plaza ends far below the real horizon, so behind the table the floor slopes
        /// away with it: a piece knocked far back lands on the painted stones, not in the sky.
        static float BackSlope => BSGameManager.ViewRise + 2f;

        static Collider _floor, _back;
        static Collider[] _oldGround;

        /// Puts the fold of the floor just behind this level's front table.
        public static void Place(float tableZ)
        {
            Ready();
            _floor.transform.position = new Vector3(0f, Y, tableZ + 1f);
            _back.transform.SetPositionAndRotation(_floor.transform.position, Quaternion.Euler(BackSlope, 0f, 0f));
        }

        public static float HeightAt(Vector3 p) => Y - Mathf.Max(0f, p.z - _floor.transform.position.z) * Mathf.Tan(BackSlope * Mathf.Deg2Rad);

        public static Transform PlaneAt(Vector3 p)
        {
            Ready();
            return p.z > _floor.transform.position.z ? _back.transform : _floor.transform;
        }

        static Collider Slab(string name, float pitch, float side)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(new Vector3(0f, Y, 1f), Quaternion.Euler(pitch, 0f, 0f));
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(400f, 2f, 200f);
            box.center = new Vector3(0f, -1f, side * 100f);
            return box;
        }

        static void Ready()
        {
            if (_floor != null) return;
            _floor = Slab("FestivalFloor", 0f, -1f);
            _back = Slab("FestivalFloorBack", BackSlope, 1f);
            var old = new System.Collections.Generic.List<Collider>();
            foreach (var n in new[] { "GroundCollider", "CannonPlatform" })
            {
                var g = GameObject.Find(n);
                if (g != null) old.AddRange(g.GetComponents<Collider>());
            }
            _oldGround = old.ToArray();
        }

        public static bool Is(Collider c) => c != null && (c == _floor || c == _back);

        /// The painted ground a look meets.
        public static bool Under(Ray ray, out Vector3 point, out Vector3 normal)
        {
            Ready();
            bool front = _floor.Raycast(ray, out var a, 300f), back = _back.Raycast(ray, out var b, 300f);
            bool first = front && (!back || a.distance < b.distance);
            point = first ? a.point : b.point;
            normal = (first ? _floor : _back).transform.up;
            return front || back;
        }

        /// Whether a ball lands on the floor, or passes to the spot of it that it was sent to.
        public static void Meet(Collider[] ball, bool meet)
        {
            Ready();
            foreach (var c in ball)
            {
                Physics.IgnoreCollision(c, _floor, !meet);
                Physics.IgnoreCollision(c, _back, !meet);
            }
        }

        /// Lets a fallen piece through the old invisible ground, down to the painted one.
        public static void LetFall(Collider[] piece)
        {
            Ready();
            foreach (var c in piece)
                foreach (var g in _oldGround)
                    if (c != null && g != null) Physics.IgnoreCollision(c, g);
        }
    }

    /// A piece breaking up on the ground, as Royal Smash does it: chunks of its own material thrown out and up,
    /// turning, bouncing once and shrinking away where they land. Only to be seen: it pushes nothing.
    public static class BSPieceBurst
    {
        static Mesh _chunk, _flake;

        /// <param name="at">The piece's middle.</param>
        /// <param name="material">The piece's own material (its colour, its picture).</param>
        /// <param name="size">The piece's width.</param>
        /// <param name="power">How hard it bursts: more bits, thrown faster and higher (1 as it falls; a chip off it less; a tough item's last blow more).</param>
        public static void Spawn(Vector3 at, Material material, float size, float power = 1f)
        {
            Meshes();
            var root = new GameObject("PieceBurst");
            root.transform.position = at;
            float s = Mathf.Clamp(size, 0.5f, 2.5f);

            // Chunks: small blocks of the piece, tumbling out.
            var chunks = System(root, "Chunks", _chunk, material);
            {
                var main = chunks.main;
                main.duration = 0.5f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f * s * power, 5.5f * s * power);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(0.14f * s, 0.3f * s);
                main.startSizeY = new ParticleSystem.MinMaxCurve(0.1f * s, 0.24f * s);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(0.1f * s, 0.24f * s);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 0.9f;
                main.maxParticles = 60;
                var emission = chunks.emission;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(Mathf.RoundToInt((12 + 4 * s) * power), 3, 60)) });
                var shape = chunks.shape;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 0.3f * s;
                var spin = chunks.rotationOverLifetime;
                spin.enabled = true;
                spin.separateAxes = true;
                spin.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
                spin.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
                spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
                Shrink(chunks, 0.6f);
                Land(chunks, 0.25f, 0.6f);
            }

            // Flakes: smaller thin bits, quicker and further.
            var flakes = System(root, "Flakes", _flake, material);
            {
                var main = flakes.main;
                main.duration = 0.5f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f * s * power, 7f * s * power);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(0.06f * s, 0.14f * s);
                main.startSizeY = new ParticleSystem.MinMaxCurve(0.06f * s, 0.14f * s);
                main.startSizeZ = new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 1f;
                main.maxParticles = 60;
                var emission = flakes.emission;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(Mathf.RoundToInt((10 + 4 * s) * power), 3, 60)) });
                var shape = flakes.shape;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 0.25f * s;
                var spin = flakes.rotationOverLifetime;
                spin.enabled = true;
                spin.separateAxes = true;
                spin.x = new ParticleSystem.MinMaxCurve(-12f, 12f);
                spin.y = new ParticleSystem.MinMaxCurve(-12f, 12f);
                spin.z = new ParticleSystem.MinMaxCurve(-12f, 12f);
                Shrink(flakes, 0.5f);
                Land(flakes, 0.2f, 0.7f);
            }

            chunks.Play();
            flakes.Play();
            BSGameplayArt.Dust(at);
            Object.Destroy(root, 2.5f);
        }

        static ParticleSystem System(GameObject root, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.rotation = Quaternion.LookRotation(Vector3.up);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.alignment = ParticleSystemRenderSpace.World;
            return ps;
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
            // Only the painted ground: the old invisible ground lies above it.
            c.type = ParticleSystemCollisionType.Planes;
            c.AddPlane(BSFloor.PlaneAt(ps.transform.position));
            c.bounce = bounce;
            c.dampen = dampen;
            c.lifetimeLoss = 0f;
            c.sendCollisionMessages = false;
        }

        static void Meshes()
        {
            if (_chunk != null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _chunk = go.GetComponent<MeshFilter>().sharedMesh;
            _flake = _chunk;
            Object.Destroy(go);
        }
    }
}
