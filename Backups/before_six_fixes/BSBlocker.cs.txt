using UnityEngine;

namespace BoomSmash
{
    /// Something in the ball's way: it goes to and fro, turns, or swings from above. Balls glance off it; the pieces and
    /// it never meet (BSObstacles puts it on a layer of its own).
    public class BSBlocker : MonoBehaviour
    {
        public string Sound = "hammerHit";
        public Vector3 From, To;
        public float HalfCycle, Phase;  // of going to and fro; 0: it stays
        public Transform[] Turning;
        public float[] TurnSpeed;       // degrees a second
        public float Swing, Period;     // degrees each way, about its own place
        public bool Whoosh;

        float _time, _last;

        public void Place()
        {
            if (HalfCycle > 0f)
                transform.position = Vector3.Lerp(From, To, 0.5f - 0.5f * Mathf.Cos((Phase + _time / HalfCycle) * Mathf.PI));
            if (Turning != null)
                for (int i = 0; i < Turning.Length; i++) Turning[i].Rotate(0f, 0f, TurnSpeed[i] * Time.deltaTime, Space.Self);
            if (Period <= 0f) return;
            float s = Mathf.Sin((_time / Period + Phase) * Mathf.PI * 2f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Swing * s);
            var gm = BSGameManager.Instance;
            if (Whoosh && _last != 0f && s * _last < 0f && gm != null && gm.State == BSGameState.Playing) BSAudioManager.Instance?.Play("hammerSwing", 0.35f);
            _last = s;
        }

        void Update()
        {
            _time += Time.deltaTime;
            Place();
        }
    }
}
