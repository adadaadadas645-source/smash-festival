using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// A table. Most never move. One that does (slides, turns, rises and sinks, or rolls in as a wagon) carries its pieces:
    /// until something strikes them they are fastened to it exactly where they were laid, then they are bodies like on any
    /// other table, and once they have come to rest they ride on again, so nothing ever creeps because the table moves.
    /// A table that stands still is never sent anywhere: re-sending even an unchanged target keeps stacks awake.
    public class BSTable : MonoBehaviour
    {
        public BSLevelTableData Data;
        Rigidbody _rb;

        public bool Moves { get; private set; }
        public bool Wagon { get; private set; }
        /// How far it goes from where the level stands when built: to the sides (least, most), and up.
        public Vector2 SideTravel { get; private set; }
        public float Rise { get; private set; }
        public float Spin { get; private set; }

        /// Never so hard at the ends that a loose piece, even ice, would slip.
        const float GentlePush = 1.0f;
        const float RollFrom = 15f;
        public const float RollTime = 2.8f;

        Vector3 _home, _at, _velocity;
        Quaternion _homeTurn, _turn;
        float _time, _sideHalf, _riseHalf, _sideStart, _rolled = -1f;

        sealed class Rider
        {
            public BSSmashObject Item;
            public Vector3 At;
            public Quaternion Turn;
        }

        readonly List<Rider> _riders = new List<Rider>();
        List<BSSmashObject> _items;
        bool _riding;
        float _calm;
        static readonly List<BSTable> Carrying = new List<BSTable>();
        public static bool AnyRiding => Carrying.Count > 0;

        public void Initialize(BSLevelTableData data, PhysicsMaterial physMat)
        {
            Data = data;
            transform.localPosition = data.pos.ToVector3();
            transform.localRotation = data.rot.ToQuaternion();

            float width = Mathf.Max(1.5f, data.dim.x);
            float depth = Mathf.Max(1.5f, data.dim.y);

            foreach (Transform child in transform)
            {
                if (child.name == "TableTop")
                {
                    child.localPosition = new Vector3(0f, -0.22f, 0f);
                    child.localScale = new Vector3(width * 0.5f, 1f, depth * 0.5f);
                }
            }

            // Disable immediately and destroy old decorative colliders, then add one exact flat top collider at y = 0.
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
                Destroy(c);
            }

            gameObject.layer = BSFloor.Layer; // what breaks over it scatters on it, not through it
            var topCol = gameObject.AddComponent<BoxCollider>();
            topCol.size = new Vector3(width + 0.12f, 0.44f, depth + 0.12f);
            topCol.center = new Vector3(0f, -0.22f, 0f);
            if (physMat != null) topCol.sharedMaterial = physMat;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        /// What this level's table does. The level file's own ranges and speeds where it has them.
        public void Plan(BSLevelSpread spread)
        {
            var d = Data;
            if (spread.Wagon)
            {
                Wagon = true;
                return;
            }
            // A table both sliding and rising would leave its lift tubes behind: the column stands still under the middle of
            // the slide while the tube under the top goes along with it, so the top floats away from its stand (level 257,
            // Dec 26 2026). Each table does only one of the two: its own from the level file when it has one, else the slide.
            bool slide = spread.Slide && (d.movH || spread.Added);
            bool lift = spread.Lift && (d.movV || spread.Added);
            if (slide && lift)
            {
                if (d.movV && !d.movH) slide = false;
                else lift = false;
            }
            if (slide)
            {
                float half = d.movH ? (d.movHMax - d.movHMin) * 0.5f : 1.3f, speed = d.movH ? d.movSpdH : 1f;
                float mid = d.movH ? (d.movHMax + d.movHMin) * 0.5f - d.pos.x : 0f;
                // A table far from its own range goes to and fro where it stands.
                if (Mathf.Abs(mid) > half + 0.01f) mid = 0f;
                SideTravel = new Vector2(mid - half, mid + half);
                _sideStart = Mathf.Asin(Mathf.Clamp(-mid / half, -1f, 1f));
                if (d.movH && d.dirH != 1) _sideStart = Mathf.PI - _sideStart;
                _sideHalf = HalfCycle(half, speed);
            }
            if (lift)
            {
                Rise = d.movV ? Mathf.Min(d.movVMax - d.movVMin, MostRise) : 1.8f;
                _riseHalf = HalfCycle(Rise * 0.5f, d.movV ? d.movSpdV : 0.8f);
            }
            if (spread.Spin && (d.doRot || spread.Added)) Spin = d.doRot ? d.rotSpd : 14f;
            Moves = SideTravel != Vector2.zero || Rise > 0f || Mathf.Abs(Spin) > 0.01f;
        }

        const float MostRise = 3.1f;

        /// Half a swing over 2·half at about this speed, eased at both ends.
        static float HalfCycle(float half, float speed) =>
            Mathf.Max(2f * half / Mathf.Max(0.1f, speed) * 1.15f, Mathf.PI * Mathf.Sqrt(half / GentlePush));

        /// The level is built and framed: from here on it moves, its pieces with it.
        public void Begin(List<BSSmashObject> items)
        {
            _items = items;
            foreach (var o in items)
                if (o != null && o.Table == this) o.TableTopY = transform.position.y;
            _home = _at = transform.position;
            _homeTurn = _turn = transform.rotation;
            if (!Moves && !Wagon) return;
            Fasten();
            if (!Wagon) return;
            _at = _home + Vector3.right * RollFrom;
            transform.position = _rb.position = _at;
            foreach (var r in _riders) r.Item.transform.position = r.Item.Body.position = _at + _turn * r.At;
        }

        /// The wagon comes in from the right and stops in the table's place.
        public void Roll()
        {
            if (Wagon && _rolled < 0f) _rolled = 0f;
        }

        public bool Arrived => !Wagon || _rolled >= RollTime;

        void FixedUpdate()
        {
            if (_items == null || Arrived && Wagon || !Moves && !Wagon) return;
            float dt = Time.fixedDeltaTime;
            Vector3 was = _at;
            if (Wagon)
            {
                if (_rolled < 0f) return;
                _rolled += dt;
                float k = 1f - Mathf.Clamp01(_rolled / RollTime);
                _at = _home + Vector3.right * (RollFrom * k * k * k);
            }
            else
            {
                _time += dt;
                _at = _home;
                if (_sideHalf > 0f)
                    _at.x += (SideTravel.x + SideTravel.y) * 0.5f + (SideTravel.y - SideTravel.x) * 0.5f * Mathf.Sin(_sideStart + _time / _sideHalf * Mathf.PI);
                if (_riseHalf > 0f) _at.y += Rise * 0.5f * (1f - Mathf.Cos(_time / _riseHalf * Mathf.PI));
                _turn = Quaternion.Euler(0f, Spin * _time, 0f) * _homeTurn;
            }
            _velocity = (_at - was) / dt;
            _rb.MovePosition(_at);
            if (Spin != 0f) _rb.MoveRotation(_turn);

            if (_riding)
                foreach (var r in _riders)
                {
                    if (r.Item == null || r.Item.Body == null) continue;
                    r.Item.Body.MovePosition(_at + _turn * r.At);
                    r.Item.Body.MoveRotation(_turn * r.Turn);
                }
            else Settle(dt);

            if (Wagon && _rolled >= RollTime)
            {
                // Here it is a table like any other, its pieces asleep on it as they were laid.
                transform.position = _rb.position = _home;
                foreach (var r in _riders)
                    if (r.Item != null) r.Item.transform.position = r.Item.Body.position = _home + _turn * r.At;
                _velocity = Vector3.zero;
                Free();
                foreach (var r in _riders)
                    if (r.Item != null) r.Item.Body.Sleep();
                _riders.Clear();
            }
        }

        /// How fast this spot of the table is going.
        public Vector3 VelocityAt(Vector3 p) => _velocity + Vector3.Cross(Vector3.up * (Spin * Mathf.Deg2Rad), p - _at);

        void Fasten()
        {
            _riders.Clear();
            var back = Quaternion.Inverse(_turn);
            foreach (var o in _items)
            {
                if (o == null || o.IsCleared || o.Table != this || o.Body == null) continue;
                if (!o.Body.isKinematic)
                {
                    o.Body.linearVelocity = Vector3.zero;
                    o.Body.angularVelocity = Vector3.zero;
                    o.Body.isKinematic = true;
                }
                _riders.Add(new Rider { Item = o, At = back * (o.Body.position - _at), Turn = back * o.Body.rotation });
            }
            _riding = true;
            if (!Carrying.Contains(this)) Carrying.Add(this);
        }

        /// A blow is about to land on its pieces, or one of them is gone: they are all loose, at the speed they have on the table.
        public void Free()
        {
            _calm = 0f;
            if (!_riding) return;
            _riding = false;
            Carrying.Remove(this);
            foreach (var r in _riders)
            {
                var o = r.Item;
                if (o == null || o.Body == null || !o.Body.isKinematic) continue;
                o.Body.isKinematic = false;
                o.Body.linearVelocity = VelocityAt(o.Body.position);
                o.Body.angularVelocity = Vector3.up * (Spin * Mathf.Deg2Rad);
                o.Body.WakeUp();
            }
        }

        public bool Still(BSSmashObject o)
        {
            if (_riding && o.Body.isKinematic) return true;
            Vector3 v = o.Body.linearVelocity - VelocityAt(o.Body.position), w = o.Body.angularVelocity - Vector3.up * (Spin * Mathf.Deg2Rad);
            return v.sqrMagnitude < 0.25f && w.sqrMagnitude < 1f;
        }

        const float CalmFor = 0.5f;

        void Settle(float dt)
        {
            bool any = false, calm = true;
            foreach (var o in _items)
            {
                if (o == null || o.IsCleared || o.Table != this || o.Body == null) continue;
                // Landed on another of the level's tables: it goes with that one now.
                if (!Over(o.Body.position) && BSGameManager.Instance.TableUnder(o.Body.position) is BSTable other && other != this)
                {
                    o.Table = other;
                    o.TableTopY = other.transform.position.y;
                    other.Free();
                    continue;
                }
                any = true;
                Vector3 v = o.Body.linearVelocity - VelocityAt(o.Body.position), w = o.Body.angularVelocity - Vector3.up * (Spin * Mathf.Deg2Rad);
                if (v.sqrMagnitude > 0.012f || w.sqrMagnitude > 0.02f) { calm = false; break; }
            }
            _calm = any && calm ? _calm + dt : 0f;
            if (_calm >= CalmFor) Fasten();
        }

        public bool Over(Vector3 p)
        {
            Vector3 d = Quaternion.Inverse(_turn) * (p - _at);
            return Mathf.Abs(d.x) < Mathf.Max(1.5f, Data.dim.x) * 0.5f + 0.5f && Mathf.Abs(d.z) < Mathf.Max(1.5f, Data.dim.y) * 0.5f + 0.5f;
        }

        void OnDisable() => Carrying.Remove(this);
    }
}
