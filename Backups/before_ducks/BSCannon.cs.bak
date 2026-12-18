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

        public void FireAtScreenPoint(Vector2 screenPos)
        {
            if (MainCamera == null) MainCamera = Camera.main;
            if (MainCamera == null) return;

            Ray ray = MainCamera.ScreenPointToRay(screenPos);
            Vector3 targetPoint;
            if (Physics.Raycast(ray, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point;
            }
            else
            {
                float tableZ = BSGameManager.Instance.ActiveTableZ;
                Plane p = new Plane(Vector3.forward, new Vector3(0f, 0f, tableZ));
                if (p.Raycast(ray, out float enter))
                    targetPoint = ray.GetPoint(enter);
                else
                    targetPoint = ray.GetPoint(35f);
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
            ball.Launch(spawnPos, dir);

            // Visuals only.
            BSGameManager.Instance.ShowShot(screenPos, go, targetPoint.z);
        }
    }
}
