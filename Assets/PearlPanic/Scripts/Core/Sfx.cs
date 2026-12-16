using System.Collections.Generic;
using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// Plays the game's music and sound effects from audio files in Assets/PearlPanic/Resources/Audio
    /// (Incompetech music and Pixabay sounds). A missing file is just silent, so the game still runs.
    /// Press M to mute.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const string MuteKey = "PearlPanic_Muted";

        // Sound names used by the game -> file name in Resources/Audio
        static readonly Dictionary<string, string> Files = new Dictionary<string, string>
        {
            { "pearl", "pearl" }, { "pearlPink", "pearl" }, { "pearlBlack", "pearl" },
            { "hurt", "hurt" },
            { "air", "air" },
            { "dash", "dash" },
            { "warn", "warning" }, { "low", "warning" }, { "tick", "warning" },
            { "lunge", "lunge" },
            { "click", "click" }, { "select", "click" },
            { "quota", "win" }, { "clear", "win" },
            { "lose", "lose" }, { "gameover", "lose" },
        };

        // Pitch per sound, so one file can cover several moments (e.g. higher for rarer pearls)
        static readonly Dictionary<string, float> Pitches = new Dictionary<string, float>
        {
            { "pearlPink", 1.2f }, { "pearlBlack", 1.45f }, { "low", 0.8f }, { "tick", 1.3f }, { "select", 1.3f },
        };

        static Sfx instance;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sfxSource;
        AudioSource musicSource;
        AudioClip gameMusic, menuMusic;

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MuteKey, 0) == 1;
            set { PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); AudioListener.volume = value ? 0f : 1f; }
        }

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("Audio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Sfx>();
        }

        void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0.4f;
            AudioListener.volume = Muted ? 0f : 1f;

            foreach (string file in new HashSet<string>(Files.Values))
            {
                AudioClip clip = Resources.Load<AudioClip>("Audio/" + file);
                if (clip != null) clips[file] = clip;
            }
            gameMusic = Resources.Load<AudioClip>("Audio/music_game");
            menuMusic = Resources.Load<AudioClip>("Audio/music_menu");
            if (menuMusic == null) menuMusic = gameMusic;
        }

        public static void Play(string id, float volume = 1f, float pitch = 1f)
        {
            if (instance == null) Ensure();
            if (!Files.TryGetValue(id, out string file)) return;
            if (!instance.clips.TryGetValue(file, out AudioClip clip)) return; // no file yet: silent
            float p = Pitches.TryGetValue(id, out float extra) ? extra : 1f;
            instance.sfxSource.pitch = pitch * p;
            instance.sfxSource.PlayOneShot(clip, volume);
        }

        /// <summary>Starts or stops the music. menu = true plays the menu track.</summary>
        public static void Music(bool on, bool menu = false)
        {
            if (instance == null) Ensure();
            AudioSource m = instance.musicSource;
            AudioClip wanted = menu ? instance.menuMusic : instance.gameMusic;
            if (!on || wanted == null) { m.Stop(); return; }
            if (m.clip != wanted || !m.isPlaying) { m.clip = wanted; m.Play(); }
        }

        public static void MusicPitch(float pitch)
        {
            if (instance != null) instance.musicSource.pitch = pitch;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
