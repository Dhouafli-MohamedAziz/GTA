using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// <summary>
    /// Dynamic traffic simulation for downtown Tunis and Avenue Habib Bourguiba.
    /// Spawns and controls authentic vehicles:
    /// - Iconic Yellow Tunis Taxis with illuminated rooftop signs
    /// - Tunisian Police Patrol cruisers with flashing lightbars
    /// - Civilian sedans in varied regional colors
    /// Vehicles navigate the Place du 14-Janvier roundabout and the dual carriageways of Avenue Bourguiba.
    /// </summary>
    [ExecuteAlways]
    public class TunisTrafficSystem : MonoBehaviour
    {
        public enum VehicleType { YellowTaxi, PoliceCruiser, CivilianSedan }
        public enum TrafficRoute { RoundaboutLoop, BourguibaWestbound, BourguibaEastbound }

        [Header("Traffic Settings")]
        public int totalVehicles = 14;
        public float baseSpeed = 8.5f; // ~30 km/h city cruising speed
        public float roundaboutRadius = 18.5f;

        private List<TrafficVehicleInstance> vehicles = new List<TrafficVehicleInstance>();

        // Shared materials
        private Material matTaxiYellow;
        private Material matPoliceWhite;
        private Material matPoliceBlue;
        private Material matGlass;
        private Material matTire;
        private Material matRim;
        private Material matHeadlight;
        private Material matTaillight;
        private Material matRoofSign;
        private Material[] civilianColors;

        void OnEnable()
        {
            ClearVehicles();
            InitializeMaterials();
            SpawnTrafficFleet();
        }

        void OnDisable()
        {
            ClearVehicles();
        }

        public void ClearVehicles()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            vehicles.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float time = Time.time;

            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                if (v.root == null) continue;

                // If player is currently driving this vehicle, skip AI traffic movement
                var driveable = v.root.GetComponent<GTADriveableCar>();
                if (driveable != null && driveable.isOccupied) continue;

                // Distance checking to car ahead on same route
                float speedMod = 1.0f;
                for (int j = 0; j < vehicles.Count; j++)
                {
                    if (i == j) continue;
                    var other = vehicles[j];
                    if (other.route != v.route) continue;

                    float dist = Vector3.Distance(v.root.position, other.root.position);
                    if (dist < 7.5f)
                    {
                        // Check if other is ahead
                        Vector3 toOther = (other.root.position - v.root.position).normalized;
                        if (Vector3.Dot(v.root.forward, toOther) > 0.5f)
                        {
                            speedMod = Mathf.Clamp01((dist - 3.5f) / 4.0f);
                            break;
                        }
                    }
                }

                float currentSpeed = v.speed * speedMod;

                // Update route progress
                if (v.route == TrafficRoute.RoundaboutLoop)
                {
                    // Counter-clockwise circulation around Place du 14-Janvier (Y=0)
                    // Angle increases smoothly
                    v.routeProgress += (currentSpeed / v.customRadius) * dt;
                    float angle = v.routeProgress;
                    float x = Mathf.Cos(angle) * v.customRadius;
                    float z = Mathf.Sin(angle) * v.customRadius;

                    Vector3 targetPos = new Vector3(x, 0.08f, z);
                    v.root.position = targetPos;

                    // Tangent heading for counter-clockwise circle
                    Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    v.root.rotation = Quaternion.LookRotation(tangent, Vector3.up);
                }
                else if (v.route == TrafficRoute.BourguibaWestbound)
                {
                    // Driving West (-X) along North carriageway (Z ~ 12.7m)
                    v.routeProgress += currentSpeed * dt;
                    float x = -28f - v.routeProgress;
                    if (x < -315f)
                    {
                        v.routeProgress = 0f; // loop back
                        x = -28f;
                    }

                    v.root.position = new Vector3(x, 0.08f, v.laneZ);
                    v.root.rotation = Quaternion.Euler(0f, 270f, 0f); // facing West (-X)
                }
                else if (v.route == TrafficRoute.BourguibaEastbound)
                {
                    // Driving East (+X) along South carriageway (Z ~ -12.7m) towards roundabout
                    v.routeProgress += currentSpeed * dt;
                    float x = -315f + v.routeProgress;
                    if (x > -28f)
                    {
                        v.routeProgress = 0f; // loop back
                        x = -315f;
                    }

                    v.root.position = new Vector3(x, 0.08f, v.laneZ);
                    v.root.rotation = Quaternion.Euler(0f, 90f, 0f); // facing East (+X)
                }

                // Spin wheels based on distance travelled
                float wheelSpin = (currentSpeed / 0.35f) * dt * Mathf.Rad2Deg;
                v.wheelRotation += wheelSpin;
                foreach (var w in v.wheels)
                {
                    if (w != null) w.localRotation = Quaternion.Euler(v.wheelRotation, 0f, 0f);
                }

                // Police flashing lights
                if (v.type == VehicleType.PoliceCruiser && v.policeLightBar != null)
                {
                    bool flashState = ((int)(time * 6f) % 2) == 0;
                    v.policeLightBar.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",
                        flashState ? new Color(0.95f, 0.05f, 0.05f) : new Color(0.05f, 0.30f, 0.95f));
                }
            }
        }

        private void InitializeMaterials()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            matTaxiYellow = CreateRuntimeMat(sh, "Mat_TaxiYellow", new Color(0.98f, 0.78f, 0.05f), 0.55f);
            matPoliceWhite = CreateRuntimeMat(sh, "Mat_PoliceWhite", new Color(0.96f, 0.96f, 0.96f), 0.60f);
            matPoliceBlue = CreateRuntimeMat(sh, "Mat_PoliceBlue", new Color(0.08f, 0.22f, 0.65f), 0.50f);
            matGlass = CreateRuntimeMat(sh, "Mat_CarGlass", new Color(0.12f, 0.16f, 0.22f), 0.92f);
            matTire = CreateRuntimeMat(sh, "Mat_CarTire", new Color(0.14f, 0.14f, 0.14f), 0.15f);
            matRim = CreateRuntimeMat(sh, "Mat_CarRim", new Color(0.82f, 0.82f, 0.84f), 0.70f, 0.8f);
            matHeadlight = CreateRuntimeMat(sh, "Mat_Headlight", new Color(1.0f, 0.96f, 0.80f), 0.90f);
            matTaillight = CreateRuntimeMat(sh, "Mat_Taillight", new Color(0.90f, 0.05f, 0.05f), 0.70f);
            matRoofSign = CreateRuntimeMat(sh, "Mat_TaxiSign", new Color(0.98f, 0.98f, 0.92f), 0.40f);

            civilianColors = new Material[]
            {
                CreateRuntimeMat(sh, "Civ_White", new Color(0.95f, 0.95f, 0.95f), 0.60f),
                CreateRuntimeMat(sh, "Civ_Graphite", new Color(0.28f, 0.30f, 0.32f), 0.55f, 0.3f),
                CreateRuntimeMat(sh, "Civ_Red", new Color(0.82f, 0.12f, 0.12f), 0.50f),
                CreateRuntimeMat(sh, "Civ_Navy", new Color(0.10f, 0.18f, 0.32f), 0.65f),
                CreateRuntimeMat(sh, "Civ_Silver", new Color(0.75f, 0.76f, 0.78f), 0.70f, 0.5f),
            };
        }

        private void SpawnTrafficFleet()
        {
            // 1. Roundabout vehicles (6 cars circulating Place du 14-Janvier)
            for (int i = 0; i < 6; i++)
            {
                float angleOffset = (i / 6.0f) * Mathf.PI * 2f;
                VehicleType vType = (i % 2 == 0) ? VehicleType.YellowTaxi : ((i == 1) ? VehicleType.PoliceCruiser : VehicleType.CivilianSedan);
                float laneR = (i % 2 == 0) ? 16.5f : 21.0f; // 2 roundabout lanes
                SpawnVehicle(vType, TrafficRoute.RoundaboutLoop, angleOffset, baseSpeed * Random.Range(0.85f, 1.15f), laneR, 0f);
            }

            // 2. Avenue Bourguiba Westbound (4 cars heading West along North roadway)
            for (int i = 0; i < 4; i++)
            {
                float prog = i * 72f + Random.Range(0f, 15f);
                float laneZ = (i % 2 == 0) ? 10.5f : 14.8f; // Lane 1 or Lane 2
                VehicleType vType = (i == 0 || i == 2) ? VehicleType.YellowTaxi : VehicleType.CivilianSedan;
                SpawnVehicle(vType, TrafficRoute.BourguibaWestbound, prog, baseSpeed * Random.Range(0.9f, 1.2f), 0f, laneZ);
            }

            // 3. Avenue Bourguiba Eastbound (4 cars heading East along South roadway)
            for (int i = 0; i < 4; i++)
            {
                float prog = i * 72f + Random.Range(0f, 15f);
                float laneZ = (i % 2 == 0) ? -10.5f : -14.8f;
                VehicleType vType = (i == 1) ? VehicleType.PoliceCruiser : ((i == 3) ? VehicleType.YellowTaxi : VehicleType.CivilianSedan);
                SpawnVehicle(vType, TrafficRoute.BourguibaEastbound, prog, baseSpeed * Random.Range(0.9f, 1.2f), 0f, laneZ);
            }
        }

        private void SpawnVehicle(VehicleType type, TrafficRoute route, float initialProgress, float speed, float customR, float laneZ)
        {
            var carRoot = new GameObject($"Vehicle_{type}_{vehicles.Count}");
            carRoot.transform.SetParent(transform, false);

            var wheels = new List<Transform>();
            Transform lightBar = null;

            // Construct 3D car mesh hierarchy
            BuildCarBody(carRoot.transform, type, wheels, ref lightBar);

            // Add BoxCollider and Rigidbody (kinematic) for player collision
            var bc = carRoot.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.75f, 0f);
            bc.size = new Vector3(2.1f, 1.4f, 4.4f);

            var rb = carRoot.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            // Enable GTA Driveable Car Component
            var driveable = carRoot.AddComponent<GTADriveableCar>();
            driveable.vehicleName = (type == VehicleType.YellowTaxi) ? "Yellow Tunis Taxi" :
                                    ((type == VehicleType.PoliceCruiser) ? "Tunisian Police Cruiser" : "Civilian Sedan");
            driveable.isOccupied = false;
            if (wheels.Count >= 4)
            {
                driveable.frontWheels.Add(wheels[0]);
                driveable.frontWheels.Add(wheels[1]);
                driveable.rearWheels.Add(wheels[2]);
                driveable.rearWheels.Add(wheels[3]);
            }

            var inst = new TrafficVehicleInstance
            {
                root = carRoot.transform,
                type = type,
                route = route,
                speed = speed,
                routeProgress = initialProgress,
                customRadius = customR,
                laneZ = laneZ,
                wheels = wheels,
                policeLightBar = lightBar
            };

            // Position car at initial location on its route
            if (route == TrafficRoute.RoundaboutLoop)
            {
                float angle = initialProgress;
                float x = Mathf.Cos(angle) * customR;
                float z = Mathf.Sin(angle) * customR;
                carRoot.transform.position = new Vector3(x, 0.08f, z);
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                carRoot.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            }
            else if (route == TrafficRoute.BourguibaWestbound)
            {
                float x = -28f - (initialProgress % 280f);
                carRoot.transform.position = new Vector3(x, 0.08f, laneZ);
                carRoot.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
            }
            else if (route == TrafficRoute.BourguibaEastbound)
            {
                float x = -315f + (initialProgress % 280f);
                carRoot.transform.position = new Vector3(x, 0.08f, laneZ);
                carRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }

            vehicles.Add(inst);
        }

        private void BuildCarBody(Transform carParent, VehicleType type, List<Transform> wheels, ref Transform lightBar)
        {
            Material bodyMat = matTaxiYellow;
            if (type == VehicleType.PoliceCruiser) bodyMat = matPoliceWhite;
            else if (type == VehicleType.CivilianSedan) bodyMat = civilianColors[Random.Range(0, civilianColors.Length)];

            // Car dimensions: length 4.4m, width 1.9m, height 1.45m
            // Forward is +Z in car local space

            // 1. Lower Chassis & Fenders
            Prim(PrimitiveType.Cube, carParent, "Chassis_Lower",
                new Vector3(0f, 0.42f, 0f), new Vector3(1.90f, 0.45f, 4.30f), bodyMat);

            // 2. Cabin & Roof (tapered greenhouse)
            Prim(PrimitiveType.Cube, carParent, "Cabin_Upper",
                new Vector3(0f, 0.95f, -0.22f), new Vector3(1.68f, 0.65f, 2.35f), bodyMat);

            // 3. Windshield & Windows
            // Front Windshield
            var frontGlass = Prim(PrimitiveType.Cube, carParent, "Glass_Windshield",
                new Vector3(0f, 0.96f, 0.92f), new Vector3(1.60f, 0.58f, 0.45f), matGlass);
            frontGlass.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

            // Rear Window
            var rearGlass = Prim(PrimitiveType.Cube, carParent, "Glass_Rear",
                new Vector3(0f, 0.96f, -1.36f), new Vector3(1.60f, 0.55f, 0.45f), matGlass);
            rearGlass.transform.localRotation = Quaternion.Euler(-26f, 0f, 0f);

            // Side Windows
            Prim(PrimitiveType.Cube, carParent, "Glass_Sides",
                new Vector3(0f, 0.98f, -0.22f), new Vector3(1.72f, 0.52f, 1.85f), matGlass);

            // 4. Bumpers
            Prim(PrimitiveType.Cube, carParent, "Bumper_Front",
                new Vector3(0f, 0.32f, 2.18f), new Vector3(1.86f, 0.28f, 0.16f), matTire);
            Prim(PrimitiveType.Cube, carParent, "Bumper_Rear",
                new Vector3(0f, 0.32f, -2.18f), new Vector3(1.86f, 0.28f, 0.16f), matTire);

            // 5. Headlights and Taillights
            // Front Headlights
            Prim(PrimitiveType.Cube, carParent, "Headlight_L",
                new Vector3(0.72f, 0.52f, 2.16f), new Vector3(0.32f, 0.16f, 0.08f), matHeadlight);
            Prim(PrimitiveType.Cube, carParent, "Headlight_R",
                new Vector3(-0.72f, 0.52f, 2.16f), new Vector3(0.32f, 0.16f, 0.08f), matHeadlight);

            // Rear Taillights
            Prim(PrimitiveType.Cube, carParent, "Taillight_L",
                new Vector3(0.72f, 0.55f, -2.16f), new Vector3(0.32f, 0.16f, 0.08f), matTaillight);
            Prim(PrimitiveType.Cube, carParent, "Taillight_R",
                new Vector3(-0.72f, 0.55f, -2.16f), new Vector3(0.32f, 0.16f, 0.08f), matTaillight);

            // 6. Wheels (4 spinning wheels with tires and rims)
            float[] wheelX = new float[] { 0.95f, -0.95f };
            float[] wheelZ = new float[] { 1.35f, -1.35f };

            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    var wheelRoot = new GameObject($"Wheel_{i}_{j}");
                    wheelRoot.transform.SetParent(carParent, false);
                    wheelRoot.transform.localPosition = new Vector3(wheelX[i], 0.34f, wheelZ[j]);

                    // Tire
                    var tire = Prim(PrimitiveType.Cylinder, wheelRoot.transform, "Tire",
                        Vector3.zero, new Vector3(0.68f, 0.22f, 0.68f), matTire);
                    tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                    // Hubcap Rim
                    var rim = Prim(PrimitiveType.Cylinder, wheelRoot.transform, "Rim",
                        new Vector3(wheelX[i] > 0f ? 0.02f : -0.02f, 0f, 0f),
                        new Vector3(0.46f, 0.23f, 0.46f), matRim);
                    rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                    wheels.Add(wheelRoot.transform);
                }
            }

            // 7. Specialized Celebrity / Tunis Livery
            if (type == VehicleType.YellowTaxi)
            {
                // Red and White "TAXI" Roof Light Sign
                var taxiSign = Prim(PrimitiveType.Cube, carParent, "Taxi_RoofSign",
                    new Vector3(0f, 1.38f, 0.10f), new Vector3(0.62f, 0.18f, 0.26f), matRoofSign);
                // Black protective side rubbing strips
                Prim(PrimitiveType.Cube, carParent, "Taxi_SideStrip_L",
                    new Vector3(0.96f, 0.42f, 0f), new Vector3(0.04f, 0.08f, 3.8f), matTire);
                Prim(PrimitiveType.Cube, carParent, "Taxi_SideStrip_R",
                    new Vector3(-0.96f, 0.42f, 0f), new Vector3(0.04f, 0.08f, 3.8f), matTire);
            }
            else if (type == VehicleType.PoliceCruiser)
            {
                // Blue Police Door Side Livery
                Prim(PrimitiveType.Cube, carParent, "Police_Decal_L",
                    new Vector3(0.96f, 0.42f, -0.15f), new Vector3(0.02f, 0.22f, 2.2f), matPoliceBlue);
                Prim(PrimitiveType.Cube, carParent, "Police_Decal_R",
                    new Vector3(-0.96f, 0.42f, -0.15f), new Vector3(0.02f, 0.22f, 2.2f), matPoliceBlue);

                // Flashing Emergency Lightbar on Roof
                var bar = Prim(PrimitiveType.Cube, carParent, "Police_LightBar",
                    new Vector3(0f, 1.36f, -0.15f), new Vector3(0.85f, 0.14f, 0.22f), matPoliceBlue);
                lightBar = bar.transform;
            }
        }

        private GameObject Prim(PrimitiveType type, Transform parent, string name,
                                 Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            return go;
        }

        private Material CreateRuntimeMat(Shader sh, string name, Color color, float smoothness, float metallic = 0f)
        {
            var m = new Material(sh) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        private class TrafficVehicleInstance
        {
            public Transform root;
            public VehicleType type;
            public TrafficRoute route;
            public float speed;
            public float routeProgress;
            public float customRadius;
            public float laneZ;
            public float wheelRotation;
            public List<Transform> wheels;
            public Transform policeLightBar;
        }
    }
}
