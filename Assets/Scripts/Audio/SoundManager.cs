using System.Collections.Generic;
using UnityEngine;

namespace Indigo.Audio
{
    public enum SfxId
    {
        Pickup,
        Drop,
        Place,
        BrewStart,
        BrewLoop,
        BrewDone,
        DeliverySuccess,
        TipCoin,
        LevelUp,
        Purchase,
        DayStart,
        DayEnd,
        CustomerAngry,
        DoorOpen,
        ButtonClick,
        Grind, // appended: inspector entries store the enum as an int
    }

    [System.Serializable]
    public class SfxEntry
    {
        public SfxId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.1f, 3f)] public float pitchMin = 0.95f;
        [Range(0.1f, 3f)] public float pitchMax = 1.05f;
    }

    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        // Volumes come from SettingsService (Settings sliders); master is applied by AudioListener.volume.
        static float SfxVolume => Indigo.UI.SettingsService.SFXVolume;
        static float MusicVolume => Indigo.UI.SettingsService.MusicVolume;

        [Header("SFX library")]
        public SfxEntry[] sfx;

        [Header("Music Playlist")]
        [Tooltip("Pjesme se puštaju nasumičnim redom, jedna za drugom.")]
        public AudioClip[] ambientMusicPlaylist;
        public bool loopMusic = true;

        [Header("Pool")]
        public int sfxSourcePoolSize = 8;

        private Dictionary<SfxId, SfxEntry> _byId;
        private List<AudioSource> _sfxPool;
        private int _nextSource;
        private AudioSource _musicSource;

        bool _temporary; // created by Sfx() in a scene without its own SoundManager

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // The scene's own manager replaces a temporary one; a second real one removes only itself,
                // never its GameObject (in the café that is GameSystems).
                if (Instance._temporary) Destroy(Instance.gameObject);
                else { Destroy(this); return; }
            }
            Instance = this;
            BuildIndex();
            BuildPool();
            BuildMusicSource();
            PlayNextSong();
        }

        void Update()
        {
            if (_musicSource == null) return;
            _musicSource.volume = MusicVolume; // follows the Settings slider live
            if (loopMusic && !_musicSource.isPlaying && _musicSource.clip != null && !_temporary) PlayNextSong();
        }

        int _song = -1;

        void PlayNextSong()
        {
            if (ambientMusicPlaylist == null || ambientMusicPlaylist.Length == 0) return;
            int n = ambientMusicPlaylist.Length;
            // Random order without playing the same song twice in a row
            int next = n == 1 ? 0 : (_song + Random.Range(1, n)) % n;
            if (_song < 0) next = Random.Range(0, n);
            _song = next;
            PlayMusic(ambientMusicPlaylist[_song]);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildIndex()
        {
            _byId = new Dictionary<SfxId, SfxEntry>();
            if (sfx == null) return;
            for (int i = 0; i < sfx.Length; i++)
            {
                if (sfx[i] == null) continue;
                _byId[sfx[i].id] = sfx[i];
            }
        }

        void BuildPool()
        {
            _sfxPool = new List<AudioSource>(sfxSourcePoolSize);
            for (int i = 0; i < sfxSourcePoolSize; i++)
            {
                var go = new GameObject("SfxSource_" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sfxPool.Add(src);
            }
        }

        void BuildMusicSource()
        {
            var go = new GameObject("MusicSource");
            go.transform.SetParent(transform, false);
            _musicSource = go.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            // With several songs the source plays each once and Update moves on to the next
            _musicSource.loop = loopMusic && (ambientMusicPlaylist == null || ambientMusicPlaylist.Length <= 1);
            _musicSource.spatialBlend = 0f;
        }

        /// <summary>Play from anywhere; scenes without a SoundManager (the main menu) get a temporary one.</summary>
        public static void Sfx(SfxId id)
        {
            if (Instance == null) new GameObject("SoundManager").AddComponent<SoundManager>()._temporary = true;
            Instance.Play(id);
        }

        public void Play(SfxId id)
        {
            var clip = Resolve(id, out var entry);
            if (clip == null) return;

            var src = _sfxPool[_nextSource];
            _nextSource = (_nextSource + 1) % _sfxPool.Count;

            src.clip = clip;
            src.volume = (entry != null ? entry.volume : 0.5f) * SfxVolume;
            src.pitch = entry != null ? Random.Range(entry.pitchMin, entry.pitchMax) : Random.Range(0.97f, 1.03f);
            src.Play();
        }

        public void PlayAt(SfxId id, Vector3 worldPos)
        {
            var clip = Resolve(id, out var entry);
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, worldPos, (entry != null ? entry.volume : 0.5f) * SfxVolume);
        }

        // ---- clip lookup: inspector entry, then Resources/Audio/<SfxId>, then a tiny synthesized blip ----

        static readonly Dictionary<SfxId, AudioClip> _fallback = new Dictionary<SfxId, AudioClip>();

        AudioClip Resolve(SfxId id, out SfxEntry entry)
        {
            entry = null;
            if (_byId != null && _byId.TryGetValue(id, out entry) && entry.clip != null) return entry.clip;
            if (!_fallback.TryGetValue(id, out var clip) || clip == null)
                _fallback[id] = clip = Resources.Load<AudioClip>("Audio/" + id) ?? Synth(id);
            return clip;
        }

        static AudioClip Synth(SfxId id)
        {
            float[] notes; float noteLen; bool square = false; bool noise = false;
            switch (id)
            {
                case SfxId.TipCoin:         notes = new[] { 1318f, 1760f }; noteLen = 0.07f; break;
                case SfxId.DeliverySuccess: notes = new[] { 660f, 880f };   noteLen = 0.08f; break;
                case SfxId.LevelUp:         notes = new[] { 523f, 659f, 784f, 1046f }; noteLen = 0.09f; break;
                case SfxId.Purchase:        notes = new[] { 880f, 1175f };  noteLen = 0.07f; break;
                case SfxId.DayStart:        notes = new[] { 523f, 784f };   noteLen = 0.16f; break;
                case SfxId.DayEnd:          notes = new[] { 784f, 659f, 523f }; noteLen = 0.18f; break;
                case SfxId.CustomerAngry:   notes = new[] { 233f, 185f };   noteLen = 0.15f; square = true; break;
                case SfxId.BrewDone:        notes = new[] { 1568f };        noteLen = 0.35f; break;
                case SfxId.BrewStart:
                case SfxId.BrewLoop:        notes = new[] { 0f };           noteLen = 0.5f; noise = true; break;
                case SfxId.Grind:           notes = new[] { 0f, 0f };       noteLen = 0.45f; noise = true; break;
                case SfxId.Pickup:          notes = new[] { 700f };         noteLen = 0.05f; break;
                case SfxId.Drop:            notes = new[] { 350f };         noteLen = 0.06f; break;
                case SfxId.Place:           notes = new[] { 520f };         noteLen = 0.05f; break;
                case SfxId.DoorOpen:        notes = new[] { 300f, 450f };   noteLen = 0.07f; break;
                default:                    notes = new[] { 1000f };        noteLen = 0.03f; break;
            }

            const int rate = 22050;
            int perNote = Mathf.CeilToInt(noteLen * rate);
            var data = new float[perNote * notes.Length];
            var rng = new System.Random(1);
            float lp = 0f;
            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / rate;
                    float env = Mathf.Exp(-t * (noise ? 6f : 18f)) * Mathf.Clamp01(i / 40f);
                    float v;
                    if (noise) { lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.15f; v = lp; }
                    else
                    {
                        v = Mathf.Sin(2f * Mathf.PI * notes[n] * t);
                        if (square) v = Mathf.Sign(v) * 0.5f;
                    }
                    data[n * perNote + i] = v * env * 0.6f;
                }
            }
            var clip = AudioClip.Create("synth_" + id, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayMusic(AudioClip clip)
        {
            if (_musicSource == null || clip == null) return;
            _musicSource.clip = clip;
            _musicSource.volume = MusicVolume;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            if (_musicSource != null) _musicSource.Stop();
        }
    }
}
