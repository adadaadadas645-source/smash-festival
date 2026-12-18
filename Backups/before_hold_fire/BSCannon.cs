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
                FireAtScreenPoint(screenPos);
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

        bool IsPointerOverUi(Vector2 screenPos)
        {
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

        public void FireAtScreenPoint(Vector2 screenPos)
        {
            if (MainCamera == null) MainCamera = Camera.main;
            if (MainCamera == null) return;

            Ray ray = MainCamera.ScreenPointToRay(screenPos);
            Vector3 targetPoint;
            bool miss = false;
            Vector3 ground = default, up = Vector3.zero;
            if (Physics.Raycast(ray, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore))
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
            // The thin line between two pieces is not empty space: the ball is wider than that.
            if (miss && Physics.SphereCast(ray, BSBall.BallRadius * 0.6f, out var near, 120f, ~0, QueryTriggerInteraction.Ignore)
                && near.collider.GetComponentInParent<BSSmashObject>() != null)
            {
                targetPoint = near.point;
                miss = false;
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

            Debug.Log($"[BSCannon] Fire screen={screenPos} target={targetPoint} spawn={spawnPos} dir={dir}");

            // Clamp yaw/pitch for natural cannon look.
            Vector3 flat = new Vector3(dir.x, dir.y * 0.65f, Mathf.Max(0.4f, dir.z)).normalized;
            _targetRot = Quaternion.LookRotation(flat, Vector3.up);
            _recoil = 1f;

            BSGameManager.Instance.Aim(screenPos);
            StartCoroutine(LeaveBarrel(spawnPos, dir, targetPoint, ground, up, giant, miss, BSGameManager.Instance.CurrentLevel));
        }

        /// The barrel turns to the target first; then the shot goes off, all at once: sound, flash, kick and ball.
        System.Collections.IEnumerator LeaveBarrel(Vector3 spawnPos, Vector3 dir, Vector3 target, Vector3 ground, Vector3 up, bool giant, bool miss, int level)
        {
            yield return new WaitForSeconds(BSCannonArt.AimSeconds);
            var gm = BSGameManager.Instance;
            if (gm == null || gm.State != BSGameState.Playing || gm.CurrentLevel != level) yield break;

            BSAudioManager.Instance?.PlayCannon();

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
            if (up != Vector3.zero) ball.LandAt(ground, up);
            else if (miss) ball.FlyOff();

            // Visuals only.
            gm.ShowShot(go, target.z);
        }
    }
}
