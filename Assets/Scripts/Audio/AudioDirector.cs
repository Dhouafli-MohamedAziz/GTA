using System.Collections.Generic;
using Tunisia.Core;
using UnityEngine;

namespace Tunisia.Audio
{
    /// The game's soundscape: a city bed that follows the rhythm of the day, rain while it pours,
    /// one-shot cues (wallet, phone, achievements) and 3D cues from the world (horns, the wedding
    /// darbouka, Le Pacha). Everything comes in through EventBus events.
    public sealed class AudioDirector : MonoBehaviour
    {
        [Range(0f, 1f)] public float master = 0.8f;
        [Range(0f, 1f)] public float ambience = 0.55f;
        [Range(0f, 1f)] public float effects = 0.9f;
        [Tooltip("Reserved for a licensed recording of the call to prayer (distant ambience at prayer times, not wired yet). Never synthesised.")]
        public AudioClip adhan;
        public int voices3D = 8;

        AudioSource bed, rain, ui;
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        DayWeather weather;
        bool hasWeather;
        int next;

        public bool Ready => bed != null;
        public AudioClip Clip(string id) => clips.TryGetValue(id, out var c) ? c : null;
        public float RainVolume => rain != null ? rain.volume : 0f;
        public float BedVolume => bed != null ? bed.volume : 0f;

        void Awake()
        {
            clips["bed"] = ProceduralAudio.ToClip("CityBed", ProceduralAudio.CityBed(8f));
            clips["rain"] = ProceduralAudio.ToClip("Rain", ProceduralAudio.Rain(6f));
            clips["horn"] = ProceduralAudio.ToClip("Horn", ProceduralAudio.Horn(0.45f));
            clips["horn_short"] = ProceduralAudio.ToClip("HornShort", ProceduralAudio.Horn(0.15f, 400f, 480f));
            clips["horn_double"] = ProceduralAudio.ToClip("HornDouble", ProceduralAudio.HornDouble());
            clips["darbouka"] = ProceduralAudio.ToClip("Darbouka", ProceduralAudio.Darbouka());
            clips["meow"] = ProceduralAudio.ToClip("Meow", ProceduralAudio.Meow());
            clips["coin"] = ProceduralAudio.ToClip("Coin", ProceduralAudio.Coin());
            clips["chime"] = ProceduralAudio.ToClip("Chime", ProceduralAudio.Chime());
            clips["buzz"] = ProceduralAudio.ToClip("Buzz", ProceduralAudio.Buzz());
            clips["shutter"] = ProceduralAudio.ToClip("Shutter", ProceduralAudio.Shutter());

            bed = Source2D("Bed", clips["bed"], true);
            rain = Source2D("Rain", clips["rain"], true);
            ui = Source2D("UI", null, false);
            for (int i = 0; i < voices3D; i++)
            {
                var s = new GameObject("Voice3D_" + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 4f; s.maxDistance = 120f;
                s.dopplerLevel = 0.3f;
                s.playOnAwake = false;
                pool.Add(s);
            }
            bed.volume = 0f; rain.volume = 0f;
            bed.Play(); rain.Play();
        }

        AudioSource Source2D(string name, AudioClip clip, bool loop)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.clip = clip; s.loop = loop; s.spatialBlend = 0f; s.playOnAwake = false;
            return s;
        }

        void OnEnable()
        {
            EventBus.Subscribe<SoundCue>(OnCue);
            EventBus.Subscribe<WalletChanged>(OnWallet);
            EventBus.Subscribe<PhoneMessage>(OnMessage);
            EventBus.Subscribe<AchievementUnlocked>(OnAchievement);
            EventBus.Subscribe<WeatherChanged>(OnWeather);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<SoundCue>(OnCue);
            EventBus.Unsubscribe<WalletChanged>(OnWallet);
            EventBus.Unsubscribe<PhoneMessage>(OnMessage);
            EventBus.Unsubscribe<AchievementUnlocked>(OnAchievement);
            EventBus.Unsubscribe<WeatherChanged>(OnWeather);
        }

        void Update()
        {
            var clock = WorldClock.Current;
            float hour = clock != null ? clock.Now.Hour : 12f;
            bool raining = hasWeather && weather.IsRaining(hour);
            float dt = Time.unscaledDeltaTime;
            bed.volume = Mathf.MoveTowards(bed.volume, master * ambience * BedLevel(hour), dt * 0.3f);
            rain.volume = Mathf.MoveTowards(rain.volume, raining ? master * ambience * 0.9f : 0f, dt * 0.25f);
        }

        // (hour, level): quiet night, morning rush, midday lull, evening rush, the kharja, then night.
        static readonly Vector2[] BedKeys =
        {
            new Vector2(0f, 0.25f), new Vector2(5f, 0.25f), new Vector2(7f, 0.8f), new Vector2(8f, 1f),
            new Vector2(9.5f, 1f), new Vector2(10.5f, 0.8f), new Vector2(12.5f, 0.8f), new Vector2(13.5f, 0.6f),
            new Vector2(15.5f, 0.6f), new Vector2(17f, 1f), new Vector2(19.5f, 1f), new Vector2(20.5f, 0.85f),
            new Vector2(23f, 0.85f), new Vector2(24f, 0.25f),
        };

        /// How loud the city is through the day: quiet before dawn, rush hours, the evening kharja.
        public static float BedLevel(float hour)
        {
            hour = ((hour % 24f) + 24f) % 24f;
            for (int i = 1; i < BedKeys.Length; i++)
                if (hour <= BedKeys[i].x)
                {
                    var a = BedKeys[i - 1]; var b = BedKeys[i];
                    return Mathf.Lerp(a.y, b.y, (hour - a.x) / (b.x - a.x));
                }
            return BedKeys[0].y;
        }

        void OnCue(SoundCue c)
        {
            var clip = Clip(c.Id);
            if (clip == null) return;
            float vol = master * effects * (c.Volume > 0f ? c.Volume : 1f);
            if (!c.Positional) { ui.PlayOneShot(clip, vol); return; }
            var s = pool[next];
            next = (next + 1) % pool.Count;
            s.transform.position = c.Position;
            s.pitch = 1f + Random.Range(-0.06f, 0.06f);   // no two horns alike
            s.clip = clip;
            s.volume = vol;
            s.Play();
        }

        void OnWallet(WalletChanged e) { if (e.Delta > 0) ui.PlayOneShot(clips["coin"], master * effects * 0.7f); }
        void OnMessage(PhoneMessage e) => ui.PlayOneShot(clips["buzz"], master * effects * 0.6f);
        void OnAchievement(AchievementUnlocked e) { if (!e.Silent) ui.PlayOneShot(clips["chime"], master * effects * 0.8f); }
        void OnWeather(WeatherChanged e) { weather = e.Weather; hasWeather = true; }

        void OnDestroy() { foreach (var c in clips.Values) if (c != null) Destroy(c); }
    }
}
