using System.Collections.Generic;
using Tunisia.Game;
using Tunisia.Game.Jobs;
using Tunisia.UI;
using Tunisia.Vehicles;
using Tunisia.World.City;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tunisia.EditorTools.City
{
    /// Puts the gameplay layer in the scene: the HUD (UI Toolkit), the game session, the uncle's
    /// taxi jaune parked on Avenue Bourguiba next to the spawn, and the taxi job. Idempotent; run
    /// by the city build through CitySimulationSetup.EnsureSceneObjects.
    public static class GameplaySetup
    {
        const string ThemePath = "Assets/UI/AhlaRuntimeTheme.tss";
        const string PanelPath = "Assets/UI/AhlaPanelSettings.asset";
        const string VehicleFolder = "Assets/Data/Vehicles";

        [MenuItem("Tunisia/Game/Set Up HUD and Taxi Job")]
        public static void Run()
        {
            EnsureGameplayObjects();
            EditorSceneManager.SaveOpenScenes();
        }

        public static void EnsureGameplayObjects()
        {
            var sim = GameObject.Find("CitySimulation");
            if (sim != null && sim.GetComponent<GameSession>() == null) sim.AddComponent<GameSession>();
            var debugTime = sim != null ? sim.GetComponent<Tunisia.Game.DebugTools.TimeDebugControls>() : null;
            if (debugTime != null) { debugTime.showOverlay = false; EditorUtility.SetDirty(debugTime); }

            // HUD
            var hud = GameObject.Find("HUD");
            if (hud == null) hud = new GameObject("HUD");
            var doc = hud.GetComponent<UIDocument>();
            if (doc == null) doc = hud.AddComponent<UIDocument>();
            doc.panelSettings = PanelSettingsAsset();
            if (hud.GetComponent<GameHud>() == null) hud.AddComponent<GameHud>();

            // Title screen and pause menu, drawn above the HUD on the same panel.
            var menu = GameObject.Find("GameMenu");
            if (menu == null) menu = new GameObject("GameMenu");
            var menuDoc = menu.GetComponent<UIDocument>();
            if (menuDoc == null) menuDoc = menu.AddComponent<UIDocument>();
            menuDoc.panelSettings = doc.panelSettings;
            menuDoc.sortingOrder = 10;
            if (menu.GetComponent<GameMenu>() == null) menu.AddComponent<GameMenu>();
            EditorUtility.SetDirty(menuDoc);

            // The uncle's taxi, parked at the kerb near the player.
            var taxi = GameObject.Find("PlayerTaxi");
            if (taxi == null) taxi = BuildPlayerTaxi();
            else RebuildTaxiBody(taxi);
            var player = GameObject.FindWithTag("Player");
            if (player != null && TryKerbSpot(player.transform.position, out var pos, out var rot))
            {
                taxi.transform.SetPositionAndRotation(pos, rot);
            }

            // The taxi job.
            var jobs = GameObject.Find("Jobs");
            if (jobs == null) jobs = new GameObject("Jobs");
            var shift = jobs.GetComponent<TaxiShift>();
            if (shift == null) shift = jobs.AddComponent<TaxiShift>();
            shift.taxi = taxi.GetComponent<GTADriveableCar>();
            shift.graph = AssetDatabase.LoadAssetAtPath<LaneGraph>(CitySimulationSetup.LaneGraphPath);
            EditorUtility.SetDirty(shift);
            EditorUtility.SetDirty(doc);

            // Easter eggs: AHLA cheat, taxi lottery, Khalti's calls, Le Pacha.
            var eggs = GameObject.Find("EasterEggs");
            if (eggs == null) eggs = new GameObject("EasterEggs");
            if (eggs.GetComponent<Tunisia.Game.EasterEggs.CheatCodes>() == null) eggs.AddComponent<Tunisia.Game.EasterEggs.CheatCodes>();
            var lottery = eggs.GetComponent<Tunisia.Game.EasterEggs.TaxiLottery>();
            if (lottery == null) lottery = eggs.AddComponent<Tunisia.Game.EasterEggs.TaxiLottery>();
            lottery.traffic = Object.FindAnyObjectByType<TrafficManager>();
            var khalti = eggs.GetComponent<Tunisia.Game.EasterEggs.KhaltiCalls>();
            if (khalti == null) khalti = eggs.AddComponent<Tunisia.Game.EasterEggs.KhaltiCalls>();
            khalti.taxiShift = shift;
            khalti.weather = Object.FindAnyObjectByType<Tunisia.World.Lighting.WeatherController>();
            if (eggs.GetComponent<Tunisia.Game.EasterEggs.LePacha>() == null) eggs.AddComponent<Tunisia.Game.EasterEggs.LePacha>();
            EditorUtility.SetDirty(lottery);
            EditorUtility.SetDirty(khalti);

            // Sound: the procedural soundscape, and an ear on the main camera.
            var audio = GameObject.Find("Audio");
            if (audio == null) audio = new GameObject("Audio");
            if (audio.GetComponent<Tunisia.Audio.AudioDirector>() == null) audio.AddComponent<Tunisia.Audio.AudioDirector>();
            var cam = Camera.main;
            if (cam != null && Object.FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            // Saving: loads on start, autosaves, and answers the phone's Partie app.
            var save = GameObject.Find("Save");
            if (save == null) save = new GameObject("Save");
            if (save.GetComponent<Tunisia.Game.SaveDirector>() == null) save.AddComponent<Tunisia.Game.SaveDirector>();

            // Photo mode and the "One day in Tunis" story.
            if (jobs.GetComponent<Tunisia.Game.Photo.PhotoMode>() == null) jobs.AddComponent<Tunisia.Game.Photo.PhotoMode>();
            if (jobs.GetComponent<Tunisia.Game.Story.DayStory>() == null) jobs.AddComponent<Tunisia.Game.Story.DayStory>();

            // Street food and café terraces.
            if (jobs.GetComponent<Tunisia.Game.Food.FoodStalls>() == null) jobs.AddComponent<Tunisia.Game.Food.FoodStalls>();
            // Saying hello to people in the street.
            if (jobs.GetComponent<Tunisia.Game.Interaction.ResidentChat>() == null) jobs.AddComponent<Tunisia.Game.Interaction.ResidentChat>();
            if (jobs.GetComponent<Tunisia.Game.Interaction.GrandmaErrand>() == null) jobs.AddComponent<Tunisia.Game.Interaction.GrandmaErrand>();
            if (jobs.GetComponent<Tunisia.Game.Interaction.PasserbyReactions>() == null) jobs.AddComponent<Tunisia.Game.Interaction.PasserbyReactions>();

            // Random street events.
            var director = jobs.GetComponent<Tunisia.Game.Events.EventDirector>();
            if (director == null) director = jobs.AddComponent<Tunisia.Game.Events.EventDirector>();
            director.traffic = lottery.traffic;
            director.graph = shift.graph;
            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(hud.scene);
        }

        static PanelSettings PanelSettingsAsset()
        {
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (ps != null) return ps;
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            AssetDatabase.CreateAsset(ps, PanelPath);
            return ps;
        }

        static GameObject BuildPlayerTaxi()
        {
            var go = new GameObject("PlayerTaxi");
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            CarBodies.Build(body.transform, TrafficKind.TaxiJaune, CarBodies.TaxiYellow, MaterialAsset);
            PersistMeshes(body.transform);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(1.8f, 1.5f, CarBodies.LengthOf(TrafficKind.TaxiJaune));
            box.center = new Vector3(0f, 0.75f, 0f);
            box.sharedMaterial = Frictionless();
            var rb = go.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            var car = go.AddComponent<GTADriveableCar>();
            car.vehicleName = "Taxi jaune";
            car.maxSpeed = 22f;   // ~80 km/h: the city, not a race track
            foreach (Transform part in body.transform)
                if (part.name == "Wheel") (part.localPosition.z > 0 ? car.frontWheels : car.rearWheels).Add(part);
            return go;
        }

        /// Replaces an older taxi body (the box placeholder) with the current generated one.
        static void RebuildTaxiBody(GameObject taxi)
        {
            var holder = taxi.transform.Find("Body");
            if (holder == null) return;
            var mf = holder.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("CarBody_")) return;   // already current
            for (int i = holder.childCount - 1; i >= 0; i--) Object.DestroyImmediate(holder.GetChild(i).gameObject);
            CarBodies.Build(holder, TrafficKind.TaxiJaune, CarBodies.TaxiYellow, MaterialAsset);
            PersistMeshes(holder);
            var car = taxi.GetComponent<GTADriveableCar>();
            if (car != null)
            {
                car.frontWheels.Clear(); car.rearWheels.Clear();
                foreach (Transform part in holder)
                    if (part.name == "Wheel") (part.localPosition.z > 0 ? car.frontWheels : car.rearWheels).Add(part);
                EditorUtility.SetDirty(car);
            }
        }

        /// Saves generated car meshes as assets so the scene references them instead of embedding them.
        static void PersistMeshes(Transform root)
        {
            if (!AssetDatabase.IsValidFolder(VehicleFolder)) AssetDatabase.CreateFolder("Assets/Data", "Vehicles");
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || AssetDatabase.Contains(mesh)) continue;
                string path = $"{VehicleFolder}/{mesh.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
            }
        }

        /// A kerbside spot on the Avenue Bourguiba carriageway nearest to a position.
        public static bool TryKerbSpot(Vector3 near, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero; rotation = Quaternion.identity;
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(TunisCityBuildMenu.JsonPath);
            if (json == null) return false;
            var city = OsmCity.Parse(json.text, TunisCityGenerator.OriginLat, TunisCityGenerator.OriginLon, TunisCityGenerator.QueryRect());
            var p = new Vector2(near.x, near.z);
            float best = float.MaxValue;
            foreach (var r in city.Roads)
            {
                if (!r.IsCar || r.Name == null || !r.Name.Contains("Bourguiba")) continue;
                for (int i = 0; i + 1 < r.Pts.Count; i++)
                {
                    Vector2 a = r.Pts[i], b = r.Pts[i + 1], ab = b - a;
                    if (ab.sqrMagnitude < 25f) continue;
                    float t = Mathf.Clamp(Vector2.Dot(p - a, ab) / ab.sqrMagnitude, 0.2f, 0.8f);
                    Vector2 c = a + ab * t, dir = ab.normalized, right = new Vector2(dir.y, -dir.x);
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Vector2 spot = c + right * side * Mathf.Max(1.2f, r.HalfWidth - 1.3f);
                        float d = Vector2.Distance(spot, p);
                        if (d >= best) continue;
                        best = d;
                        position = new Vector3(spot.x, 0.03f, spot.y);
                        rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
                    }
                }
            }
            return best < 80f;
        }

        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        static Material MaterialAsset(Color color)
        {
            if (cache.TryGetValue(color, out var cached) && cached != null) return cached;
            if (!AssetDatabase.IsValidFolder(VehicleFolder)) AssetDatabase.CreateFolder("Assets/Data", "Vehicles");
            string path = VehicleFolder + "/Car_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = CarBodies.NewMaterial(color); AssetDatabase.CreateAsset(m, path); }
            return cache[color] = m;
        }

        static PhysicsMaterial Frictionless()
        {
            string path = VehicleFolder + "/CarBody_Frictionless.physicMaterial";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m != null) return m;
            if (!AssetDatabase.IsValidFolder(VehicleFolder)) AssetDatabase.CreateFolder("Assets/Data", "Vehicles");
            m = new PhysicsMaterial("CarBody") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
