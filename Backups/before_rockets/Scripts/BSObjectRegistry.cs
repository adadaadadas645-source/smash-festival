using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public class BSObjectRegistry : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public int Type;
            public Vector3Int Size;
            public GameObject Prefab;
        }

        public List<Entry> Entries = new List<Entry>();
        public GameObject TablePrefab;
        public GameObject BlockerPrefab;
        public GameObject BallPrefab;
        public GameObject RocketPrefab;
        public GameObject HitParticlePrefab;
        public GameObject GroundHitParticlePrefab;
        public GameObject BoxBreakParticlePrefab;
        public GameObject IceBreakParticlePrefab;
        public GameObject Ice3DParticlePrefab;
        public GameObject StoneBreakParticlePrefab;
        public GameObject TntExplodeParticlePrefab;
        public GameObject[] JamJarExplodePrefabs;
        public GameObject[] JamJar3DPrefabs;
        public PhysicsMaterial DefaultPhysicsMat;
        public PhysicsMaterial IcePhysicsMat;

        Dictionary<(int, int, int, int), GameObject> _lookup;
        Dictionary<int, GameObject> _fallbackByType;

        void EnsureLookup()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<(int, int, int, int), GameObject>();
            _fallbackByType = new Dictionary<int, GameObject>();
            for (int i = 0; i < Entries.Count; i++)
            {
                var e = Entries[i];
                if (e.Prefab == null) continue;
                _lookup[(e.Type, e.Size.x, e.Size.y, e.Size.z)] = e.Prefab;
                if (!_fallbackByType.ContainsKey(e.Type) || (e.Size.x == 1 && e.Size.y == 1 && e.Size.z == 1))
                    _fallbackByType[e.Type] = e.Prefab;
            }
        }

        public GameObject GetObjectPrefab(int type, Vector3Int size, out bool needsScaleFallback)
        {
            EnsureLookup();
            needsScaleFallback = false;
            int sx = Mathf.Max(1, size.x);
            int sy = Mathf.Max(1, size.y);
            int sz = Mathf.Max(1, size.z);
            if (_lookup.TryGetValue((type, sx, sy, sz), out var exact))
                return exact;

            needsScaleFallback = (sx != 1 || sy != 1 || sz != 1);
            if (_fallbackByType.TryGetValue(type, out var fb))
                return fb;
            if (_fallbackByType.TryGetValue(1, out var can))
                return can;
            return null;
        }
    }
}
