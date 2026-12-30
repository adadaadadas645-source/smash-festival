using UnityEngine;

namespace BoomSmash
{
    /// <summary>
    /// Boom Smash Ball physics:
    /// - Real dynamic PhysX Rigidbody from frame 0 (Mass = 1.5, Drag = 0, AngularDrag = 0.05, SphereCollider radius = 0.35).
    /// - Launched at BallSpeed = 180f.
    /// - SweepForColliders() runs every 0.01s FixedUpdate: on first object hit cuts velocity from 180 -> BallHitSpeed (90f)
    ///   and applies FirstHitBoomPower = 3f, then lets 50/12 PhysX solver resolve the real multi-body crash & cascade!
    /// </summary>
    public class BSBall : MonoBehaviour
    {
        public const float BallSpeed = 180f;
        public const float BallHitSpeed = 90f;
        public const float BallMass = 1.5f;
        public const float BallRadius = 0.35f;
        public const float FirstHitBoomPower = 3f;

        /// Layers without a name of their own: the balls, and the solid bits of what broke. Balls pass both by: a struck ball is
        /// not seen any more, and the next one used to bounce off it, past the piece it was sent to.
        public const int Layer = 28, BitsLayer = 29;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Layers()
        {
            Physics.IgnoreLayerCollision(Layer, Layer);
            // What broke off is only to be seen: it lands on the painted ground and the tables, and meets nothing else.
            for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(BitsLayer, i, i != BSFloor.Layer);
        }

        readonly RaycastHit[] _hits = new RaycastHit[32];
        Rigidbody _rb;
        SphereCollider _sphereCol;
        bool _slowedAfterFirstHit;
        bool _hitCounted; // this ball has met a piece or an obstacle: an aimed shot (BSGameManager.CountHit)
        bool _changedDrag;
        float _destroyTimer = 3.2f;

        // The Giant Ball power; every other ball keeps 1.
        const float GiantScale = 1.7f, GiantPower = 2f, GiantReach = 1.3f;
        bool _giant;
        float _radius = BallRadius;

        public float Scale => _giant ? GiantScale : 1f;

        bool _gone; // struck: as in Royal Smash it is not seen any more; its body finishes the blow

        void Vanish()
        {
            if (_gone) return;
            _gone = true;
            GetComponent<BSBallView>()?.Vanish();
        }

        public void MakeGiant()
        {
            _giant = true;
            _radius = BallRadius * GiantScale;
            transform.localScale *= GiantScale;
        }

        public void Launch(Vector3 startPos, Vector3 direction, bool miss = false)
        {
            transform.position = startPos;
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            _slowedAfterFirstHit = false;
            _changedDrag = false;
            _destroyTimer = 3.2f;

            // Ensure Boom Smash SphereCollider (radius = 0.35) is enabled from frame 0.
            _sphereCol = GetComponent<SphereCollider>();
            if (_sphereCol == null)
            {
                foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
                _sphereCol = gameObject.AddComponent<SphereCollider>();
            }
            _sphereCol.enabled = true;
            _sphereCol.isTrigger = false;
            _sphereCol.radius = BallRadius;

            // Ensure Boom Smash dynamic Rigidbody (Mass = 1.5, Drag = 0, AngularDrag = 0.05).
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.constraints = RigidbodyConstraints.None;
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.mass = _giant ? BallMass * GiantPower : BallMass;
            _rb.linearDamping = 0f;
            _rb.angularDamping = 0.05f;
            _rb.maxAngularVelocity = 50f;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.position = startPos;

            _rb.linearVelocity = _speed = direction.normalized * BallSpeed;
            // Sent at empty space: only the painted ground is there to land on.
            if (miss) BSFloor.LetFall(GetComponentsInChildren<Collider>());
            _rb.angularVelocity = Vector3.Cross(Vector3.up, direction.normalized) * 18f;
        }

        /// Sent at the ground: it strikes it where the finger was. (What is seen there is painted, so the floor under it is
        /// only met from that spot on.)
        public void LandAt(Vector3 point, Vector3 up)
        {
            _ground = point;
            _groundUp = up;
            BSFloor.Meet(GetComponentsInChildren<Collider>(), false);
        }

        /// Sent far off: the floor, which lies higher than what is painted there, is not in its way.
        public void FlyOff()
        {
            _off = true;
            BSFloor.Meet(GetComponentsInChildren<Collider>(), false);
        }

        bool _off;
        Vector3 _ground, _groundUp;

        /// A heavy ball on stone: most of its speed is gone, it hops once or twice and rolls away.
        void StrikeGround()
        {
            StartFall();
            Vector3 along = Vector3.ProjectOnPlane(_rb.linearVelocity, _groundUp).normalized;
            _rb.position = transform.position = _ground + _groundUp * _radius;
            _rb.linearVelocity = _speed = along * 34f + _groundUp * 10f;
            _rb.angularVelocity = Vector3.Cross(_groundUp, along) * 34f;
            _bounces = 1;
            _destroyTimer = 1.1f;
            _groundUp = Vector3.zero;
            BSFloor.Meet(GetComponentsInChildren<Collider>(), true);
            BSGameplayArt.Dust(_ground);
            BSAudioManager.Instance?.Play("fallStone", 0.45f);
        }

        // ---------------------------------------------------------------- It meets the piece it was sent to

        BSSmashObject _want;
        Vector3 _spot;
        const float MostTurn = 2f; // degrees in a step of 0.01 s: never seen as a turn

        /// Where that spot of the piece will be when a ball from here gets there.
        public static Vector3 Lead(BSSmashObject piece, Vector3 spot, Vector3 from)
        {
            Vector3 now = piece.transform.TransformPoint(spot);
            Vector3 v = !piece.Body.isKinematic ? piece.Body.GetPointVelocity(now) : piece.Table != null ? piece.Table.VelocityAt(now) : Vector3.zero;
            float t = Vector3.Distance(now, from) / BallSpeed;
            Vector3 there = now + v * t;
            if (!piece.Body.isKinematic && Mathf.Abs(v.y) > 1.5f) there += 0.5f * t * t * Physics.gravity; // in the air
            return there;
        }

        /// The way to leave at full speed so as to come down on that spot.
        public static Vector3 Toward(Vector3 from, Vector3 to)
        {
            float t = Vector3.Distance(to, from) / BallSpeed;
            return (to - 0.5f * t * t * Physics.gravity - from).normalized;
        }

        public void Follow(BSSmashObject piece, Vector3 spot)
        {
            _want = piece;
            _spot = spot;
        }

        /// In a volley the piece is still being turned by the ball before this one: the ball bends a hair after it, at its own speed.
        void Bend()
        {
            if (_want == null || _want.Body == null) return;
            Vector3 from = transform.position, to = Lead(_want, _spot, from), v = _rb.linearVelocity;
            if (to.z < from.z + 0.5f) { _want = null; return; }
            _rb.linearVelocity = Vector3.RotateTowards(v, Toward(from, to), MostTurn * Mathf.Deg2Rad, 0f);
        }

        void FixedUpdate()
        {
            if (_rb == null) return;

            if (_off && _slowedAfterFirstHit)
            {
                _off = false;
                BSFloor.Meet(GetComponentsInChildren<Collider>(), true);
            }
            if (_groundUp != Vector3.zero)
            {
                if (_slowedAfterFirstHit)
                {
                    // It met a piece on its way after all.
                    _groundUp = Vector3.zero;
                    BSFloor.Meet(GetComponentsInChildren<Collider>(), true);
                }
                else if (transform.position.z + _rb.linearVelocity.z * Time.fixedDeltaTime * 0.5f >= _ground.z)
                {
                    StrikeGround();
                    return;
                }
            }
            _destroyTimer -= Time.fixedDeltaTime;
            if (_falling)
            {
                Fall();
                return;
            }
            if (_destroyTimer <= 0f || transform.position.y < -16f)
            {
                Destroy(gameObject);
                return;
            }
            if (ThrownBack())
            {
                Burst();
                return;
            }
            if (OutOfPlay())
            {
                StartFall();
                return;
            }

            if (!_slowedAfterFirstHit) Bend();
            FreeAhead();
            _speed = _rb.linearVelocity;
            if (!_slowedAfterFirstHit)
                SweepForColliders();

            CheckForDragChange();
        }

        // ---------------------------------------------------------------- Thrown back: as in Royal Smash the ball ends where it struck

        bool _met; // it touched something, and where last
        Vector3 _metAt;

        /// Stopped by a table's edge or a blocker, or coming back off a piece that did not give way. The blow itself has been
        /// given by then, and a ball that would still meet a piece on its way back is left to do so: the pieces fare as before.
        bool ThrownBack()
        {
            if (!_met) return false;
            Vector3 v = _rb.linearVelocity;
            if (v.z > (_slowedAfterFirstHit ? -0.5f : 2f)) return false;
            int count = Physics.SphereCastNonAlloc(transform.position, _radius, v.normalized, _hits, 4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (BSSmashObject.Of(_hits[i].collider) != null) return false;
            return true;
        }

        void Burst()
        {
            if (!_slowedAfterFirstHit)
            {
                BSGameplayArt.Hit(_metAt);
                BSAudioManager.Instance?.Play("hitStone", 0.7f);
            }
            else if (!_gone) BSGameplayArt.Dust(transform.position);
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- Out of play: nothing here can touch a standing piece

        const float FallForward = 15f, FallSide = 7f, Bounce = 0.46f;
        const float FallWeight = 20f; // on top of gravity: this far off, plain gravity looks like floating
        const float MissTime = 0.75f; // a ball that met nothing flies on at its own speed this long, far away by then
        bool _falling, _free;
        int _bounces;
        float _shrink = -1f;
        Vector3 _speed, _size;

        /// Past the last table, or already under the table tops after its hit.
        bool OutOfPlay()
        {
            var gm = BSGameManager.Instance;
            if (gm == null) return false;
            Vector3 p = transform.position;
            // Not while the piece it was sent to is still ahead: one knocked off behind the table is struck too, not flown through.
            return (p.z > gm.BehindTablesZ && _want == null) || (_slowedAfterFirstHit && p.y < gm.TableTopY - 0.9f);
        }

        /// The ball drops as a heavy ball does: the air takes its speed, it arcs down to the painted ground, bounces, rolls and is gone.
        void StartFall()
        {
            if (_gone)
            {
                Destroy(gameObject);
                return;
            }
            _falling = true;
            _free = !_slowedAfterFirstHit;
            _destroyTimer = _free ? MissTime : 4f;
            _rb.linearDamping = 0f;
            _rb.angularDamping = 0.4f;
            _size = transform.localScale;
            BSFloor.LetFall(GetComponentsInChildren<Collider>());
        }

        void Fall()
        {
            if (_shrink >= 0f)
            {
                _shrink += Time.fixedDeltaTime / 0.3f;
                if (_shrink >= 1f) Destroy(gameObject);
                else transform.localScale = _size * (1f - _shrink);
                return;
            }
            Vector3 v = _rb.linearVelocity;
            if (_free && _bounces == 0)
            {
                // As in Royal Smash: nothing brakes it, it goes off along its arc, smaller and smaller, and is gone.
                _speed = v;
                if (_destroyTimer <= 0f && _groundUp == Vector3.zero) _shrink = 0f;
                return;
            }
            float ease = 1f - Mathf.Exp(-(_bounces == 0 ? 11f : 1.6f) * Time.fixedDeltaTime);
            float forward = _bounces == 0 ? FallForward : 0f, side = _bounces == 0 ? FallSide : 0f;
            v.z = Mathf.Lerp(v.z, Mathf.Clamp(v.z, -forward, forward), ease);
            v.x = Mathf.Lerp(v.x, Mathf.Clamp(v.x, -side, side), ease);
            if (v.y > 4f) v.y = Mathf.Lerp(v.y, 4f, ease);
            v.y -= FallWeight * Time.fixedDeltaTime;
            _rb.linearVelocity = _speed = v;
            if (_destroyTimer <= 0f || transform.position.y < -60f)
            {
                _shrink = 0f;
                _rb.isKinematic = true;
            }
        }

        void Land(Collision c)
        {
            if (_shrink >= 0f || c.contactCount == 0) return;
            Vector3 n = c.GetContact(0).normal;
            float into = -Vector3.Dot(_speed, n);
            if (into < 2.5f) return;
            Vector3 along = _speed + n * into;
            _rb.linearVelocity = _speed = along * 0.72f + n * (into * Bounce);
            _rb.angularVelocity = Vector3.Cross(n, along) / BallRadius * 0.6f;
            if (++_bounces == 1) _destroyTimer = 1.3f;
            BSGameplayArt.Dust(c.GetContact(0).point);
            BSAudioManager.Instance?.Play("fallStone", Mathf.Clamp01(into / 24f) * 0.45f);
        }

        /// What rides on a moving table must be loose before the blow reaches it.
        void FreeAhead()
        {
            if (!BSTable.AnyRiding) return;
            Vector3 v = _rb.linearVelocity;
            float speed = v.magnitude;
            if (speed < 0.5f) return;
            int count = Physics.SphereCastNonAlloc(transform.position, _radius * 1.5f, v / speed, _hits, speed * Time.fixedDeltaTime * 3f + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var o = BSSmashObject.Of(_hits[i].collider);
                if (o != null && !o.IsCleared) o.Table?.Free();
            }
        }

        void SweepForColliders()
        {
            Vector3 vel = _rb.linearVelocity;
            float speed = vel.magnitude;
            if (speed < 0.5f) return;

            Vector3 dir = vel / speed;
            float dist = speed * Time.fixedDeltaTime * 1.15f;
            int count = Physics.SphereCastNonAlloc(transform.position, _radius, dir, _hits, dist, ~0, QueryTriggerInteraction.Ignore);
            if (count <= 0) return;

            float bestDist = float.MaxValue;
            int bestIdx = -1;
            for (int i = 0; i < count; i++)
            {
                var col = _hits[i].collider;
                // What is not seen is not struck: an earlier ball that gave its blow already, the unseen bits of a jar.
                if (col == null || col.gameObject.layer == Layer || col.gameObject.layer == BitsLayer || col.transform.IsChildOf(transform)) continue;
                if (_hits[i].distance < bestDist)
                {
                    bestDist = _hits[i].distance;
                    bestIdx = i;
                }
            }
            if (bestIdx < 0) return;

            var hit = _hits[bestIdx];
            var blocker = hit.collider.GetComponentInParent<BSBlocker>();
            if (blocker != null)
            {
                _slowedAfterFirstHit = true;
                BSAudioManager.Instance?.Play(blocker.Sound, 0.95f);
                BSAudioManager.Instance?.Knock(0.6f);
                BSGameManager.Instance?.SpawnHitEffect(hit.point);
                _rb.linearVelocity = Vector3.Reflect(dir, hit.normal) * (BallHitSpeed * 0.35f);
                _met = true;
                CountHit();
                Vanish();
                _destroyTimer = Mathf.Min(_destroyTimer, 1.2f);
                return;
            }

            var smashObj = BSSmashObject.Of(hit.collider);
            if (smashObj == null) return;

            _slowedAfterFirstHit = true;

            // Boom Smash first-hit behavior: cut 180 -> BallHitSpeed (90), apply FirstHitBoomPower (3), let PhysX resolve!
            _rb.linearVelocity = dir * BallHitSpeed;
            ApplyBoomOnFirstHit(hit.point, dir, smashObj);
            _destroyTimer = Mathf.Min(_destroyTimer, 1.8f);
        }

        /// Once a ball: it met a piece or an obstacle, so it was not fired away from the table.
        void CountHit()
        {
            if (_hitCounted) return;
            _hitCounted = true;
            BSGameManager.Instance?.CountHit();
        }

        void ApplyBoomOnFirstHit(Vector3 hitPoint, Vector3 dir, BSSmashObject directObj)
        {
            if (directObj != null) CountHit();
            BSPerf.Mark("hit");
            float began = BSPerf.Now;
            Vanish();
            BSGameManager.Instance?.SpawnHitEffect(hitPoint);
            BSPerf.Took("hit effect", began);
            began = BSPerf.Now;
            BSAudioManager.Instance?.Knock(_giant ? 1f : directObj != null ? BSAudioManager.KnockOf(directObj.Type, directObj.Size) : 0.4f);

            if (directObj != null)
            {
                BSAudioManager.Instance?.PlayHit(directObj.Type, 18f);
                BSPerf.Took("hit sound+knock", began);
                began = BSPerf.Now;
                directObj.OnBallDirectHit(hitPoint);
                BSPerf.Took("hit piece", began);
            }
            if (_giant) BSGameManager.Instance?.GiantLanded(hitPoint);

            if (_giant) BSGameManager.Instance?.FreeTables();
            // Compact FirstHitBoomPower = 3f boost right at the impact point; real 90 m/s PhysX ball does the heavy smashing.
            var cols = Physics.OverlapSphere(hitPoint, _giant ? 1.15f * GiantScale * GiantReach : 1.15f);
            for (int i = 0; i < cols.Length; i++)
            {
                var obj = BSSmashObject.Of(cols[i]);
                if (obj == null || obj.IsCleared || obj.Body == null) continue;
                if (_giant && obj.Category == BSObjectCategory.JamJar)
                {
                    obj.Shatter(obj.transform.position);
                    continue;
                }
                Vector3 impulse = (dir * 0.85f + Vector3.up * 0.45f).normalized * ((_giant ? FirstHitBoomPower * GiantPower : FirstHitBoomPower / obj.Strength) * obj.Body.mass);
                obj.Body.AddForceAtPosition(impulse, hitPoint, ForceMode.Impulse);
            }
        }

        void CheckForDragChange()
        {
            if (!_slowedAfterFirstHit || _changedDrag) return;
            if (_rb.linearVelocity.sqrMagnitude < 100f || transform.position.y < 1.2f)
            {
                _changedDrag = true;
                _rb.linearDamping = 1.2f;
                _rb.angularDamping = 0.6f;
                _destroyTimer = Mathf.Min(_destroyTimer, 1.0f);
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (_rb == null) return;
            if (_falling)
            {
                if (BSFloor.Is(c.collider)) Land(c);
                else if (_free && !_gone && BSSmashObject.Of(c.collider) is BSSmashObject met && met != null)
                {
                    Vector3 at = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
                    ApplyBoomOnFirstHit(at, _speed.sqrMagnitude > 0.1f ? _speed.normalized : Vector3.forward, met);
                    Destroy(gameObject);
                }
                return;
            }
            if (!_slowedAfterFirstHit && BSFloor.Is(c.collider))
            {
                StartFall();
                Land(c);
                return;
            }
            _met = true;
            _metAt = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            var smashObj = BSSmashObject.Of(c.collider);
            if (smashObj == null) return;

            Vector3 pt = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            if (!_slowedAfterFirstHit)
            {
                _slowedAfterFirstHit = true;
                Vector3 dir = _rb.linearVelocity.sqrMagnitude > 0.1f ? _rb.linearVelocity.normalized : Vector3.forward;
                _rb.linearVelocity = dir * BallHitSpeed;
                ApplyBoomOnFirstHit(pt, dir, smashObj);
                _destroyTimer = Mathf.Min(_destroyTimer, 1.8f);
            }
            else if (_rb.linearVelocity.magnitude >= 14f)
            {
                BSAudioManager.Instance?.PlayHit(smashObj.Type, _rb.linearVelocity.magnitude);
                smashObj.OnBallDirectHit(pt);
            }
        }
    }
}
