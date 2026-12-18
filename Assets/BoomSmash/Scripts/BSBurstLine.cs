using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// An effect that is put away when it is over, and taken out again for the next one, instead of being made anew.
    public class BSKept : MonoBehaviour
    {
        public ParticleSystem[] Parts;
        public ParticleSystemRenderer[] Looks;
        Stack<BSKept> _home;
        float _until;

        /// One from `home`, or null when there is none to be had.
        public static BSKept Take(Stack<BSKept> home, Vector3 at, float seconds)
        {
            while (home.Count > 0)
            {
                var k = home.Pop();
                if (k == null) continue;
                k.transform.position = at;
                k._until = Time.time + seconds;
                k.gameObject.SetActive(true);
                return k;
            }
            return null;
        }

        public static BSKept Make(GameObject root, Stack<BSKept> home, float seconds, params ParticleSystem[] parts)
        {
            var k = root.AddComponent<BSKept>();
            k._home = home;
            k._until = Time.time + seconds;
            k.Parts = parts;
            k.Looks = new ParticleSystemRenderer[parts.Length];
            for (int i = 0; i < parts.Length; i++) k.Looks[i] = parts[i].GetComponent<ParticleSystemRenderer>();
            return k;
        }

        public void Play()
        {
            foreach (var p in Parts) { p.Clear(false); p.Play(false); }
        }

        void Update()
        {
            if (Time.time < _until) return;
            gameObject.SetActive(false);
            _home.Push(this);
        }
    }

    /// Pieces that break in the same moment burst a few to a frame, so a whole table coming down does not hold the picture up.
    /// The last of them waits a tenth of a second or so: the sound and the score do not wait.
    public class BSBurstLine : MonoBehaviour
    {
        struct Job { public Vector3 At; public Material Material; public float Size, Power; public int Jam; }

        const int Frames = 7; // a line however long is through in this many
        static readonly Queue<Job> Line = new Queue<Job>();
        static BSBurstLine _it;

        public static void Piece(Vector3 at, Material material, float size, float power) => Add(new Job { At = at, Material = material, Size = size, Power = power, Jam = -1 });
        public static void Jar(Vector3 at, int jam) => Add(new Job { At = at, Jam = jam });

        static void Add(Job job)
        {
            if (_it == null)
            {
                Line.Clear();
                _it = new GameObject("BurstLine").AddComponent<BSBurstLine>();
            }
            Line.Enqueue(job);
        }

        void LateUpdate()
        {
            int n = Mathf.Max(BSDevicePerf.BurstsAtOnce, Mathf.CeilToInt(Line.Count / (float)Frames));
            while (n-- > 0 && Line.Count > 0)
            {
                var j = Line.Dequeue();
                if (j.Jam >= 0) BSJarBurst.Spawn(j.At, j.Jam);
                else if (j.Material != null) BSPieceBurst.Spawn(j.At, j.Material, j.Size, j.Power);
            }
        }
    }
}
