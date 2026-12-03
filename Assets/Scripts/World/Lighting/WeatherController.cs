using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Applies the day's weather (WeatherForecast) on top of the time-of-day lighting: grey light
    /// for cloud, rain around the camera with roads that stay wet for a while after the shower,
    /// and a warm dusty haze for the chehili. Publishes WeatherChanged when the day's weather is set.
    [DefaultExecutionOrder(100)]   // after SunController
    public sealed class WeatherController : MonoBehaviour
    {
        public SunController sun;
        public CityMaterialSet materialSet;
        public int seed = 2026;
        [Tooltip("Debug override (applies from the next day change, or call Reroll): -1 uses the forecast. A forced shower lasts all day.")]
        public int forceKind = -1;
        [Tooltip("Game hours for wet streets to dry after rain stops.")]
        public float dryingHours = 2f;

        public DayWeather Today { get; private set; }

        /// Rolls today's weather again (after changing forceKind).
        public void Reroll() => currentDay = -1;
        public float Wetness { get; private set; }

        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly M[] WetSurfaces = { M.Asphalt, M.Sidewalk, M.Plaza, M.Cobble, M.Curb };
        readonly Dictionary<Material, float> drySmoothness = new Dictionary<Material, float>();
        ParticleSystem rain;
        int currentDay = -1;
        double lastHours = -1;
        Transform viewer;

        void OnEnable()
        {
            if (sun == null) sun = FindAnyObjectByType<SunController>();
            drySmoothness.Clear();
            if (materialSet != null)
                foreach (var id in WetSurfaces)
                {
                    var m = materialSet.Get(id);
                    if (m != null && m.HasProperty(Smoothness) && !drySmoothness.ContainsKey(m)) drySmoothness[m] = m.GetFloat(Smoothness);
                }
        }

        void OnDisable()
        {
            foreach (var kv in drySmoothness) if (kv.Key != null) kv.Key.SetFloat(Smoothness, kv.Value);
            drySmoothness.Clear();
            if (rain != null) Destroy(rain.gameObject);
        }

        void LateUpdate() => Step();

        /// One weather update (called every frame; public so tools and tests can drive it).
        public void Step()
        {
            var clock = WorldClock.Current;
            if (clock == null) return;
            var now = clock.Now;
            if (now.Day != currentDay)
            {
                currentDay = now.Day;
                var w = WeatherForecast.ForDay(seed, now.Day, now.Season);
                if (forceKind >= 0)
                {
                    w.kind = (WeatherKind)forceKind;
                    if (w.kind == WeatherKind.RainShower) { w.showerStart = 0f; w.showerEnd = 24f; }   // debug: rain all day
                }
                Today = w;
                EventBus.Publish(new WeatherChanged { Weather = w, Time = now });
            }

            // Wetness rises fast in rain and dries over dryingHours (game time).
            double hours = clock.TotalHours;
            float dt = lastHours < 0 ? 0f : (float)(hours - lastHours);
            lastHours = hours;
            bool raining = Today.IsRaining(now.Hour);
            Wetness = Mathf.Clamp01(raining ? Wetness + dt * 4f : Wetness - dt / Mathf.Max(0.1f, dryingHours));

            ApplyLight(raining);
            ApplyWetRoads();
            UpdateRain(raining);
        }

        static readonly int SkyTint = Shader.PropertyToID("_SkyTint"), SkyExposure = Shader.PropertyToID("_Exposure");
        static readonly int Thickness = Shader.PropertyToID("_AtmosphereThickness");
        Color? clearTint;
        float? clearThickness;

        /// Greys and darkens the sky by overcast (0 = clear, 1 = heavy rain cloud).
        void ApplySky(float overcast, Color haze, float thicken = 1.7f)
        {
            var sky = sun != null ? sun.RuntimeSky : null;
            if (sky == null || !sky.HasProperty(SkyTint)) return;
            if (clearTint == null) clearTint = sky.GetColor(SkyTint);
            sky.SetColor(SkyTint, Color.Lerp(clearTint.Value, haze, overcast));
            sky.SetFloat(SkyExposure, sky.GetFloat(SkyExposure) * Mathf.Lerp(1f, 0.45f, overcast));
            // Denser scattering washes the procedural sky out to grey (or, much denser, to dust yellow);
            // a grey tint alone leaves it blue.
            if (sky.HasProperty(Thickness))
            {
                if (clearThickness == null) clearThickness = sky.GetFloat(Thickness);
                sky.SetFloat(Thickness, Mathf.Lerp(clearThickness.Value, clearThickness.Value * thicken, overcast));
            }
            RenderSettings.reflectionIntensity *= Mathf.Lerp(1f, 0.45f, overcast);
        }

        void ApplyLight(bool raining)
        {
            if (sun == null) return;
            var light = sun.GetComponent<Light>();
            Color grey = new Color(0.45f, 0.47f, 0.5f);
            switch (Today.kind)
            {
                case WeatherKind.Cloudy:
                    light.intensity *= 0.55f;
                    light.shadowStrength = 0.45f;
                    RenderSettings.fogDensity *= 1.3f;
                    ApplySky(0.6f, grey);
                    break;
                case WeatherKind.RainShower:
                    float k = raining ? 1f : Wetness * 0.5f;
                    light.intensity *= Mathf.Lerp(1f, 0.3f, k);
                    light.shadowStrength = Mathf.Lerp(0.92f, 0.2f, k);
                    RenderSettings.fogDensity *= Mathf.Lerp(1f, 2.4f, k);
                    RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.55f, 0.58f, 0.62f) * Mathf.Max(0.1f, sun.Daylight), k);
                    ApplySky(Mathf.Max(0.35f, k), grey);
                    break;
                case WeatherKind.Chehili:
                    light.intensity *= 0.8f;
                    light.color *= new Color(1f, 0.9f, 0.75f);
                    RenderSettings.fogDensity *= 3.2f;
                    RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.83f, 0.68f, 0.48f) * Mathf.Max(0.15f, sun.Daylight), 0.8f);
                    ApplySky(0.7f, new Color(0.75f, 0.58f, 0.38f), 2.8f);
                    break;
                default:
                    light.shadowStrength = 0.92f;
                    ApplySky(0f, grey);
                    break;
            }
        }

        void ApplyWetRoads()
        {
            foreach (var kv in drySmoothness)
                if (kv.Key != null) kv.Key.SetFloat(Smoothness, Mathf.Lerp(kv.Value, 0.82f, Wetness * 0.8f));
        }

        void UpdateRain(bool raining)
        {
            if (!raining)
            {
                if (rain != null && rain.isPlaying) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
            if (viewer == null) return;
            if (rain == null) rain = CreateRain();
            rain.transform.position = viewer.position + Vector3.up * 12f;
            if (!rain.isPlaying) rain.Play();
        }

        ParticleSystem CreateRain()
        {
            var go = new GameObject("Rain") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 1.2f; main.startSpeed = 18f; main.startSize = 0.012f; main.maxParticles = 6000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.8f, 0.84f, 0.9f, 0.3f);
            var emission = ps.emission; emission.rateOverTime = 4000f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(40f, 40f, 1f);   // local Z is thin: rotated 90° about X it lies flat
            shape.rotation = new Vector3(90f, 0f, 0f);   // emit downwards
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1f; r.velocityScale = 0.03f;
            r.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { hideFlags = HideFlags.DontSave, color = main.startColor.color };
            return ps;
        }
    }
}
