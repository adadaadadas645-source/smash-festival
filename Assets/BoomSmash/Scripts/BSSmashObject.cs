using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace BoomSmash
{
    public enum BSObjectCategory
    {
        Can,
        JamJar,
        Stone,
        Wormhole,
        Box,
        Tnt,
        Ice
    }

    public class BSSmashObject : MonoBehaviour
    {
        /// A jar breaks on a blow this hard (the ball's own touch breaks it at once). Was 18: a little sturdier now.
        public static float BreakSpeedThreshold => BSEconomy.JarBreak(20f); // our server may set it (BSEconomy)
        /// Every piece a little sturdier against the ball: this much heavier, and the ball's push at the blow this much
        /// weaker (BSBall.ApplyBoomOnFirstHit). The powers (TNT, rocket, wormhole, Giant Ball) push by the piece's weight and keep
        /// their full strength. 1 = as before.
        public static float Sturdiness => BSEconomy.Sturdiness(1.12f); // our server may set it (BSEconomy)
        /// One step ("tık") of a kind's own strength on top of that: 10% heavier against the ball and its push 10% weaker, like
        /// Sturdiness. Powers keep their full strength.
        public static float NotchStep => BSEconomy.NotchStep(0.10f); // our server may set it (BSEconomy)

        /// The steps a kind of piece has (Dec 23 2026): ice +5 (a long or big piece of ice +7), the cone (the pink party hat) +7,
        /// tin cans +5 (type 1) and +4 (type 3), short or long, the wooden boxes and logs (41, 42) +4, TNT and the wormhole 0,
        /// every other piece (stone, jar) +2, one cell or longer.
        public static int NotchesOf(int type, Vector3Int size)
        {
            int cells = Mathf.Max(1, size.x) * Mathf.Max(1, size.y) * Mathf.Max(1, size.z);
            // Our server may set a kind's steps (BSEconomy); else the game's own below.
            if (BSEconomy.Notches(type, cells > 1, out int set)) return set;
            var kind = CategoryOf(type);
            if (kind == BSObjectCategory.Ice) return cells > 1 ? 7 : 5;
            if (type == 2) return 7;
            if (type == 1) return 5;
            if (type == 3) return 4;
            if (type == 41 || type == 42) return 4;
            if (kind == BSObjectCategory.Tnt || kind == BSObjectCategory.Wormhole) return 0;
            return 2;
        }

        /// How much heavier this piece is against the ball, and how much weaker the ball's push on it is.
        public static float StrengthOf(int type, Vector3Int size) => Sturdiness * (1f + NotchStep * NotchesOf(type, size));

        public float Strength { get; private set; } = Sturdiness;
        public const float WormHoleDestroyWait = 0.25f;

        public int Type;
        public Vector3Int Size = Vector3Int.one;
        public BSObjectCategory Category;
        public Rigidbody Body;
        public float TableTopY = 2.9f;
        public BSTable Table; // the one it stands on

        public bool IsCleared { get; private set; }
        bool _wormholeTriggered;
        float _bornTime;
        float _nextSupportCheck;
        bool _landed;
        static int _burstFrame;
        static float _crowd;

        public static BSObjectCategory CategoryOf(int type)
        {
            if (type <= 3) return BSObjectCategory.Can;
            if (type >= 11 && type <= 16) return BSObjectCategory.JamJar;
            if (type >= 21 && type <= 22) return BSObjectCategory.Stone;
            if (type == 31) return BSObjectCategory.Wormhole;
            if (type >= 41 && type <= 42) return BSObjectCategory.Box;
            if (type == 51) return BSObjectCategory.Tnt;
            if (type >= 61 && type <= 62) return BSObjectCategory.Ice;
            return BSObjectCategory.Can;
        }

        /// The game's weight, times our server's factor for the kind (BSEconomy; 1 till it says otherwise).
        public static float MassFor(int type, Vector3Int size) => OwnMass(type, size) * BSEconomy.Mass(type);

        static float OwnMass(int type, Vector3Int size)
        {
            int vol = Mathf.Clamp(Mathf.Max(1, size.x) * Mathf.Max(1, size.y) * Mathf.Max(1, size.z), 1, 8);
            var cat = CategoryOf(type);
            switch (cat)
            {
                case BSObjectCategory.Can: return type == 2 ? 0.75f : Mathf.Clamp(vol, 1, 5);
                case BSObjectCategory.JamJar: return 1.15f * Mathf.Clamp(vol, 1, 4);
                case BSObjectCategory.Box: return 1.35f * Mathf.Clamp(vol, 1, 6);
                case BSObjectCategory.Ice: return 1.45f * Mathf.Clamp(vol, 1, 6);
                case BSObjectCategory.Stone: return 3.2f * Mathf.Clamp(vol, 1, 8);
                case BSObjectCategory.Tnt: return 1.8f;
                case BSObjectCategory.Wormhole: return 2.2f;
                default: return 1.2f;
            }
        }

        public void Initialize(int type, Vector3Int size, float tableTopY, PhysicsMaterial defaultMat, PhysicsMaterial iceMat)
        {
            Type = type;
            Size = size;
            Category = CategoryOf(type);
            TableTopY = tableTopY;
            _bornTime = Time.time;

            // Remove any nested child Rigidbodies from extracted prefabs immediately to avoid PhysX double-body issues.
            foreach (var childRb in GetComponentsInChildren<Rigidbody>(true))
            {
                if (childRb.gameObject != gameObject)
                {
                    DestroyImmediate(childRb);
                }
            }

            Body = GetComponent<Rigidbody>();
            if (Body == null) Body = gameObject.AddComponent<Rigidbody>();
            Strength = StrengthOf(type, size);
            Body.mass = MassFor(type, size) * Strength;
            Body.linearDamping = 0f;
            Body.angularDamping = 0.05f;
            Body.maxAngularVelocity = 50f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;

            var pm = Category == BSObjectCategory.Ice && iceMat != null ? iceMat : defaultMat;
            var cols = GetComponentsInChildren<Collider>(true);
            if (cols.Length == 0)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                cols = new Collider[] { box };
            }
            _cols = cols;
            foreach (var c in cols) ByCollider[c] = this;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] is MeshCollider mc && !mc.convex) mc.convex = true;
                cols[i].enabled = true;
                cols[i].isTrigger = false;
                if (pm != null) cols[i].sharedMaterial = pm;
            }
        }

        Collider[] _cols = System.Array.Empty<Collider>();
        static readonly Dictionary<Collider, BSSmashObject> ByCollider = new Dictionary<Collider, BSSmashObject>();
        static readonly Collider[] Near = new Collider[256];

        /// The piece a collider belongs to, if it is one's.
        public static BSSmashObject Of(Collider c) => c == null ? null : ByCollider.TryGetValue(c, out var o) ? o : c.GetComponentInParent<BSSmashObject>();

        void OnDestroy()
        {
            foreach (var c in _cols) if (!ReferenceEquals(c, null)) ByCollider.Remove(c);
        }

        void Update()
        {
            if (IsCleared) return;
            if (BSGameManager.Instance != null && BSGameManager.Instance.State == BSGameState.Warmup) return;

            // Safety net: a body with an invalid position is invisible and unhittable, so never let it block the level.
            if (float.IsNaN(transform.position.y))
            {
                Debug.LogWarning($"[BSSmashObject] Invalid position on {name}, clearing it.");
                MarkCleared(true);
                return;
            }

            WakeIfUnsupported();
            if (Table != null && Table.Rise > 0f) TableTopY = Table.transform.position.y;

            // Any object whose center drops 0.65m below the table surface has fallen off the table (Ground sits at y = 0..0.25).
            if (transform.position.y < TableTopY - 0.65f || transform.position.y < -1.5f)
            {
                MarkCleared(false);
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (IsCleared)
            {
                if (!_landed && BSFloor.Is(c.collider)) StartCoroutine(BreakOnGround(c.relativeVelocity.magnitude));
                return;
            }
            if (Time.time - _bornTime < 0.25f) return;
            if (BSGameManager.Instance != null && BSGameManager.Instance.State == BSGameState.Warmup) return;

            // A loose piece comes down on those still fastened to their table: they are loose too.
            if (Body != null && Body.isKinematic && c.rigidbody != null && !c.rigidbody.isKinematic && c.relativeVelocity.sqrMagnitude > 0.25f) Table?.Free();
            float relSpeed = c.relativeVelocity.magnitude;
            string hitName = c.collider != null ? c.collider.gameObject.name : "";
            bool hitGround = hitName.Contains("Ground") || hitName.Contains("CannonPlatform");

            if (hitGround)
            {
                MarkCleared(false); // it goes on down to the painted ground and breaks there
                return;
            }

            BSAudioManager.Instance?.PlayFall(Type, relSpeed);

            if (Category == BSObjectCategory.JamJar && relSpeed >= BreakSpeedThreshold)
            {
                Shatter(c.contactCount > 0 ? c.GetContact(0).point : transform.position);
            }
            else if (Category == BSObjectCategory.Tnt && relSpeed >= 12f)
            {
                DetonateTnt();
            }
        }

        public void OnBallDirectHit(Vector3 hitPoint)
        {
            if (IsCleared) return;
            if (Category == BSObjectCategory.Tnt)
            {
                DetonateTnt();
                return;
            }
            if (Category == BSObjectCategory.Wormhole)
            {
                TriggerWormhole();
                return;
            }
            if (Category == BSObjectCategory.JamJar)
            {
                Shatter(hitPoint);
            }
        }

        public void Shatter(Vector3 at)
        {
            if (IsCleared) return;
            BSAudioManager.Instance?.PlayBreak(Type);
            BSGameManager.Instance?.SpawnBreakEffect(Category, at, Type);
            MarkCleared(true);
        }

        /// The Magic Wand's touch: it breaks up where it is, whatever it is made of.
        public void Enchant()
        {
            if (IsCleared) return;
            if (Category == BSObjectCategory.Tnt) DetonateTnt();
            else if (Category == BSObjectCategory.JamJar || Category == BSObjectCategory.Ice) Shatter(transform.position);
            else
            {
                BSAudioManager.Instance?.PlayBreak(Type);
                BurstIntoPieces(transform.position);
                MarkCleared(true);
            }
        }

        public void DetonateTnt()
        {
            if (IsCleared) return;
            Vector3 center = transform.position;
            BSAudioManager.Instance?.PlayBreak(Type);
            BSAudioManager.Instance?.Knock(1f);
            BSPerf.Mark("tnt");
            BSGameManager.Instance?.SpawnBreakEffect(BSObjectCategory.Tnt, center);
            MarkCleared(true);
            BSGameManager.Instance?.FreeTables();

            var hits = Physics.OverlapSphere(center, 4.6f);
            for (int i = 0; i < hits.Length; i++)
            {
                var other = Of(hits[i]);
                if (other == null || other == this || other.IsCleared) continue;
                float dist = Vector3.Distance(center, other.transform.position);
                if (other.Category == BSObjectCategory.Tnt && dist < 4.0f)
                {
                    other.DetonateTnt();
                    continue;
                }
                if (other.Category == BSObjectCategory.JamJar && dist < 3.6f)
                {
                    other.Shatter(other.transform.position);
                    continue;
                }
                if (other.Body != null)
                {
                    Vector3 dir = (other.transform.position - center + Vector3.up * 1.4f).normalized;
                    float falloff = 1f - Mathf.Clamp01(dist / 4.8f);
                    other.Body.AddForce(dir * (26f * falloff * other.Body.mass), ForceMode.Impulse);
                    other.Body.AddTorque(Random.insideUnitSphere * (12f * falloff), ForceMode.Impulse);
                }
            }
        }

        public void TriggerWormhole()
        {
            if (_wormholeTriggered || IsCleared) return;
            _wormholeTriggered = true;
            BSGameManager.Instance?.FreeTables();
            BSAudioManager.Instance?.Play("unlock", 0.95f);
            StartCoroutine(WormholeRoutine());
        }

        IEnumerator WormholeRoutine()
        {
            Vector3 center = transform.position;
            float t = 0f;
            while (t < WormHoleDestroyWait)
            {
                t += Time.fixedDeltaTime;
                var pullHits = Physics.OverlapSphere(center, 4.2f);
                for (int i = 0; i < pullHits.Length; i++)
                {
                    var other = Of(pullHits[i]);
                    if (other == null || other == this || other.IsCleared || other.Body == null) continue;
                    Vector3 toCenter = (center - other.transform.position).normalized;
                    other.Body.AddForce(toCenter * (42f * other.Body.mass), ForceMode.Force);
                }
                yield return new WaitForFixedUpdate();
            }

            BSAudioManager.Instance?.PlayBreak(Type);
            BSGameManager.Instance?.SpawnBreakEffect(BSObjectCategory.Tnt, center);
            var blastHits = Physics.OverlapSphere(center, 4.5f);
            for (int i = 0; i < blastHits.Length; i++)
            {
                var other = Of(blastHits[i]);
                if (other == null || other == this || other.IsCleared || other.Body == null) continue;
                Vector3 outDir = (other.transform.position - center + Vector3.up * 1.8f).normalized;
                other.Body.AddForce(outDir * (20f * other.Body.mass), ForceMode.Impulse);
            }
            MarkCleared(true);
        }

        /// Once the first shot is fired, no piece may stay asleep in mid-air.
        void WakeIfUnsupported()
        {
            if (Body == null || Time.time < _nextSupportCheck) return;
            _nextSupportCheck = Time.time + 0.5f;
            if (!Body.IsSleeping() || BSGameManager.Instance == null || !BSGameManager.Instance.StackDisturbed) return;
            foreach (var c in _cols)
            {
                int hits = Physics.OverlapBoxNonAlloc(c.bounds.center + Vector3.down * 0.03f, c.bounds.extents + new Vector3(0.02f, 0.03f, 0.02f), Near);
                for (int i = 0; i < hits; i++)
                    if (Of(Near[i]) != this) return;
            }
            Body.WakeUp();
        }

        /// Sleeping pieces do not notice that their support is gone, so wake whatever was touching this one.
        void WakeNeighbours()
        {
            foreach (var c in _cols)
            {
                int hits = Physics.OverlapBoxNonAlloc(c.bounds.center, c.bounds.extents + Vector3.one * 0.12f, Near);
                for (int i = 0; i < hits; i++)
                {
                    var other = Of(Near[i]);
                    if (other != null && other != this && !other.IsCleared && other.Body != null) other.Body.WakeUp();
                }
            }
        }

        void MarkCleared(bool immediateDestroy)
        {
            if (IsCleared) return;
            IsCleared = true;
            Table?.Free();
            WakeNeighbours();
            BSGameManager.Instance?.NotifyObjectCleared(this);
            if (immediateDestroy)
            {
                // Disable colliders immediately so a 90 m/s cannonball punches straight through shattered jars/ice.
                foreach (var c in _cols) c.enabled = false;
                Destroy(gameObject);
            }
            else
            {
                BSFloor.LetFall(_cols);
                if (Body != null) Body.WakeUp();
                StartCoroutine(GiveUpFalling());
            }
        }

        /// Down on the painted ground: it knocks, then breaks into pieces of its own with its own sound.
        IEnumerator BreakOnGround(float speed)
        {
            _landed = true;
            BSAudioManager.Instance?.PlayFall(Type, Mathf.Max(speed, 6f));
            yield return null; // at once, as in Royal Smash: it does not lie there first

            Vector3 at = transform.position;
            at.y = Mathf.Max(at.y, BSFloor.HeightAt(at) + 0.3f);
            BSAudioManager.Instance?.PlayBreak(Type);
            if (Category == BSObjectCategory.JamJar) BSGameManager.Instance?.SpawnBreakEffect(Category, at, Type);
            else BurstIntoPieces(at);

            foreach (var c in _cols) c.enabled = false;
            Destroy(gameObject);
        }

        void BurstIntoPieces(Vector3 at)
        {
            Material material = null;
            float size = 1f;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (material == null) material = r.sharedMaterial;
                size = Mathf.Max(size, Mathf.Min(r.bounds.size.x, r.bounds.size.y));
            }
            if (material == null) return;
            BSPerf.Mark("burst");
            // When many come down together each throws fewer bits, so the game stays smooth.
            _crowd = Mathf.Max(0f, _crowd - (Time.frameCount - _burstFrame) * 0.5f) + 1f;
            _burstFrame = Time.frameCount;
            BSBurstLine.Piece(at, material, Mathf.Min(size, 2f), _crowd > 10f ? 0.45f : 1f);
        }

        /// Thrown so far that it never lands in sight: it goes quietly.
        IEnumerator GiveUpFalling()
        {
            yield return new WaitForSeconds(3f);
            if (!_landed) Destroy(gameObject);
        }
    }
}
