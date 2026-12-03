using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// <summary>
    /// GTA Vice City / San Andreas style atmospheric lighting and golden-hour sunset fog.
    /// Transforms the harsh flat daytime into a vibrant, warm Mediterranean golden hour.
    /// </summary>
    [ExecuteAlways]
    public class GTAAtmosphere : MonoBehaviour
    {
        [Header("Golden Hour Sun")]
        public Color sunColor = new Color(1.0f, 0.72f, 0.40f);
        public float sunIntensity = 2.5f;
        public Vector3 sunAngle = new Vector3(22f, -45f, 0f); // Low angle sunset sun

        [Header("Vice City Sunset Fog")]
        public bool enableFog = true;
        public Color fogColor = new Color(0.88f, 0.74f, 0.60f); // Warm peach horizon haze
        public float fogStart = 40f;
        public float fogEnd = 380f;

        void OnEnable()
        {
            ApplyAtmosphere();
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                ApplyAtmosphere();
            }
        }

        public void ApplyAtmosphere()
        {
            // 1. Directional Sun
            var sun = RenderSettings.sun;
            if (sun == null)
            {
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (var l in lights)
                {
                    if (l.type == LightType.Directional) { sun = l; break; }
                }
            }

            if (sun != null)
            {
                sun.color = sunColor;
                sun.intensity = sunIntensity;
                sun.transform.rotation = Quaternion.Euler(sunAngle);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.85f;
            }

            // 2. Horizon Fog (Vice City / San Andreas golden haze)
            RenderSettings.fog = enableFog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            // 3. Ambient Trilight
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.65f, 0.95f) * 1.1f;    // Deep azure sky
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.72f, 0.48f) * 1.0f;// Warm sunset glow
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.42f, 0.28f) * 0.6f; // Warm street bounce
        }
    }
}
