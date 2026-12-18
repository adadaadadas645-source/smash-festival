using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.LowLevel;

namespace BoomSmash
{
    /// What makes a phone stutter, kept in its own file as Royal Smash does: persistentDataPath/perf/perf_<start>.log (Documents/perf on
    /// an iPhone; pull it with devicectl). Every frame that missed its time is written with where that time went (physics, the
    /// game's own code, drawing, the GPU), how many pieces were moving and what the game had just done (Mark); every three
    /// seconds the frame rate and the averages. In the store build (SF_STORE) nothing is written: only the physics is still timed,
    /// which BSDevicePerf needs.
    public class BSPerf : MonoBehaviour
    {
#if SF_STORE
        public static readonly bool On = false;
#else
        public static readonly bool On = true;
#endif

        const float HitchMs = 25f, SummaryEvery = 3f, ResumedMs = 5000f;
        const int Kept = 12, KeptFiles = 8;

        static BSPerf _it;
        static readonly string[] _marks = new string[Kept];
        static readonly float[] _markAt = new float[Kept];
        static int _next;
        static StreamWriter _file;
        static readonly object _lock = new object();

        int _frames, _hitches, _lastGc, _shots, _steps;
        float _worst, _since;
        bool _away;
        readonly StringBuilder _line = new StringBuilder(512);
        readonly FrameTiming[] _timing = new FrameTiming[1];
        double _cpuSum, _gpuSum, _gpuWorst;

        // ---------------------------------------------------------------- The parts of a frame

        static readonly string[] Parts = { "Initialization", "EarlyUpdate", "FixedUpdate", "PreUpdate", "Update", "PreLateUpdate", "PostLateUpdate" };
        static readonly string[] Names = { "start", "input", "physics+fixed", "pre", "scripts", "late", "render" };
        // Last one: the physics alone, inside FixedUpdate.
        static readonly double[] _took = new double[8], _last = new double[8], _sum = new double[8];
        static readonly long[] _from = new long[8];
        static int _stepsNow, _stepsLast;
        static readonly double MsPerTick = 1000.0 / System.Diagnostics.Stopwatch.Frequency;

        static PlayerLoopSystem Clock(int part, bool start) => new PlayerLoopSystem
        {
            type = typeof(BSPerf),
            updateDelegate = start
                ? () => _from[part] = System.Diagnostics.Stopwatch.GetTimestamp()
                : (PlayerLoopSystem.UpdateFunction)(() =>
                {
                    _took[part] += (System.Diagnostics.Stopwatch.GetTimestamp() - _from[part]) * MsPerTick;
                    if (part == 7) _stepsNow++;
                })
        };

        static PlayerLoopSystem[] Around(PlayerLoopSystem[] list, int at, int part)
        {
            var r = new System.Collections.Generic.List<PlayerLoopSystem>(list);
            r.Insert(at + 1, Clock(part, false));
            r.Insert(at, Clock(part, true));
            return r.ToArray();
        }

        static void WatchLoop()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                var s = loop.subSystemList[i];
                int part = Array.IndexOf(Parts, s.type.Name);
                if (part < 0 || s.subSystemList == null || s.subSystemList.Length == 0) continue;
                var inner = s.subSystemList;
                if (part == 2)
                {
                    int p = Array.FindIndex(inner, x => x.type != null && x.type.Name == "PhysicsFixedUpdate");
                    if (p >= 0) inner = Around(inner, p, 7);
                }
                var all = new PlayerLoopSystem[inner.Length + 2];
                all[0] = Clock(part, true);
                inner.CopyTo(all, 1);
                all[all.Length - 1] = Clock(part, false);
                s.subSystemList = all;
                loop.subSystemList[i] = s;
            }
            PlayerLoop.SetPlayerLoop(loop);
        }

        // ---------------------------------------------------------------- Beginning, the file

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            // A line without its stack trace: on a phone the trace is the slow part of it.
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            if (Application.isEditor || _it != null) return;
            var go = new GameObject("Perf");
            DontDestroyOnLoad(go);
            _it = go.AddComponent<BSPerf>();
            _it._lastGc = GC.CollectionCount(0);
            _it._since = Time.realtimeSinceStartup;
            WatchLoop();
            if (!On) return;
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "perf");
                Directory.CreateDirectory(dir);
                var old = Directory.GetFiles(dir, "perf_*.log");
                Array.Sort(old);
                for (int i = 0; i < old.Length - (KeptFiles - 1); i++) File.Delete(old[i]);
                _file = new StreamWriter(Path.Combine(dir, $"perf_{DateTime.Now:yyyyMMdd_HHmmss}.log"), false, new UTF8Encoding(false)) { AutoFlush = true };
                _file.WriteLine($"# {Application.version} {SystemInfo.deviceModel} {SystemInfo.operatingSystem} {SystemInfo.systemMemorySize} MB {Screen.width}x{Screen.height}");
                Log($"phone {SystemInfo.deviceModel} {SystemInfo.operatingSystem} {SystemInfo.processorType} x{SystemInfo.processorCount} | {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsMemorySize} MB | {Screen.currentResolution.refreshRateRatio.value:0} Hz | started in {Time.realtimeSinceStartup:0.0} s");
                Application.lowMemory += () => Log("LOW MEMORY");
                Application.logMessageReceivedThreaded += (message, stack, type) =>
                {
                    if (type == LogType.Log) return;
                    Write(type + ": " + message + (type == LogType.Warning ? "" : "\n" + stack));
                };
            }
            catch (Exception e) { Debug.LogWarning("perf log not opened: " + e.Message); }
        }

        static void Write(string line)
        {
            if (_file == null) return;
            lock (_lock)
            {
                try { _file.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + line); }
                catch (Exception) { }
            }
        }

        /// Something the game just did, written with the next stutter.
        public static void Mark(string what)
        {
            if (_it == null || !On) return;
            _marks[_next] = what;
            _markAt[_next] = Time.realtimeSinceStartup;
            _next = (_next + 1) % Kept;
            if (what == "shot") _it._shots++;
            if (what.StartsWith("page ") || what.StartsWith("tab ") || what.StartsWith("level ")) Log(what);
        }

        /// A thing worth knowing, in the perf file and in the phone's own log (adb logcat -s Unity, lines beginning with "SF").
        /// Never a password, a token or a receipt.
        public static void Log(string what)
        {
            if (!On) return;
            Debug.Log("SF " + what);
            Write(what);
        }

        /// How long the physics took in the last frame, in milliseconds.
        public static float PhysicsMs => (float)_last[7];

        public static float Now => _it == null ? 0f : Time.realtimeSinceStartup;

        /// A step begun at `from` (Now), written when it was long enough to matter.
        public static void Took(string what, float from)
        {
            if (_it == null || !On) return;
            float ms = (Time.realtimeSinceStartup - from) * 1000f;
            if (ms >= 3f) Write($"slow {what}: {ms:0.0} ms");
        }

        // ---------------------------------------------------------------- Every frame

        void OnApplicationPause(bool paused) { if (paused) _away = true; Log(paused ? "app paused" : "app back"); }
        void OnApplicationFocus(bool focus) { if (!focus) _away = true; }

        void Update()
        {
            // What is complete here is the frame before this one, as is unscaledDeltaTime.
            for (int i = 0; i < _took.Length; i++)
            {
                // This frame's first parts are under way already: they count for it, not for the last one.
                bool begun = i < 4 || i == 7;
                _last[i] = begun ? _early[i] : _took[i];
                _early[i] = begun ? _took[i] : 0;
                _took[i] = 0;
                _sum[i] += _last[i];
            }
            _stepsLast = _stepsEarly;
            _stepsEarly = _stepsNow;
            _stepsNow = 0;
            _steps += _stepsLast;
            if (!On) return;

            FrameTimingManager.CaptureFrameTimings();
            bool timed = FrameTimingManager.GetLatestTimings(1, _timing) > 0;
            double cpu = timed ? _timing[0].cpuMainThreadFrameTime : 0, gpu = timed ? _timing[0].gpuFrameTime : 0;

            float ms = Time.unscaledDeltaTime * 1000f, now = Time.realtimeSinceStartup;
            int gc = GC.CollectionCount(0);
            if (ms > ResumedMs || (_away && ms > HitchMs))
            {
                Write($"resumed after {ms / 1000f:0.0} s away");
                Clear(now, gc);
                return;
            }
            _away = false;
            _frames++;
            _worst = Mathf.Max(_worst, ms);
            _cpuSum += cpu;
            _gpuSum += gpu;
            _gpuWorst = Math.Max(_gpuWorst, gpu);
            if (ms > HitchMs)
            {
                _hitches++;
                _line.Clear();
                _line.Append("HITCH ").Append(ms.ToString("0")).Append(" ms |");
                for (int i = 0; i < Names.Length; i++)
                    if (_last[i] >= 0.5) _line.Append(' ').Append(Names[i]).Append(' ').Append(_last[i].ToString("0.0"));
                _line.Append(" (physics ").Append(_last[7].ToString("0.0")).Append(" in ").Append(_stepsLast).Append(" steps)");
                _line.Append(" | cpu ").Append(cpu.ToString("0.0")).Append(" gpu ").Append(gpu.ToString("0.0"));
                if (ms >= 60f) Scene(); // counting everything costs a moment of its own
                if (gc != _lastGc) _line.Append(" | GC");
                _line.Append(" | before:");
                for (int i = 1; i <= Kept; i++)
                {
                    int k = (_next - i + Kept) % Kept;
                    if (_marks[k] == null || now - _markAt[k] > 0.6f) break;
                    _line.Append(' ').Append(_marks[k]).Append('@').Append(((now - _markAt[k]) * 1000f).ToString("0"));
                }
                Write(_line.ToString());
            }
            _lastGc = gc;
            if (now - _since < SummaryEvery) return;

            _line.Clear();
            _line.Append((_frames / (now - _since)).ToString("0.0")).Append(" fps, worst ").Append(_worst.ToString("0")).Append(" ms, hitches ").Append(_hitches).Append(" | avg");
            for (int i = 0; i < Names.Length; i++) _line.Append(' ').Append(Names[i]).Append(' ').Append((_sum[i] / _frames).ToString("0.0"));
            _line.Append(" (physics ").Append((_sum[7] / _frames).ToString("0.0")).Append(", steps ").Append(((float)_steps / _frames).ToString("0.0")).Append(')');
            _line.Append(" | cpu ").Append((_cpuSum / _frames).ToString("0.0")).Append(" gpu ").Append((_gpuSum / _frames).ToString("0.0")).Append(" worst ").Append(_gpuWorst.ToString("0.0"));
            _line.Append(" | shots ").Append(_shots);
            Scene();
            _line.Append(" | mono ").Append(UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20).Append(" MB, all ").Append(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20)
                .Append(" MB, gfx ").Append(UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20).Append(" MB | battery ").Append((SystemInfo.batteryLevel * 100f).ToString("0"));
            Write(_line.ToString());
            Clear(now, gc);
        }

        readonly double[] _early = new double[8];
        int _stepsEarly;

        void Clear(float now, int gc)
        {
            _away = false;
            _frames = _hitches = _shots = _steps = 0;
            _worst = 0f;
            _cpuSum = _gpuSum = _gpuWorst = 0;
            Array.Clear(_sum, 0, _sum.Length);
            _since = now;
            _lastGc = gc;
        }

        void Scene()
        {
            var gm = BSGameManager.Instance;
            int awake = 0, bodies = 0;
            foreach (var b in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
            {
                bodies++;
                if (!b.isKinematic && !b.IsSleeping()) awake++;
            }
            _line.Append(" | ").Append(gm != null ? gm.State.ToString() : "-").Append(" L").Append(gm != null ? gm.CurrentLevel : 0)
                .Append(" bodies ").Append(awake).Append('/').Append(bodies)
                .Append(" particles ").Append(FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude).Length);
        }
    }
}
