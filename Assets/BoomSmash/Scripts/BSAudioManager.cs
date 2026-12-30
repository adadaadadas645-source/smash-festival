using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public class BSAudioManager : MonoBehaviour
    {
        public static BSAudioManager Instance { get; private set; }

        // Each sound has its pitch to itself: on one shared source a new sound bent the ones still ringing.
        readonly AudioSource[] _sfx = new AudioSource[10];
        int _next;
        // The cannon has its own: in a quick volley the falling pieces used to take its sources and cut the shot off.
        readonly AudioSource[] _shots = new AudioSource[8];
        int _nextShot;
        AudioSource _music;
        AudioSource _ui;
        string _track = "music_game";
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _sfxThrottleDict = new Dictionary<string, float>();

        public bool SoundOn { get; set; } = true;
        public bool MusicOn { get; set; } = true;
        public bool HapticsOn { get; set; } = true;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < _sfx.Length; i++)
            {
                _sfx[i] = gameObject.AddComponent<AudioSource>();
                _sfx[i].playOnAwake = false;
            }
            for (int i = 0; i < _shots.Length; i++)
            {
                _shots[i] = gameObject.AddComponent<AudioSource>();
                _shots[i].playOnAwake = false;
                _shots[i].priority = 0;
            }
            var ears = FindAnyObjectByType<AudioListener>();
            if (ears != null && ears.GetComponent<BSSoundLimiter>() == null) ears.gameObject.AddComponent<BSSoundLimiter>();
            _ui = gameObject.AddComponent<AudioSource>(); // its own source, so the pitch of the hits never bends it
            _ui.playOnAwake = false;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = 0.35f;
            SoundOn = PlayerPrefs.GetInt("bs_sound", 1) == 1;
            MusicOn = PlayerPrefs.GetInt("bs_music", 1) == 1;
            HapticsOn = PlayerPrefs.GetInt("bs_haptics", 1) == 1;
#if UNITY_IOS && !UNITY_EDITOR
            BSHapticWarm();
#endif

            foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
            {
                if (c == null) continue;
                _clips[c.name] = c;
                // In memory from the start: a sound first read when it is wanted comes late, and holds the frame up.
                if (!c.name.StartsWith("music")) c.LoadAudioData();
            }
        }

        /// The loop under the app: "music_game" (the one our server chose, BSEconomy.Music, when the game has it).
        public void SetTrack(string track)
        {
            _track = track;
            PlayMusic();
        }

        bool _hushed;

        /// Silence while a level is on its way (its loading screen); the music goes on from where it was after.
        public void Hush(bool on)
        {
            _hushed = on;
            if (_music == null) return;
            if (on) _music.Pause();
            else PlayMusic();
        }

        string Resolve(string track)
        {
            if (track != "music_game") return track;
            string chosen = BSEconomy.Music;
            return !string.IsNullOrEmpty(chosen) && _clips.ContainsKey(chosen) ? chosen : track;
        }

        public void PlayUi(string clipName)
        {
            if (SoundOn && _ui != null && clipName != null && _clips.TryGetValue(clipName, out var clip)) _ui.PlayOneShot(clip, 0.9f);
        }

        public void PlayMusic()
        {
            if (_music == null || !_clips.TryGetValue(Resolve(_track), out var clip)) return;
            if (_hushed)
            {
                if (_music.clip != clip) { _music.Stop(); _music.clip = clip; }
                return;
            }
            if (_music.clip == clip && _music.isPlaying) return;
            _music.mute = !MusicOn;
            if (_music.clip == clip && _music.time > 0f)
            {
                // Paused (the loading screen): on from where it stopped.
                if (MusicOn) _music.UnPause();
                if (MusicOn && !_music.isPlaying) _music.Play();
                return;
            }
            _music.clip = clip;
            if (MusicOn) _music.Play();
        }

        public void ApplySettings()
        {
            PlayerPrefs.SetInt("bs_sound", SoundOn ? 1 : 0);
            PlayerPrefs.SetInt("bs_music", MusicOn ? 1 : 0);
            PlayerPrefs.SetInt("bs_haptics", HapticsOn ? 1 : 0);
            PlayerPrefs.Save();
            foreach (var s in _sfx) if (s != null) s.mute = !SoundOn;
            foreach (var s in _shots) if (s != null) s.mute = !SoundOn;
            if (_music != null)
            {
                _music.mute = !MusicOn;
                if (MusicOn && !_hushed && !_music.isPlaying && _music.clip != null) _music.UnPause();
                if (MusicOn && !_hushed && !_music.isPlaying && _music.clip != null) _music.Play();
            }
        }

        public void Play(string clipName, float volume = 0.85f, float pitchSpread = 0.06f, float minInterval = 0.045f)
        {
            if (!SoundOn || string.IsNullOrEmpty(clipName)) return;
            if (!_clips.TryGetValue(clipName, out var clip)) return;

            float now = Time.unscaledTime;
            if (_sfxThrottleDict.TryGetValue(clipName, out float last) && now - last < minInterval)
                return;
            _sfxThrottleDict[clipName] = now;

            // A free source, or else the one that has been playing longest.
            int at = -1, busy = 0;
            for (int i = 0; i < _sfx.Length; i++)
            {
                int k = (_next + i) % _sfx.Length;
                if (_sfx[k].isPlaying) busy++;
                else if (at < 0) at = k;
            }
            if (at < 0) at = _next;
            _next = (at + 1) % _sfx.Length;
            var source = _sfx[at];
            if (source == null) return;
            source.Stop();
            source.pitch = 1f + Random.Range(-pitchSpread, pitchSpread);
            // Many at once: each a little softer, as in Royal Smash, so together they stay clear and under the shots.
            source.PlayOneShot(clip, volume / (1f + 0.12f * Mathf.Max(0, busy - 2)));
        }

        /// One of several takes, at random.
        public void PlayAny(string[] clipNames, float volume = 0.85f, float pitchSpread = 0.06f, float minInterval = 0.045f) =>
            Play(clipNames[Random.Range(0, clipNames.Length)], volume, pitchSpread, minInterval);

        static readonly string[] FireClips = { "fire1", "fire2" };
        static readonly string[] TinHit = { "hit1", "hit2", "hit3" }, TinFall = { "fallTin1", "fallTin2" }, TinBreak = { "breakTin" };
        static readonly string[] WoodHit = { "hitWood1", "hitWood2" }, WoodFall = { "fallWood1", "fallWood2" }, WoodBreak = { "woodSplinter" };
        static readonly string[] StoneHit = { "hitStone" }, StoneFall = { "fallStone" }, StoneBreak = { "stoneBreak1", "stoneBreak2" };
        static readonly string[] IceHit = { "hitGlass1", "hitGlass2" }, IceFall = { "fallIce1", "fallIce2" }, IceBreak = { "breakIce1", "breakIce2" };
        static readonly string[] JarHit = { "hitJar1", "hitJar2" }, JarBreak = { "breakJar" };
        static readonly string[] SoftHit = { "hitJelly1", "hitJelly2" }, SoftFall = { "fallJelly" };
        static readonly string[] TntBreak = { "smash" }, WormholeBreak = { "firework2" };

        /// What a piece sounds like: what it looks made of, not how it behaves (the heart box and the party hat
        /// weigh and fall as the drum does, but they are painted wood and card, as in Royal Smash).
        enum Stuff { Tin, Wood, Stone, Ice, Jar, Soft }

        static Stuff StuffOf(int type)
        {
            if (type == 2) return Stuff.Soft;
            if (type == 3) return Stuff.Wood;
            return BSSmashObject.CategoryOf(type) switch
            {
                BSObjectCategory.Box => Stuff.Wood,
                BSObjectCategory.Stone => Stuff.Stone,
                BSObjectCategory.Ice => Stuff.Ice,
                BSObjectCategory.JamJar => Stuff.Jar,
                _ => Stuff.Tin
            };
        }

        /// Every shot is heard to its end, however quickly they follow one another.
        public void PlayCannon()
        {
            if (!SoundOn || !_clips.TryGetValue(FireClips[_nextShot % FireClips.Length], out var clip)) return;
            var source = _shots[_nextShot++ % _shots.Length];
            source.clip = clip;
            source.volume = 1f;
            source.pitch = 1f + Random.Range(-0.05f, 0.05f);
            source.Play();
        }

        float _struckAt = -1f;
        Stuff _struck;

        /// The ball striking a piece.
        public void PlayHit(int type, float speed)
        {
            if (speed < 2.2f) return;
            _struck = StuffOf(type);
            _struckAt = Time.unscaledTime;
            PlayAny(_struck switch
            {
                Stuff.Wood => WoodHit,
                Stuff.Stone => StoneHit,
                Stuff.Ice => IceHit,
                Stuff.Jar => JarHit,
                Stuff.Soft => SoftHit,
                _ => TinHit
            }, Mathf.Clamp01(speed / 18f) * 0.85f);
        }

        /// A piece knocking into another one, the table or the ground.
        public void PlayFall(int type, float speed)
        {
            if (speed < 2.2f) return;
            var stuff = StuffOf(type);
            // Just after a blow what the ball struck is what is heard; pieces of another kind beside it keep quiet.
            float share = stuff != _struck && Time.unscaledTime - _struckAt < 0.15f ? 0.3f : 1f;
            PlayAny(stuff switch
            {
                Stuff.Wood => WoodFall,
                Stuff.Stone => StoneFall,
                Stuff.Ice => IceFall,
                Stuff.Jar => IceFall,
                Stuff.Soft => SoftFall,
                _ => TinFall
            }, Mathf.Clamp01(speed / 18f) * 0.75f * share);
        }

        public void PlayBreak(int type)
        {
            var cat = BSSmashObject.CategoryOf(type);
            PlayAny(cat == BSObjectCategory.Tnt ? TntBreak : cat == BSObjectCategory.Wormhole ? WormholeBreak : StuffOf(type) switch
            {
                Stuff.Wood => WoodBreak,
                Stuff.Stone => StoneBreak,
                Stuff.Ice => IceBreak,
                Stuff.Jar => JarBreak,
                Stuff.Soft => SoftFall,
                _ => TinBreak
            }, 0.95f);
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSHapticTap(int kind);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSHapticKnock(float strength);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BSHapticWarm();
#endif
        float _tickAt;

        /// A small tick under the finger, for each step of something that climbs.
        public void Tick()
        {
            if (!HapticsOn || Time.unscaledTime - _tickAt < 0.045f) return;
            _tickAt = Time.unscaledTime;
#if UNITY_IOS && !UNITY_EDITOR
            BSHapticTap(0);
#elif UNITY_ANDROID && !UNITY_EDITOR
            BSAndroidHaptics.Knock(0.22f); // a short light buzz
#endif
        }

        /// One hard knock, when it lands.
        public void Thud()
        {
            if (!HapticsOn) return;
#if UNITY_IOS && !UNITY_EDITOR
            BSHapticTap(1);
#endif
        }

        float _knockAt = -1f, _knock;

        /// A blow in the hand, as strong as what was struck: 0 barely felt, 1 the hardest.
        public void Knock(float strength)
        {
            if (!HapticsOn || strength <= 0f) return;
            // Balls close together: the phone cannot tell them apart, only a clearly harder one goes through.
            float now = Time.unscaledTime;
            if (now - _knockAt < 0.07f && strength <= _knock + 0.1f) return;
            _knockAt = now;
            _knock = strength;
#if UNITY_IOS && !UNITY_EDITOR
            BSHapticKnock(strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
            BSAndroidHaptics.Knock(strength);
#endif
        }

        /// What striking a piece feels like: a paper cone hardly, a can or a jar a little, wood and ice more, stone the most;
        /// a big piece more than a small one.
        public static float KnockOf(int type, Vector3Int size)
        {
            if (BSSmashObject.CategoryOf(type) == BSObjectCategory.Tnt || BSSmashObject.CategoryOf(type) == BSObjectCategory.Wormhole) return 1f;
            float s = StuffOf(type) switch
            {
                Stuff.Soft => 0.2f,
                Stuff.Tin => 0.38f,
                Stuff.Jar => 0.42f,
                Stuff.Ice => 0.55f,
                Stuff.Wood => 0.62f,
                _ => 0.88f
            };
            return Mathf.Min(1f, s + 0.04f * (Mathf.Max(1, size.x * size.y * size.z) - 1));
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// Android's vibrator, on a thread of its own as in Royal Smash: the call into Java can hold a frame up.
    static class BSAndroidHaptics
    {
        static AndroidJavaObject _vibrator;
        static int _sdk;
        static float _waiting;
        static System.Threading.Thread _worker;
        static readonly System.Threading.AutoResetEvent Bell = new System.Threading.AutoResetEvent(false);

        public static void Knock(float strength)
        {
            if (_worker == null)
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                // (This call is also what puts the vibration permission into the app.)
                if (_sdk < 26) { Handheld.Vibrate(); return; }
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                _worker = new System.Threading.Thread(Run) { IsBackground = true, Name = "Haptics" };
                _worker.Start();
            }
            _waiting = strength;
            Bell.Set();
        }

        static void Run()
        {
            AndroidJNI.AttachCurrentThread();
            using var effects = new AndroidJavaClass("android.os.VibrationEffect");
            while (true)
            {
                Bell.WaitOne();
                float s = _waiting;
                try
                {
                    using var e = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)Mathf.Lerp(8f, 32f, s), (int)Mathf.Lerp(45f, 255f, s));
                    _vibrator.Call("vibrate", e);
                }
                catch { }
            }
        }
    }
#endif
}
