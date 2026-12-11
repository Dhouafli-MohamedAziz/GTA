using System.Collections.Generic;
using Tunisia.Core;
using Tunisia.World.City;
using Tunisia.World.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Saves the POI database and puts the simulation objects in the scene: the WorldClock, the
    /// POI registry, and the time-of-day lighting on the sun. Runs after every city build, and from
    /// Tunisia ▸ City ▸ Set Up Clock, Sun and POIs.
    public static class CitySimulationSetup
    {
        public const string PoiDatabasePath = "Assets/Generated/City/TunisCity_Pois.asset";
        public const string StreetLightsPath = "Assets/Generated/City/TunisCity_StreetLights.asset";
        public const string CanopiesPath = "Assets/Generated/City/TunisCity_Canopies.asset";
        public const string LaneGraphPath = "Assets/Generated/City/TunisCity_Lanes.asset";
        const string ConfigPath = "Assets/Data/GameConfig.asset";
        const string MaterialSetPath = "Assets/Generated/City/CityMaterialSet.asset";

        [MenuItem("Tunisia/City/Set Up Clock, Sun and POIs", false, 121)]
        static void SetUpMenu()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(TunisCityBuildMenu.JsonPath);
            if (json != null) { SavePoiDatabase(RebuildPoisWithoutCafes(json.text)); SaveLaneGraph(json.text); }
            EnsureSceneObjects();
        }

        /// Writes the POIs into the database asset, keeping its GUID so scene references survive.
        public static PoiDatabase SavePoiDatabase(List<CityPoi> pois)
        {
            var db = AssetDatabase.LoadAssetAtPath<PoiDatabase>(PoiDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<PoiDatabase>();
                AssetDatabase.CreateAsset(db, PoiDatabasePath);
            }
            db.pois = pois;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssetIfDirty(db);
            return db;
        }

        public static TreeCanopySet SaveCanopies(List<Vector4> canopies)
        {
            var set = AssetDatabase.LoadAssetAtPath<TreeCanopySet>(CanopiesPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<TreeCanopySet>();
                AssetDatabase.CreateAsset(set, CanopiesPath);
            }
            set.canopies = canopies;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return set;
        }

        public const string ParkingPath = "Assets/Generated/City/TunisCity_Parking.asset";

        public static ParkingSet SaveParking(List<Vector4> spots)
        {
            var set = AssetDatabase.LoadAssetAtPath<ParkingSet>(ParkingPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ParkingSet>();
                AssetDatabase.CreateAsset(set, ParkingPath);
            }
            set.spots = new List<Vector4>(spots);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return set;
        }

        public const string StreetPropsPath = "Assets/Generated/City/TunisCity_StreetProps.asset";

        public static StreetPropSet SaveStreetProps(List<StreetPropSpot> spots)
        {
            var set = AssetDatabase.LoadAssetAtPath<StreetPropSet>(StreetPropsPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<StreetPropSet>();
                AssetDatabase.CreateAsset(set, StreetPropsPath);
            }
            set.spots = new List<StreetPropSpot>(spots);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return set;
        }

        public static StreetLightSet SaveStreetLights(List<Vector4> lights)
        {
            var set = AssetDatabase.LoadAssetAtPath<StreetLightSet>(StreetLightsPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<StreetLightSet>();
                AssetDatabase.CreateAsset(set, StreetLightsPath);
            }
            set.lights = lights;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return set;
        }

        public static LaneGraph SaveLaneGraph(string json)
        {
            var city = OsmCity.Parse(json, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon, TunisCityGenerator.QueryRect());
            var graph = AssetDatabase.LoadAssetAtPath<LaneGraph>(LaneGraphPath);
            if (graph == null)
            {
                graph = ScriptableObject.CreateInstance<LaneGraph>();
                AssetDatabase.CreateAsset(graph, LaneGraphPath);
            }
            graph.lanes = LaneGraph.Build(city);
            graph.namedStreets = LaneGraph.BuildNamedStreets(city);
            EditorUtility.SetDirty(graph);
            AssetDatabase.SaveAssetIfDirty(graph);
            return graph;
        }

        public static void EnsureSceneObjects()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var db = AssetDatabase.LoadAssetAtPath<PoiDatabase>(PoiDatabasePath);
            var materialSet = AssetDatabase.LoadAssetAtPath<CityMaterialSet>(MaterialSetPath);

            var sim = GameObject.Find("CitySimulation");
            if (sim == null) sim = new GameObject("CitySimulation");
            var clock = Get<WorldClock>(sim);
            var so = new SerializedObject(clock);
            so.FindProperty("config").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();
            var registry = Get<CityPoiRegistry>(sim);
            registry.database = db;
            Get<Tunisia.Game.DebugTools.TimeDebugControls>(sim);

            Light sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                var controller = Get<SunController>(sun.gameObject);
                var glow = Get<NightGlow>(sim);
                glow.materialSet = materialSet;
                glow.sun = controller;
                glow.CaptureBaseline();
                EditorUtility.SetDirty(glow);
                var pool = Get<StreetLightPool>(sim);
                pool.lightSet = AssetDatabase.LoadAssetAtPath<StreetLightSet>(StreetLightsPath);
                pool.sun = controller;
                EditorUtility.SetDirty(pool);
                EditorUtility.SetDirty(Get<CityReflections>(sim));
                var canopies = Get<TreeCanopies>(sim);
                canopies.canopySet = AssetDatabase.LoadAssetAtPath<TreeCanopySet>(CanopiesPath);
                EditorUtility.SetDirty(canopies);
                var weather = Get<WeatherController>(sim);
                weather.sun = controller;
                weather.materialSet = materialSet;
                EditorUtility.SetDirty(weather);
            }
            else Debug.LogWarning("[TunisCity] No directional light: time-of-day lighting was not set up.");

            // Traffic on the lane graph.
            var traffic = GameObject.Find("Traffic");
            if (traffic == null) traffic = new GameObject("Traffic");
            var manager = Get<Tunisia.Vehicles.TrafficManager>(traffic);
            manager.graph = AssetDatabase.LoadAssetAtPath<LaneGraph>(LaneGraphPath);
            EditorUtility.SetDirty(manager);
            var parked = Get<Tunisia.Vehicles.ParkedCars>(traffic);
            parked.parking = AssetDatabase.LoadAssetAtPath<ParkingSet>(ParkingPath);
            EditorUtility.SetDirty(parked);

            // Textured CC0 street props (café chairs, bins, planters, crates) around the player.
            if (AssetDatabase.LoadAssetAtPath<StreetPropLibrary>(PolyHavenProps.LibraryPath) == null) PolyHavenProps.Build();
            var propsGo = GameObject.Find("StreetProps");
            if (propsGo == null) propsGo = new GameObject("StreetProps");
            var streetProps = Get<StreetProps>(propsGo);
            streetProps.set = AssetDatabase.LoadAssetAtPath<StreetPropSet>(StreetPropsPath);
            EditorUtility.SetDirty(streetProps);

            // Residents: the crowd gets the default personas (created once, then tuned in the Inspector).
            var crowd = Object.FindAnyObjectByType<Tunisia.AI.PedestrianCrowd>();
            if (crowd != null)
            {
                crowd.personas = PersonaLibrary.EnsureDefaults();
                EditorUtility.SetDirty(crowd);
                // Café tables and chatting groups live next to the crowd.
                EditorUtility.SetDirty(Get<Tunisia.AI.AmbientPeople>(crowd.gameObject));
            }

            EditorUtility.SetDirty(clock);
            EditorUtility.SetDirty(registry);
            EditorSceneManager.MarkSceneDirty(sim.scene);

            GameplaySetup.EnsureGameplayObjects();
        }

        /// Edit-mode preview of a time of day (for captures): lights the scene as the SunController
        /// and NightGlow would in Play mode. Dispose the result to restore the scene and materials.
        public static System.IDisposable PreviewTime(float hour, int dayOffset = 0, Vector3? viewer = null)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var sun = Object.FindAnyObjectByType<SunController>();
            if (config == null || sun == null) throw new System.InvalidOperationException("Run Set Up Clock, Sun and POIs first.");
            var restore = new Restore(sun);
            var time = WorldTime.At(config.StartDate, dayOffset * 24.0 + hour, config.originLat, config.originLon, config.utcOffsetHours);
            sun.Apply(time, config.originLat, config.originLon, config.utcOffsetHours);

            if (restore.sky != null)
            {
                var sky = new Material(restore.sky) { hideFlags = HideFlags.DontSave };
                sky.SetFloat("_Exposure", sun.skyExposure.Evaluate(SunController.ElevationT(sun.SunElevation)));
                RenderSettings.skybox = sky;
                restore.tempSky = sky;
            }
            var glow = Object.FindAnyObjectByType<NightGlow>();
            if (glow != null && glow.materialSet != null)
                for (int i = 0; i < glow.slots.Length; i++)
                {
                    var s = glow.slots[i];
                    var m = glow.materialSet.Get(s.material);
                    if (m == null || restore.emission.ContainsKey(m)) continue;
                    // Restore to (and scale from) the recorded daytime value, never the current one,
                    // so a preview that was not disposed cannot compound.
                    if (!glow.TryDayEmission(i, out Color c)) c = m.GetColor("_EmissionColor");
                    restore.emission[m] = c;
                    m.SetColor("_EmissionColor", c * Mathf.Lerp(s.night, s.day, sun.Daylight));
                }
            var pool = Object.FindAnyObjectByType<StreetLightPool>();
            if (viewer.HasValue && pool != null && pool.lightSet != null && sun.Daylight < 0.95f)
            {
                var nearest = new List<int>();
                float[] scratch = null;
                StreetLightPool.FindNearest(viewer.Value, pool.lightSet.lights, pool.poolSize, nearest, ref scratch);
                foreach (int i in nearest)
                {
                    Vector4 s = pool.lightSet.lights[i];
                    var go = new GameObject("PreviewStreetLight") { hideFlags = HideFlags.DontSave };
                    go.transform.position = new Vector3(s.x, s.y, s.z);
                    var l = go.AddComponent<Light>();
                    l.type = LightType.Point; l.shadows = LightShadows.None; l.range = s.w; l.color = pool.color;
                    l.intensity = pool.intensity * Mathf.SmoothStep(0f, 1f, 1f - sun.Daylight);
                    restore.tempLights.Add(go);
                }
            }
            return restore;
        }

        sealed class Restore : System.IDisposable
        {
            readonly Light light; readonly Quaternion rot; readonly Color color; readonly float intensity;
            readonly Color sky0, eq, ground, fog; readonly float fogDensity, reflection;
            public readonly Material sky; public Material tempSky;
            public readonly Dictionary<Material, Color> emission = new Dictionary<Material, Color>();
            public readonly List<GameObject> tempLights = new List<GameObject>();

            public Restore(SunController sun)
            {
                light = sun.GetComponent<Light>();
                rot = light.transform.rotation; color = light.color; intensity = light.intensity;
                sky0 = RenderSettings.ambientSkyColor; eq = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
                fog = RenderSettings.fogColor; fogDensity = RenderSettings.fogDensity; reflection = RenderSettings.reflectionIntensity;
                sky = RenderSettings.skybox;
            }

            public void Dispose()
            {
                light.transform.rotation = rot; light.color = color; light.intensity = intensity;
                RenderSettings.ambientSkyColor = sky0; RenderSettings.ambientEquatorColor = eq; RenderSettings.ambientGroundColor = ground;
                RenderSettings.fogColor = fog; RenderSettings.fogDensity = fogDensity; RenderSettings.reflectionIntensity = reflection;
                RenderSettings.skybox = sky;
                if (tempSky != null) Object.DestroyImmediate(tempSky);
                foreach (var kv in emission) kv.Key.SetColor("_EmissionColor", kv.Value);
                foreach (var go in tempLights) if (go != null) Object.DestroyImmediate(go);
            }
        }

        static T Get<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        /// The menu path cannot rerun the generator, so it keeps the cafés already in the database.
        static List<CityPoi> RebuildPoisWithoutCafes(string json)
        {
            var city = OsmCity.Parse(json, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon, TunisCityGenerator.QueryRect());
            var pois = PoiCatalog.FromOsm(json, city, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon);
            var existing = AssetDatabase.LoadAssetAtPath<PoiDatabase>(PoiDatabasePath);
            if (existing != null)
                foreach (var p in existing.pois) if (p.id.StartsWith("cafe_")) pois.Add(p);
            return pois;
        }
    }
}
