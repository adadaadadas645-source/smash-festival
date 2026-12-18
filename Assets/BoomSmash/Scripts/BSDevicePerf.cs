using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoomSmash
{
    /// What the game asks of an Android phone, by what the phone is: how many pixels are drawn, how smooth the edges and
    /// how fine the shadows are. After Royal Smash's DevicePerf, measured there on the same phones. An iPhone keeps the
    /// project's own settings: they are all fast enough.
    public class BSDevicePerf : MonoBehaviour
    {
        public enum Kind { Low, Mid, High }

        /// How strong the phone is; an iPhone, and the editor, count as High.
        public static Kind Tier { get; private set; } = Kind.High;

        /// What the GPU is given: 2 all of it, 1 for a modest GPU, 0 the least. It steps down by itself when a level cannot
        /// hold its frame rate, and the step is kept for the next launch.
        public static int Gfx { get; private set; } = 2;
        const string GfxKey = "bs_gfx_2";

        /// A level under this many frames a second in two windows running: one step down.
        const float Window = 2f, Low = 52f;

        float _since, _physics;
        int _frames, _lowRuns;
        static bool _background, _sweeping;

        /// By memory and cores, the lower of the two, and no more than its GPU can keep up with: a cheap phone may have 8 GB and
        /// a weak GPU. (A phone sold with 3 GB tells of some 2.8, one with 8 GB of some 7.5.)
        static Kind Sort()
        {
            int mem = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount;
            var byMemory = mem <= 0 ? Kind.Mid : mem <= 3200 ? Kind.Low : mem >= 7000 ? Kind.High : Kind.Mid;
            var byCores = cores <= 4 ? Kind.Low : cores >= 8 ? Kind.High : Kind.Mid;
            var kind = byMemory < byCores ? byMemory : byCores;
            if (KnownLow(SystemInfo.deviceModel)) kind = Kind.Low;
            else if (kind == Kind.High && Modest(SystemInfo.graphicsDeviceName)) kind = Kind.Mid;
            return kind;
        }

        /// Phones known to be weak whatever they say of themselves: Moto E, and the cheapest lines of the others.
        static bool KnownLow(string model) => Regex.IsMatch(model ?? "", @"moto e|redmi a\d|redmi [789]a|sm-a0\d|galaxy a0\d|cph21[2-5]\d|nokia [12]\b", RegexOptions.IgnoreCase);

        /// How finely the physics reckons the standing pieces once a level has settled (BSGameManager): while it settles it is
        /// always 50 and 12.
        public static (int position, int velocity) Solver => Tier switch { Kind.Low => (14, 4), Kind.Mid => (24, 6), _ => (50, 12) };

        /// How many pieces may burst in one frame; the rest follow in the next ones (BSBurstLine).
        public static int BurstsAtOnce => Tier switch { Kind.Low => 2, Kind.Mid => 3, _ => 6 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Application.platform != RuntimePlatform.Android) return;
            Tier = Sort();
            Gfx = Mathf.Min((int)Tier, PlayerPrefs.GetInt(GfxKey, 2));
            if (Tier == Kind.Low) QualitySettings.globalTextureMipmapLimit = 1;
            Application.lowMemory += () => { if (!_background) Sweep(); };
            // After a slow frame the physics catches up by this much at most, or the catching up makes the next one slow too.
            Time.maximumDeltaTime = 0.05f;
            Look();
            var go = new GameObject("DevicePerf");
            DontDestroyOnLoad(go);
            go.AddComponent<BSDevicePerf>();
        }

        /// GPUs that cannot draw the full look at a phone's full resolution at 60.
        static bool Modest(string name)
        {
            name = (name ?? "").ToLowerInvariant();
            if (name.Contains("powervr")) return true;
            if (name.Contains("mali"))
            {
                if (name.Contains("mali-g5") || name.Contains("mali-g3") || name.Contains("mali-t")) return true;
                var m = Regex.Match(name, @"mc(\d+)");
                return m.Success && int.Parse(m.Groups[1].Value) <= 4;
            }
            var a = Regex.Match(name, @"adreno[^0-9]*(\d+)");
            return a.Success && int.Parse(a.Groups[1].Value) < 640;
        }

        static void Look()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.msaaSampleCount = Gfx >= 2 ? 4 : Gfx == 1 ? 2 : 1;
                urp.mainLightShadowmapResolution = Gfx >= 2 ? 2048 : 1024;
            }
            // The frame rate sets the pace, not the panel, which halves it on a slow frame.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        /// No more pixels than a sharp picture needs, counted on the short side.
        static void Size()
        {
            int cap = Gfx <= 0 ? 720 : Gfx == 1 ? 900 : 1200;
            int w = Display.main.systemWidth, h = Display.main.systemHeight, side = Mathf.Min(w, h);
            float k = side > cap ? cap / (float)side : 1f;
            Screen.SetResolution(Mathf.RoundToInt(w * k), Mathf.RoundToInt(h * k), FullScreenMode.FullScreenWindow);
            BSPerf.Log($"DEVICE {Tier}, gfx {Gfx}: {Mathf.RoundToInt(w * k)}x{Mathf.RoundToInt(h * k)} of {w}x{h}");
        }

        /// Once the first frames are out: set before them, Android's frame pacing stays locked at 30.
        IEnumerator Start()
        {
            yield return null;
            yield return null;
            Size();
            yield return null;
            Look();
        }

        void OnApplicationPause(bool paused) => _background = paused;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var gm = BSGameManager.Instance;
            // A long frame is a page being made or the app coming back: not the drawing's fault.
            if (dt > 0.25f || gm == null || gm.State != BSGameState.Playing) { _since = _physics = 0f; _frames = 0; return; }
            _since += dt;
            _physics += BSPerf.PhysicsMs;
            _frames++;
            if (_since < Window) return;
            // Slow from the physics, not from the drawing: fewer pixels would only blur it.
            float fps = _physics / _frames > 5f ? 60f : _frames / _since;
            _since = _physics = 0f;
            _frames = 0;
            _lowRuns = fps < Low ? _lowRuns + 1 : 0;
            if (_lowRuns < 2 || Gfx <= 0) return;
            _lowRuns = 0;
            Gfx--;
            PlayerPrefs.SetInt(GfxKey, Gfx);
            PlayerPrefs.Save();
            BSPerf.Log($"DEVICE {fps:0} fps in a level, one step down");
            Look();
            Size();
        }

        /// Frees what the last level made and nothing uses any more, while the loading screen covers everything. Never on the
        /// way to the background: Android waits on the game then, and would call it frozen.
        public static void Sweep()
        {
            if (_sweeping || _background || Application.platform != RuntimePlatform.Android) return;
            _sweeping = true;
            float began = BSPerf.Now;
            Resources.UnloadUnusedAssets().completed += _ =>
            {
                _sweeping = false;
                GC.Collect();
                BSPerf.Took("sweep", began);
            };
        }
    }
}
