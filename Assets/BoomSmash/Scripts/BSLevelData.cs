using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    [Serializable]
    public struct BSVec3
    {
        public float x, y, z;
        public Vector3 ToVector3() => new Vector3(x, y, z);
        public Vector3Int ToVector3Int() => new Vector3Int(Mathf.RoundToInt(x), Mathf.RoundToInt(y), Mathf.RoundToInt(z));
    }

    [Serializable]
    public struct SFVec2
    {
        public float x, y;
        public Vector2 ToVector2() => new Vector2(x, y);
    }

    [Serializable]
    public struct BSQuat
    {
        public float x, y, z, w;
        public Quaternion ToQuaternion()
        {
            if (x == 0f && y == 0f && z == 0f && w == 0f) return Quaternion.identity;
            return new Quaternion(x, y, z, w);
        }
    }

    [Serializable]
    public class BSLevelObjectData
    {
        public int tableId;
        public int type;
        public BSVec3 size;
        public BSVec3 pos;
        public BSQuat rot;
    }

    [Serializable]
    public class BSLevelTableData
    {
        public int id;
        public BSVec3 pos;
        public BSQuat rot;
        public BSVec3 scl;
        public BSVec3 dim;
        public bool doRot;
        public float rotSpd;
        public bool movH;
        public float movHMin;
        public float movHMax;
        public int dirH;
        public float movSpdH;
        public bool movV;
        public float movVMin;
        public float movVMax;
        public int dirV;
        public float movSpdV;
    }

    [Serializable]
    public class BSLevelBlockerData
    {
        public float width;
        public float initZ;
        public float startNormalized;
        public SFVec2 minPos;
        public SFVec2 maxPos;
        public float posHalfCycleDuration;
        public float initRotEuler;
        public float rotInSecEuler;
    }

    [Serializable]
    public class BSLevelStageData
    {
        public List<BSLevelObjectData> objects = new List<BSLevelObjectData>();
        public List<BSLevelTableData> tables = new List<BSLevelTableData>();
        public List<BSLevelBlockerData> blockers = new List<BSLevelBlockerData>();
    }

    [Serializable]
    public class BSLevelData
    {
        public int levelIndex;
        public int moveCount;
        public int difficulty;
        public List<BSLevelStageData> stages = new List<BSLevelStageData>();
    }

    [Serializable]
    public class SFCollectionMetadata
    {
        public int[] loopList;
    }

    [Serializable]
    public class BSObjectMapFile
    {
        public List<SFObjectMapEntry> items = new List<SFObjectMapEntry>();
    }

    [Serializable]
    public class SFObjectMapEntry
    {
        public int type;
        public int x;
        public int y;
        public int z;
        public string prefab;
    }

    public static class BSLevelLoader
    {
        static SFCollectionMetadata _meta;

        public static int MapLevelNumber(int requestedLevel)
        {
            // The owner may have set another file for this level number (BSLevelPatches).
            if (BSLevelPatches.Slot(requestedLevel, out int set)) return set;
            if (requestedLevel <= 1000) return Mathf.Max(1, requestedLevel);
            if (_meta == null)
            {
                var ta = Resources.Load<TextAsset>("Levels/metadata");
                if (ta != null) _meta = JsonUtility.FromJson<SFCollectionMetadata>(ta.text);
            }
            if (_meta != null && _meta.loopList != null && _meta.loopList.Length > 0)
            {
                int idx = (requestedLevel - 1001) % _meta.loopList.Length;
                return Mathf.Clamp(_meta.loopList[idx], 1, 1000);
            }
            return ((requestedLevel - 1) % 1000) + 1;
        }

        public static BSLevelData Load(int levelNumber)
        {
            int mapped = MapLevelNumber(levelNumber);
            // The owner's file from our server, when there is one (BSLevelPatches); else the game's own.
            var patched = BSLevelPatches.Level(mapped);
            if (patched != null)
            {
                patched.levelIndex = levelNumber;
                return patched;
            }
            var ta = Resources.Load<TextAsset>($"Levels/Level{mapped}");
            if (ta == null)
            {
                Debug.LogError($"[BoomSmash] Missing level JSON: Levels/Level{mapped}");
                return null;
            }
            var data = JsonUtility.FromJson<BSLevelData>(ta.text);
            if (data != null && data.levelIndex <= 0) data.levelIndex = levelNumber;
            return data;
        }
    }
}
