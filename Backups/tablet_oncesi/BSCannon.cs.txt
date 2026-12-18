using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BoomSmash
{
    public class BSCannon : MonoBehaviour
    {
        public Camera MainCamera;
        public Transform CannonPivot;
        public Transform MuzzlePoint;
        public GameObject BallPrefab;

        Vector3 _restLocalPos;
        Quaternion _targetRot = Quaternion.identity;
        float _recoil;
        float _lastFireTime = -1f;
        // A finger resting on the stack keeps firing, as in Royal Smash (a ball every 0.11 s). The wait
        // before the second ball is what keeps an ordinary, slightly slow tap at one ball.
        const float HoldWait = 0.28f, HoldRate = 0.11f;
        bool _holding;
        float _holdFrom;

        void Awake()
        {
            if (CannonPivot == null) CannonPivot = transform;
            _restLocalPos = CannonPivot.localPosition;

            if (MuzzlePoint == null)
            {
                foreach (var tr in GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.Contains("SmokeMuzzle") || tr.name.Contains("Muzzle"))
                    {
                        MuzzlePoint = tr;
                        break;
                    }
                }
            }
        }

        void Update()
        {
            if (CannonPivot != null)
            {
                CannonPivot.localRotation = Quaternion.Slerp(CannonPivot.localRotation, _targetRot, Time.deltaTime * 36f);
                _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime * 7.5f);
                CannonPivot.localPosition = _restLocalPos - CannonPivot.forward * (_recoil * 0.50f);
            }

            bool down = Pointer.current != null && Pointer.current.press.isPressed;
            if (!down || BSGameManager.Instance == null || !BSGameManager.Instance.CanFire) _holding = false;
            if (BSGameManager.Instance == null || !BSGameManager.Instance.CanFire) return;

            // Unlimited Balls: a finger held down keeps the shots coming.
            if (BSGameManager.Instance.FreeShots && Pointer.current != null && Pointer.current.press.isPressed
                && !Pointer.current.press.wasPressedThisFrame && Time.time - _lastFireTime >= 0.15f && _lastFireTime > 0f)
            {
                Vector2 held = Pointer.current.position.ReadValue();
                if (!IsPointerOverUi(held)) FireAtScreenPoint(held);
                return;
            }

            if (TryGetTapPosition(out Vector2 screenPos))
            {
                if (IsPointerOverUi(screenPos)) return;
                if (Time.time - _lastFireTime < 0.10f) return;
                // Only a press that began on the stage goes on firing; the giant ball is one shot.
                _holding = !BSGameManager.Instance.GiantNext && !BSGameManager.Instance.FreeShots;
                _holdFrom = Time.time + HoldWait;
                FireAtScreenPoint(screenPos);
                return;
            }
            if (_holding && down && Time.time >= _holdFrom && Time.time - _lastFireTime >= HoldRate)
            {
                Vector2 held = Pointer.current.position.ReadValue();
                if (!IsPointerOverUi(held)) FireAtScreenPoint(held, true);
            }
        }

        bool TryGetTapPosition(out Vector2 screenPos)
        {
            screenPos = Vector2.zero;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    if (t.press.wasPressedThisFrame)
                    {
                        Vector2 p = t.position.ReadValue();
                        if (p.sqrMagnitude < 1f) p = t.startPosition.ReadValue();
                        if (p.sqrMagnitude >= 1f)
                        {
                            screenPos = p;
                            return true;
                        }
                    }
                }
                if (ts.primaryTouch.press.wasPressedThisFrame)
                {
                    Vector2 p = ts.primaryTouch.position.ReadValue();
                    if (p.sqrMagnitude < 1f) p = ts.primaryTouch.startPosition.ReadValue();
                    if (p.sqrMagnitude < 1f && Pointer.current != null) p = Pointer.current.position.ReadValue();
                    if (p.sqrMagnitude >= 1f)
                    {
                        screenPos = p;
                        return true;
                    }
                }
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }
            var ptr = Pointer.current;
            if (ptr != null && ptr.press.wasPressedThisFrame)
            {
                Vector2 p = ptr.position.ReadValue();
                if (p.sqrMagnitude >= 1f)
                {
                    screenPos = p;
                    return true;
                }
            }
            return false;
        }

        /// The frame in which something over the stage was last closed: the quick touch that closed it is not a shot.
        public static int ClosedAt = -1;

        bool IsPointerOverUi(Vector2 screenPos)
        {
            if (Time.frameCount - ClosedAt <= 1) return true;
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            var results = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, results);
            return results.Count > 0;
        }

        static bool Clear(Vector3 from, Vector3 to)
        {
            foreach (var h in Physics.SphereCastAll(from, BSBall.BallRadius * 2f, (to - from).normalized, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<BSSmashObject>() != null || h.collider.GetComponentInParent<BSTable>() != null
                    || h.collider.GetComponentInParent<BSBlocker>() != null) return false;
            return true;
        }

        const float GroundReach = 170f; // further than this the ball is a dot: it just flies off

        /// What a resting finger is on: an item still in play, or a blocker in front of one. The balls
        /// already on their way and the flying bits are looked through, or they would stop the stream.
        static bool ItemUnder(Ray ray, out RaycastHit best)
        {
            best = default;
            float near = float.MaxValue;
            foreach (var h in Physics.RaycastAll(ray, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance >= near) continue;
                var o = h.collider.GetComponentInParent<BSSmashObject>();
                bool item = o != null && !o.IsCleared;
                if (!item && h.collider.GetComponentInParent<BSBlocker>() == null && h.collider.GetComponentInParent<BSTable>() == null) continue;
                near = h.distance;
                best = h;
            }
            return best.collider != null && best.collider.GetComponentInParent<BSTable>() == null;
        }

        /// The first thing the player sees under the finger; balls on their way, flying bits and unseen helpers are looked through.
        static bool Seen(Ray ray, out RaycastHit best)
        {
            best = default;
            float near = float.MaxValue;
            foreach (var h in Physics.RaycastAll(ray, 120f, ~((1 << BSBall.Layer) | (1 << BSBall.BitsLayer)), QueryTriggerInteraction.Ignore))
                if (h.distance < near) { near = h.distance; best = h; }
            return best.collider != null;
        }

        /// `held`: fired by a resting finger, which spends no ball where there is no item to hit.
        public void FireAtScreenPoint(Vector2 screenPos, bool held = false)
        {
            if (MainCamera == null) MainCamera = Camera.main;
            if (MainCamera == null) return;

            Ray ray = MainCamera.ScreenPointToRay(screenPos);
            Vector3 targetPoint;
            bool miss = false;
            Vector3 ground = default, up = Vector3.zero;
            RaycastHit hit;
            if (held ? ItemUnder(ray, out hit) : Seen(ray, out hit))
            {
                targetPoint = hit.point;
                // Nothing to hit there: the ball goes to the painted ground seen under the finger.
                miss = hit.collider.GetComponentInParent<BSSmashObject>() == null && hit.collider.GetComponentInParent<BSTable>() == null
                    && hit.collider.GetComponentInParent<BSBlocker>() == null;
            }
            else
            {
                miss = true;
                float tableZ = BSGameManager.Instance.ActiveTableZ;
                Plane p = new Plane(Vector3.forward, new Vector3(0f, 0f, tableZ));
                if (p.Raycast(ray, out float enter))
                    targetPoint = ray.GetPoint(enter);
                else
                    targetPoint = ray.GetPoint(35f);
            }
            if (held && miss) return;
            // The thin line between two pieces is not empty space: the ball is wider than that.
            if (miss && Physics.SphereCast(ray, BSBall.BallRadius * 0.6f, out var near, 120f, ~((1 << BSBall.Layer) | (1 << BSBall.BitsLayer)), QueryTriggerInteraction.Ignore)
                && near.collider.GetComponentInParent<BSSmashObject>() != null)
            {
                targetPoint = near.point;
                miss = false;
                hit = near;
            }
            bool giant = BSGameManager.Instance.GiantNext;
            if (giant && miss) return; // the one giant ball is not thrown away on empty air
            if (miss && BSFloor.Under(ray, out var g, out var n) && Vector3.Distance(g, transform.position) < GroundReach)
            {
                targetPoint = ground = g;
                up = n;
            }
            else if (miss)
            {
                // Open air: far along the look, as in Royal Smash, so the ball goes off where the finger was;
                // unless that way would meet something the player did not tap.
                Vector3 far = ray.GetPoint(110f), from = transform.position + Vector3.up * 0.7f + Vector3.forward * 1.4f;
                if (Clear(MuzzlePoint != null ? MuzzlePoint.position : from, far)) targetPoint = far;
            }

            if (!BSGameManager.Instance.ConsumeBall()) return;
            _lastFireTime = Time.time;

            Vector3 spawnPos = MuzzlePoint != null ? MuzzlePoint.position : (transform.position + Vector3.up * 0.7f + Vector3.forward * 1.4f);
            if (spawnPos.z < transform.position.z - 2f || spawnPos.y < 0.5f)
                spawnPos = transform.position + Vector3.up * 0.7f + Vector3.forward * 1.4f;

            Vector3 toTarget = targetPoint - spawnPos;
            // Slight gravity lead so the ball lands squarely where the player tapped.
            float flightT = toTarget.magnitude / BSBall.BallSpeed;
            Vector3 aimPoint = targetPoint - 0.5f * Physics.gravity * (flightT * flightT);
            Vector3 dir = (aimPoint - spawnPos).normalized;

            // Clamp yaw/pitch for natural cannon look.
            Vector3 flat = new Vector3(dir.x, dir.y * 0.65f, Mathf.Max(0.4f, dir.z)).normalized;
            _targetRot = Quaternion.LookRotation(flat, Vector3.up);
            _recoil = 1f;

            BSGameManager.Instance.Aim(screenPos);
            var piece = miss || hit.collider == null ? null : hit.collider.GetComponentInParent<BSSmashObject>();
            Vector3 spot = piece != null ? piece.transform.InverseTransformPoint(hit.point) : Vector3.zero;
            StartCoroutine(LeaveBarrel(spawnPos, dir, targetPoint, ground, up, giant, miss, BSGameManager.Instance.CurrentLevel, piece, spot));
        }

        /// The barrel turns to the target first; then the shot goes off, all at once: sound, flash, kick and ball.
        System.Collections.IEnumerator LeaveBarrel(Vector3 spawnPos, Vector3 dir, Vector3 target, Vector3 ground, Vector3 up, bool giant, bool miss, int level, BSSmashObject piece, Vector3 spot)
        {
            yield return new WaitForSeconds(BSCannonArt.AimSeconds);
            var gm = BSGameManager.Instance;
            if (gm == null || gm.State != BSGameState.Playing || gm.CurrentLevel != level) yield break;

            BSPerf.Mark("shot");
            BSAudioManager.Instance?.PlayCannon();

            // In a quick volley the piece under the finger is already on the move from the ball before: this one goes where it
            // will be, not where it was, or it would fly through the gap it left.
            if (piece != null && piece.Body != null)
            {
                target = BSBall.Lead(piece, spot, spawnPos);
                dir = BSBall.Toward(spawnPos, target);
            }

            GameObject go;
            if (BallPrefab != null)
            {
                go = Instantiate(BallPrefab);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.localScale = Vector3.one * 0.85f;
            }
            go.name = "CannonBall_Shot";
            var ball = go.GetComponent<BSBall>() ?? go.AddComponent<BSBall>();
            if (giant) ball.MakeGiant();
            ball.Launch(spawnPos, dir, miss);
            if (piece != null) ball.Follow(piece, spot);
            if (up != Vector3.zero) ball.LandAt(ground, up);
            else if (miss) ball.FlyOff();

            // Visuals only.
            gm.ShowShot(go, target.z);
        }
    }
}
