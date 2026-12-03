using Tunisia.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisia.World.Lighting
{
    /// Moves the directional light along the real sun path over Tunis (from the WorldClock) and
    /// grades the sun, ambient light, fog and procedural sky with it: white noon, golden hour,
    /// pink maghrib, blue moonlit night. Replaces the fixed look set by "Apply GTA Look".
    [RequireComponent(typeof(Light))]
    public sealed class SunController : MonoBehaviour
    {
        // All gradients are sampled by ElevationT: 0 = sun 12° below the horizon, 0.2 = on it, 1 = 48° up.
        [Header("Sun")]
        public Gradient sunColor = Grad((0.2f, "#FF6A33"), (0.3f, "#FFAE66"), (0.45f, "#FFDDB0"), (0.7f, "#FFEDD2"), (1f, "#FFF2DC"));
        public AnimationCurve sunIntensity = new AnimationCurve(
            new Keyframe(0.18f, 0f), new Keyframe(0.2f, 0.25f), new Keyframe(0.3f, 1.1f), new Keyframe(0.53f, 1.95f), new Keyframe(0.95f, 2.3f));

        [Header("Moon (used while the sun is down)")]
        public Color moonColor = new Color(0.62f, 0.72f, 1f);
        public float moonIntensity = 0.28f;
        public float moonElevation = 42f;

        [Header("Ambient (trilight) and fog")]
        public Gradient ambientSky = Grad((0f, "#0E1424"), (0.12f, "#2A2C48"), (0.22f, "#7A6E86"), (0.35f, "#93A3C0"), (0.6f, "#8FA8D1"));
        public Gradient ambientEquator = Grad((0f, "#0B0E18"), (0.12f, "#3A2C38"), (0.22f, "#B97F60"), (0.35f, "#A7988A"), (0.6f, "#9E968A"));
        public Gradient ambientGround = Grad((0f, "#07080C"), (0.15f, "#2A2220"), (0.25f, "#5A4535"), (0.6f, "#544A40"));
        public Gradient fogColor = Grad((0f, "#0D1220"), (0.12f, "#3A3346"), (0.21f, "#D29A7A"), (0.32f, "#D7C3AE"), (0.6f, "#BDCAD4"));
        public AnimationCurve fogDensity = new AnimationCurve(new Keyframe(0f, 0.0018f), new Keyframe(0.25f, 0.0019f), new Keyframe(0.6f, 0.0014f));

        [Header("Sky")]
        public AnimationCurve skyExposure = new AnimationCurve(new Keyframe(0.05f, 0.05f), new Keyframe(0.2f, 0.55f), new Keyframe(0.4f, 1.25f));
        public AnimationCurve reflectionIntensity = new AnimationCurve(new Keyframe(0.1f, 0.15f), new Keyframe(0.35f, 1f));

        /// 0 at night, 1 in full daylight. NightGlow and other systems read this.
        public float Daylight { get; private set; } = 1f;
        public float SunElevation { get; private set; } = 45f;
        /// The runtime copy of the sky material (null in edit mode); WeatherController greys it.
        public Material RuntimeSky => runtimeSky;

        Light sun;
        Material sourceSky, runtimeSky;

        void OnEnable()
        {
            sun = GetComponent<Light>();
            RenderSettings.sun = sun;
            // Work on a copy so Play mode never rewrites the sky material asset.
            sourceSky = RenderSettings.skybox;
            if (sourceSky != null && sourceSky.HasProperty("_Exposure"))
            {
                runtimeSky = new Material(sourceSky) { name = sourceSky.name + " (time of day)", hideFlags = HideFlags.DontSave };
                RenderSettings.skybox = runtimeSky;
            }
        }

        void OnDisable()
        {
            if (runtimeSky != null)
            {
                if (RenderSettings.skybox == runtimeSky) RenderSettings.skybox = sourceSky;
                if (Application.isPlaying) Destroy(runtimeSky); else DestroyImmediate(runtimeSky);
                runtimeSky = null;
            }
        }

        void LateUpdate()
        {
            var clock = WorldClock.Current;
            if (clock == null) return;
            var cfg = clock.Config;
            Apply(clock.Now, cfg != null ? cfg.originLat : 36.800244, cfg != null ? cfg.originLon : 10.1862,
                  cfg != null ? cfg.utcOffsetHours : 1.0);
        }

        /// Maps a sun elevation (degrees) to the 0..1 gradient position.
        public static float ElevationT(float elevation) => Mathf.Clamp01((elevation + 12f) / 60f);

        public void Apply(WorldTime time, double latitude, double longitude, double utcOffset)
        {
            if (sun == null) sun = GetComponent<Light>();
            Vector3 toSun = SolarMath.SunDirection(time.DayOfYear, time.Hour, latitude, longitude, utcOffset);
            float elevation = SolarMath.Elevation(toSun);
            float t = ElevationT(elevation);
            SunElevation = elevation;
            Daylight = Mathf.Clamp01((elevation + 6f) / 16f);

            if (elevation > -1f)
            {
                sun.transform.rotation = Quaternion.LookRotation(-toSun, Vector3.up);
                sun.color = sunColor.Evaluate(t);
                sun.intensity = sunIntensity.Evaluate(t);
            }
            else
            {
                // Moon opposite the sun's azimuth, fading in through civil twilight.
                Vector3 flat = new Vector3(-toSun.x, 0f, -toSun.z);
                if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
                Vector3 toMoon = Quaternion.AngleAxis(-moonElevation, Vector3.Cross(Vector3.up, flat.normalized)) * flat.normalized;
                sun.transform.rotation = Quaternion.LookRotation(-toMoon, Vector3.up);
                sun.color = moonColor;
                sun.intensity = moonIntensity * Mathf.Clamp01((-elevation - 1f) / 7f);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky.Evaluate(t);
            RenderSettings.ambientEquatorColor = ambientEquator.Evaluate(t);
            RenderSettings.ambientGroundColor = ambientGround.Evaluate(t);
            RenderSettings.fogColor = fogColor.Evaluate(t);
            RenderSettings.fogDensity = fogDensity.Evaluate(t);
            RenderSettings.reflectionIntensity = reflectionIntensity.Evaluate(t);
            if (runtimeSky != null) runtimeSky.SetFloat("_Exposure", skyExposure.Evaluate(t));
        }

        static Gradient Grad(params (float t, string hex)[] keys)
        {
            var colors = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                ColorUtility.TryParseHtmlString(keys[i].hex, out Color c);
                colors[i] = new GradientColorKey(c, keys[i].t);
            }
            var g = new Gradient();
            g.SetKeys(colors, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
