using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BoomSmash
{
    /// The owner's changes to the levels from our server (GET /config/level-patches; the owner's page /admin/level-patches).
    /// The 1000 level files in the game never change; the server can send, for any of them:
    ///  - a whole new file (more TNT, ice, other balls, other tables…), worked out and checked on the server,
    ///  - its moving table and obstacles in place of its line in Spread.txt,
    ///  - and an order: which file a level number plays ("level 50 plays file 120").
    /// We ask at opening, on coming back, and every half minute while not in a level, with the label of what we have:
    /// unchanged, the answer is a few bytes. New files are all downloaded and checked before any is used, then everything
    /// changes at once, never in the middle of a level (a level reads its file once, when it starts). Without the server,
    /// or with anything unreadable, the game's own files are played. The server's switch off: the game's own, at once.
    public static class BSLevelPatches
    {
        [Serializable] class Spread { public bool slide, spin, lift, wagon, added; public string obstacle, obstacle2; }
        [Serializable] class PFile { public int f, v; public bool j, hasSpread; public Spread spread; }
        [Serializable] class Place { public int slot, file; }
        [Serializable] class Manifest { public bool success, same, enabled = true; public string label = ""; public Place[] order; public PFile[] files; }
        [Serializable] class Item { public int f, v; public string json; }
        [Serializable] class Files { public bool success; public Item[] files; }

        const float Every = 30f;
        const int Chunk = 30;

        static Manifest _m;
        static Dictionary<int, int> _order;
        static Dictionary<int, PFile> _files;
        static readonly Dictionary<string, BSLevelData> Parsed = new Dictionary<string, BSLevelData>();
        static bool _checking, _now = true;
        static float _at = -9999f;

        static string Dir => Path.Combine(Application.persistentDataPath, "level_patches");
        static string ManifestPath => Path.Combine(Dir, "manifest.json");
        static string FilePath(int f, int v) => Path.Combine(Dir, $"{f}_{v}.json");

        static void Ensure()
        {
            if (_m != null) return;
            Manifest m = null;
            try { if (File.Exists(ManifestPath)) m = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath)); }
            catch (Exception) { m = null; }
            Use(m ?? new Manifest());
        }

        static void Use(Manifest m)
        {
            _m = m;
            _order = new Dictionary<int, int>();
            _files = new Dictionary<int, PFile>();
            Parsed.Clear();
            if (!m.enabled) return;
            if (m.order != null) foreach (var s in m.order) if (s.slot >= 1 && s.file >= 1 && s.file <= 1000) _order[s.slot] = s.file;
            if (m.files != null) foreach (var f in m.files) if (f.f >= 1 && f.f <= 1000) _files[f.f] = f;
        }

        /// The file the owner set for this level number, if any.
        public static bool Slot(int level, out int file)
        {
            Ensure();
            return _order.TryGetValue(level, out file);
        }

        /// The owner's file for this level file, or null for the game's own.
        public static BSLevelData Level(int file)
        {
            Ensure();
            if (!_files.TryGetValue(file, out var p) || !p.j) return null;
            string path = FilePath(p.f, p.v);
            if (Parsed.TryGetValue(path, out var cached)) return Copy(cached);
            try
            {
                if (!File.Exists(path)) return null;
                var data = Good(File.ReadAllText(path));
                if (data == null) return null;
                Parsed[path] = data;
                return Copy(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BoomSmash] level patch " + file + " unreadable: " + e.Message);
                return null;
            }
        }

        // The game may change what Load gives it (BallsFor reads it, BuildStage walks it), so each caller gets its own.
        static BSLevelData Copy(BSLevelData d) => JsonUtility.FromJson<BSLevelData>(JsonUtility.ToJson(d));

        /// The owner's moving table and obstacles for this level file, in place of Spread.txt.
        public static bool SpreadOf(int file, out BSLevelSpread spread)
        {
            Ensure();
            spread = default;
            if (!_files.TryGetValue(file, out var p) || !p.hasSpread || p.spread == null) return false;
            var s = p.spread;
            spread = new BSLevelSpread
            {
                Slide = s.slide, Spin = s.spin, Lift = s.lift, Wagon = s.wagon, Added = s.added,
                Obstacle = Kind(s.obstacle), Obstacle2 = Kind(s.obstacle2),
            };
            return true;
        }

        static BSObstacleKind Kind(string s) => !string.IsNullOrEmpty(s) && Enum.TryParse(s, true, out BSObstacleKind k) ? k : BSObstacleKind.None;

        /// A level the game can play: one stage, a table, pieces.
        static BSLevelData Good(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            BSLevelData d;
            try { d = JsonUtility.FromJson<BSLevelData>(json); }
            catch (ArgumentException) { return null; }
            if (d == null || d.moveCount < 1 || d.stages == null || d.stages.Count == 0) return null;
            var s = d.stages[0];
            if (s.objects == null || s.objects.Count == 0 || s.tables == null || s.tables.Count == 0) return null;
            return d;
        }

        /// Ask again at the next chance (coming back to the game).
        public static void Soon() => _now = true;

        /// Runs as long as the game: asks when told to, and every half minute while not in a level.
        public static IEnumerator Loop()
        {
            var wait = new WaitForSecondsRealtime(1f);
            for (;;)
            {
                var gm = BSGameManager.Instance;
                bool free = gm == null || gm.State == BSGameState.Menu;
                if (!_checking && (_now || (free && Time.realtimeSinceStartup - _at >= Every)))
                {
                    _now = false;
                    _at = Time.realtimeSinceStartup;
                    yield return Check();
                }
                yield return wait;
            }
        }

        static IEnumerator Check()
        {
            Ensure();
            _checking = true;
            try
            {
                string text = null;
                yield return BSBackend.Fetch("/config/level-patches?label=" + Uri.EscapeDataString(_m.label ?? ""), (code, t) => { if (code == 200) text = t; });
                Manifest m = null;
                try { if (text != null) m = JsonUtility.FromJson<Manifest>(text); }
                catch (ArgumentException) { }
                if (m == null || !m.success || m.same || string.IsNullOrEmpty(m.label)) yield break;

                // Every new file first; one missing or bad and nothing changes (asked again in half a minute).
                var want = new List<PFile>();
                if (m.enabled && m.files != null)
                    foreach (var f in m.files) if (f.j && !File.Exists(FilePath(f.f, f.v))) want.Add(f);
                var got = new Dictionary<int, string>();
                for (int i = 0; i < want.Count; i += Chunk)
                {
                    var ids = new List<string>();
                    for (int k = i; k < Mathf.Min(want.Count, i + Chunk); k++) ids.Add(want[k].f.ToString());
                    string ft = null;
                    yield return BSBackend.Fetch("/config/level-patches/files?ids=" + string.Join(",", ids), (code, t) => { if (code == 200) ft = t; });
                    Files fs = null;
                    try { if (ft != null) fs = JsonUtility.FromJson<Files>(ft); }
                    catch (ArgumentException) { }
                    if (fs?.files == null) yield break;
                    foreach (var it in fs.files) if (Good(it.json) != null) got[it.f * 100000 + it.v] = it.json;
                }
                foreach (var f in want)
                    if (!got.ContainsKey(f.f * 100000 + f.v)) { Debug.LogWarning($"[BoomSmash] level patch {f.f} v{f.v} missing, kept the old ones"); yield break; }

                try
                {
                    Directory.CreateDirectory(Dir);
                    foreach (var f in want) Write(FilePath(f.f, f.v), got[f.f * 100000 + f.v]);
                    Write(ManifestPath, text);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[BoomSmash] level patches not saved: " + e.Message);
                    yield break;
                }
                Use(m);
                Tidy();
                BSPerf.Log($"LEVEL PATCHES {m.label}: {(m.enabled ? "on" : "off")}, files {m.files?.Length ?? 0}, new {want.Count}, order {m.order?.Length ?? 0}");
            }
            finally { _checking = false; }
        }

        static void Write(string path, string text)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        /// Files no longer in use go.
        static void Tidy()
        {
            try
            {
                var keep = new HashSet<string> { Path.GetFileName(ManifestPath) };
                foreach (var f in _files.Values) keep.Add($"{f.f}_{f.v}.json");
                foreach (var path in Directory.GetFiles(Dir))
                    if (!keep.Contains(Path.GetFileName(path))) File.Delete(path);
            }
            catch (Exception) { }
        }
    }
}
