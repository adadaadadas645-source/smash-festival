using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public class BSAudioManager : MonoBehaviour
    {
        public static BSAudioManager Instance { get; private set; }

        AudioSource _sfx;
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
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _ui = gameObject.AddComponent<AudioSource>(); // its own source, so the pitch of the hits never bends it
            _ui.playOnAwake = false;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = 0.35f;
            SoundOn = PlayerPrefs.GetInt("bs_sound", 1) == 1;
            MusicOn = PlayerPrefs.GetInt("bs_music", 1) == 1;
            HapticsOn = PlayerPrefs.GetInt("bs_haptics", 1) == 1;

            foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
            {
                if (c != null) _clips[c.name] = c;
            }
        }

        /// The loop under the app: "music_game", or "music_loading" while a level is on its way.
        public void SetTrack(string track)
        {
            _track = track;
            PlayMusic();
        }

        public void PlayUi(string clipName)
        {
            if (SoundOn && _ui != null && clipName != null && _clips.TryGetValue(clipName, out var clip)) _ui.PlayOneShot(clip, 0.9f);
        }

        public void PlayMusic()
        {
            if (_music == null || !_clips.TryGetValue(_track, out var clip)) return;
            if (_music.clip == clip && _music.isPlaying) return;
            _music.clip = clip;
            _music.mute = !MusicOn;
            if (MusicOn) _music.Play();
        }

        public void ApplySettings()
        {
            PlayerPrefs.SetInt("bs_sound", SoundOn ? 1 : 0);
            PlayerPrefs.SetInt("bs_music", MusicOn ? 1 : 0);
            PlayerPrefs.SetInt("bs_haptics", HapticsOn ? 1 : 0);
            PlayerPrefs.Save();
            if (_sfx != null) _sfx.mute = !SoundOn;
            if (_music != null)
            {
                _music.mute = !MusicOn;
                if (MusicOn && !_music.isPlaying && _music.clip != null) _music.Play();
            }
        }

        public void Play(string clipName, float volume = 0.85f, float pitchSpread = 0.06f, float minInterval = 0.045f)
        {
            if (!SoundOn || _sfx == null || string.IsNullOrEmpty(clipName)) return;
            if (!_clips.TryGetValue(clipName, out var clip)) return;

            float now = Time.unscaledTime;
            if (_sfxThrottleDict.TryGetValue(clipName, out float last) && now - last < minInterval)
                return;
            _sfxThrottleDict[clipName] = now;

            _sfx.pitch = 1f + Random.Range(-pitchSpread, pitchSpread);
            _sfx.PlayOneShot(clip, volume);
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
        static readonly string[] TntBreak = { "smash" }, WormholeBreak = { "firework2" };

        public void PlayCannon() => PlayAny(FireClips, 0.95f, 0.05f, 0.03f);

        /// The ball striking a piece.
        public void PlayHitForCategory(BSObjectCategory cat, float speed)
        {
            if (speed < 2.2f) return;
            PlayAny(cat switch
            {
                BSObjectCategory.Box => WoodHit,
                BSObjectCategory.Stone => StoneHit,
                BSObjectCategory.Ice => IceHit,
                BSObjectCategory.JamJar => JarHit,
                _ => TinHit
            }, Mathf.Clamp01(speed / 18f) * 0.85f);
        }

        /// A piece knocking into another one, the table or the ground.
        public void PlayFallForCategory(BSObjectCategory cat, float speed)
        {
            if (speed < 2.2f) return;
            PlayAny(cat switch
            {
                BSObjectCategory.Box => WoodFall,
                BSObjectCategory.Stone => StoneFall,
                BSObjectCategory.Ice => IceFall,
                BSObjectCategory.JamJar => IceFall,
                _ => TinFall
            }, Mathf.Clamp01(speed / 18f) * 0.75f);
        }

        public void PlayBreakForCategory(BSObjectCategory cat) =>
            PlayAny(cat switch
            {
                BSObjectCategory.Box => WoodBreak,
                BSObjectCategory.Stone => StoneBreak,
                BSObjectCategory.Ice => IceBreak,
                BSObjectCategory.JamJar => JarBreak,
                BSObjectCategory.Tnt => TntBreak,
                BSObjectCategory.Wormhole => WormholeBreak,
                _ => TinBreak
            }, 0.95f);

        public void VibrateLight()
        {
            if (!HapticsOn) return;
#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
