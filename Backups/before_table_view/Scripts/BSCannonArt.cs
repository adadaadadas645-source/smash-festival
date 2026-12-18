using UnityEngine;

namespace BoomSmash
{
    /// The painted blue cannon, set out and moved as Royal Smash does its own: a carriage that stays put, cut off by
    /// the bottom of the screen, and a barrel that turns about its round belly, kicks back and springs out again.
    /// Picture only: aiming, ball speed and the firing point still come from BSCannon.
    public class BSCannonArt : MonoBehaviour
    {
        const float Distance = 5f;
        const float TopOfScreen = 0.835f;  // where the crown reaches, from the top of the screen
        const float WidthShare = 0.335f;   // of the screen's width
        const float MaxAim = 21.8f;        // degrees either way
        const float AimShare = 0.72f;

        // In picture widths, from the bottom centre. Both pictures share one canvas.
        const float PictureHeight = 1349f / 1062f;
        const float BellyY = 0.580f;
        const float MouthY = 1.125f;

        Camera _cam;
        Transform _barrel;
        public const float AimSeconds = 0.035f; // the barrel turns first, the shot goes off when it is there
        float _aim, _aimFrom, _aimTarget;
        float _sinceAim = 10f;
        float _kick, _kickVelocity;
        float _sinceShot = 10f;

        public static BSCannonArt Create(Camera cam, BSCannon cannon)
        {
            if (cam == null) return null;
            if (cannon != null)
                foreach (var r in cannon.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            var go = new GameObject("CannonArt");
            go.transform.SetParent(cam.transform, false);
            var art = go.AddComponent<BSCannonArt>();
            art._cam = cam;

            art._barrel = new GameObject("Barrel").transform;
            art._barrel.SetParent(go.transform, false);
            Part(art._barrel, "Body", "cannon_barrel", 6, PictureHeight * 0.5f - BellyY);
            // Drawn over the barrel: the breech cap and the mounts sit in front of it.
            Part(go.transform, "Carriage", "cannon_base", 7, PictureHeight * 0.5f);
            art.LateUpdate();
            return art;
        }

        static void Part(Transform parent, string name, string sprite, int order, float y)
        {
            var sr = BSGameplayArt.NewSprite(parent, name, BSGameplayArt.Art(sprite), order);
            sr.transform.localScale = Vector3.one / sr.sprite.bounds.size.x;
            sr.transform.localPosition = new Vector3(0f, y, 0f);
        }

        /// The width Royal Smash measures its effects by (its cannon picture has a little air round it).
        public float PictureWidth => transform.lossyScale.x * 0.36f / WidthShare;

        Vector3 MouthAt(float angle) =>
            transform.TransformPoint(new Vector3(0f, BellyY, 0f) + Quaternion.Euler(0f, 0f, angle) * new Vector3(0f, MouthY - BellyY, 0f));

        /// Turns the barrel towards the tapped point.
        public void Aim(Vector2 screenPos)
        {
            Vector2 to = screenPos - (Vector2)_cam.WorldToScreenPoint(MouthAt(0f));
            float angle = Mathf.Atan2(-to.x, Mathf.Max(1f, to.y)) * Mathf.Rad2Deg;
            _aimTarget = Mathf.Clamp(angle * AimShare, -MaxAim, MaxAim);
            _aimFrom = _aim;
            _sinceAim = 0f;
        }

        /// The shot itself: the barrel kicks back. Returns where its mouth is.
        public Vector3 Fire()
        {
            _aim = _aimTarget;
            _sinceAim = AimSeconds;
            _sinceShot = 0f;
            return MouthAt(_aim);
        }

        // 0: out of sight, 1: the cannon, 2: the giant one. A change goes down behind the screen's edge and comes up again.
        int _want = 1, _shown = 1;
        float _lower;

        public void Show(int which) => _want = which;

        void LateUpdate()
        {
            _lower = Mathf.MoveTowards(_lower, _want != _shown || _shown == 0 ? 1f : 0f, Time.deltaTime / 0.2f);
            if (_lower >= 1f) _shown = _want;
            float down = _lower * _lower;
            float viewH = 2f * Distance * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float width = Mathf.Min(viewH * _cam.aspect * WidthShare, viewH * 0.20f);
            float top = TopOfScreen;
            if (_shown == 2)
            {
                width *= 1.42f;
                top -= 0.065f;
            }
            transform.localPosition = new Vector3(0f, (0.5f - top - down * 0.36f) * viewH - PictureHeight * width, Distance);
            transform.localScale = Vector3.one * width;

            float dt = Time.deltaTime;
            _sinceAim += dt;
            float turned = Mathf.Clamp01(_sinceAim / AimSeconds);
            _aim = Mathf.Lerp(_aimFrom, _aimTarget, 1f - (1f - turned) * (1f - turned));
            StepKick(dt);

            var turn = Quaternion.Euler(0f, 0f, _aim);
            _barrel.localRotation = turn;
            _barrel.localPosition = new Vector3(0f, BellyY, 0f) - turn * Vector3.up * (_kick * PictureHeight * 0.075f);
            _barrel.localScale = new Vector3(1f + _kick * 0.09f, 1f - _kick * 0.12f, 1f);
        }

        /// Back in 55 ms, then sprung forward again.
        void StepKick(float dt)
        {
            if (_sinceShot > 2f) { _kick = 0f; return; }
            _sinceShot += dt;
            if (_sinceShot < 0.055f)
            {
                float t = _sinceShot / 0.055f;
                _kick = 1f - (1f - t) * (1f - t);
                _kickVelocity = 0f;
                return;
            }
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.004f));
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                _kickVelocity += (-220f * _kick - 9f * _kickVelocity) * h;
                _kick += _kickVelocity * h;
            }
        }
    }
}
