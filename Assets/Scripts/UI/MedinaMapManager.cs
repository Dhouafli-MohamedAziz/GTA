using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Tunisia.UI
{
    /// Tactical In-Game Map for Tunis and the Medina:
    /// - Opens / closes dynamically with TAB, M, or on-screen button
    /// - Vector map drawn directly via GL & OnGUI (100% reliable in any render pipeline)
    /// - Automatically adapts to whatever city data is loaded (tunis_centre, medina, etc.)
    /// - Dynamic zoom range sized to city bounding box
    /// - Real-time Player Indicator (cyan heading arrow + pulsing radar wave)
    /// - Dynamic district / street name detection based on nearest POIs
    /// - Interactive Zoom (mouse scroll) and Pan (right-click drag / space to center)
    public class MedinaMapManager : MonoBehaviour
    {
        public static MedinaMapManager Instance { get; private set; }

        [Header("References")]
        public Transform player;
        public TextAsset overpassJson;
        public MedinaBuilder builder;

        [Header("Map Settings")]
        public float defaultZoomMeters = 240f;   // Visible area width in meters
        public float minZoomMeters = 40f;
        public float maxZoomMeters = 1500f;      // Dynamically adjusted to city bounds

        [Header("State")]
        public bool isMapOpen = false;

        float currentZoom;
        Vector2 mapCenter;       // in world X, Z meters
        Vector2 panOffset;       // pan delta in meters
        bool isDragging;
        Vector2 lastMousePos;
        int lastToggleFrame = -1;

        // Cache tracking for dynamic reload
        TextAsset lastParsedJson;
        double lastParsedLat = double.NaN;
        double lastParsedLon = double.NaN;

        // Parsed Map Geometry
        struct MapPoly
        {
            public List<Vector2> pts; // in world X, Z
            public Color color;
            public string name;
            public bool isMosque;
            public bool isMinaret;
        }
        struct MapRoad
        {
            public List<Vector2> pts;
            public float width;
            public string name;
        }
        struct MapPOI
        {
            public Vector2 pos;
            public string label;
            public Color color;
        }

        readonly List<MapPoly> buildings = new List<MapPoly>();
        readonly List<MapRoad> roads = new List<MapRoad>();
        readonly List<MapPOI> pois = new List<MapPOI>();

        static Material lineMat;
        GUIStyle titleStyle;
        GUIStyle districtStyle;
        GUIStyle coordStyle;
        GUIStyle poiStyle;
        GUIStyle hintStyle;
        GUIStyle closeBtnStyle;
        bool stylesReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoSpawnOnPlay()
        {
            if (Instance == null && Object.FindAnyObjectByType<MedinaMapManager>() == null)
            {
                var go = new GameObject("MapManager");
                Instance = go.AddComponent<MedinaMapManager>();
                Debug.Log("<color=cyan><b>[MedinaMapManager]</b> Initialized!</color>");
            }
        }

        public static void Toggle()
        {
            if (Instance != null) Instance.ToggleMap();
        }

        public static void RequestRefresh()
        {
            if (Instance != null)
            {
                Instance.lastParsedJson = null;
                Instance.CheckAndRefreshMapData();
            }
        }

        void Awake()
        {
            Instance = this;
            currentZoom = defaultZoomMeters;
            EnsureReferences();
            CheckAndRefreshMapData();
        }

        void EnsureReferences()
        {
            if (!player)
            {
                var p = Object.FindAnyObjectByType<ThirdPersonPlayer>();
                if (p) player = p.transform;
                else
                {
                    var pTag = GameObject.FindWithTag("Player");
                    if (pTag) player = pTag.transform;
                }
            }

            if (!builder)
            {
                builder = Object.FindAnyObjectByType<MedinaBuilder>();
            }

            if (builder != null && builder.overpassJson != null)
            {
                if (overpassJson != builder.overpassJson)
                {
                    overpassJson = builder.overpassJson;
                }
            }

            if (!overpassJson)
            {
                overpassJson = Resources.Load<TextAsset>("tunis_centre");
#if UNITY_EDITOR
                if (!overpassJson)
                {
                    overpassJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/tunis_centre.json");
                }
                if (!overpassJson)
                {
                    overpassJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/medina.json");
                }
#endif
            }
        }

        void Start()
        {
            CenterOnPlayer();
        }

        public void CheckAndRefreshMapData()
        {
            EnsureReferences();

            if (builder != null)
            {
                if (builder.overpassJson != null) overpassJson = builder.overpassJson;
                GeoUtils.SetOrigin(builder.originLat, builder.originLon);
            }

            double curLat = builder != null ? builder.originLat : 0.0;
            double curLon = builder != null ? builder.originLon : 0.0;

            // If JSON or Origin or data is empty, parse dynamically
            bool needsParse = (buildings.Count == 0 && roads.Count == 0)
                              || overpassJson != lastParsedJson
                              || System.Math.Abs(curLat - lastParsedLat) > 1e-6
                              || System.Math.Abs(curLon - lastParsedLon) > 1e-6;

            if (needsParse && overpassJson != null)
            {
                ParseMapData();
            }
        }

        public void ParseMapData()
        {
            if (!overpassJson) return;

            if (builder != null)
            {
                GeoUtils.SetOrigin(builder.originLat, builder.originLon);
                lastParsedLat = builder.originLat;
                lastParsedLon = builder.originLon;
            }
            lastParsedJson = overpassJson;

            buildings.Clear();
            roads.Clear();
            pois.Clear();

            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;

            try
            {
                var root = JObject.Parse(overpassJson.text);
                var elements = root["elements"];
                if (elements == null) return;

                foreach (var el in elements)
                {
                    if ((string)el["type"] != "way" || el["geometry"] == null) continue;
                    var tags = el["tags"] as JObject;
                    if (tags == null) continue;

                    var pts = new List<Vector2>();
                    foreach (var g in el["geometry"])
                    {
                        if (g == null || g.Type != JTokenType.Object || g["lat"] == null || g["lon"] == null)
                            continue;

                        Vector3 w = GeoUtils.ToWorld((double)g["lat"], (double)g["lon"]);
                        pts.Add(new Vector2(w.x, w.z));

                        minX = Mathf.Min(minX, w.x);
                        maxX = Mathf.Max(maxX, w.x);
                        minZ = Mathf.Min(minZ, w.z);
                        maxZ = Mathf.Max(maxZ, w.z);
                    }
                    if (pts.Count < 2) continue;

                    if (tags["building"] != null)
                    {
                        string bName = tags["name"] != null ? (string)tags["name"] : "";
                        string bTagStr = tags["building"].ToString().ToLowerInvariant();
                        bool isMosque = bTagStr.Contains("mosque") || bName.Contains("Zaytuna") || bName.Contains("Zitouna");
                        bool isMinaret = bTagStr.Contains("tower") || bName.Contains("Minaret");

                        Color col = isMinaret ? new Color(0.95f, 0.60f, 0.25f, 0.95f) :
                                    isMosque ? new Color(0.85f, 0.75f, 0.45f, 0.95f) :
                                               new Color(0.90f, 0.88f, 0.82f, 0.90f);

                        buildings.Add(new MapPoly
                        {
                            pts = pts,
                            color = col,
                            name = bName,
                            isMosque = isMosque,
                            isMinaret = isMinaret
                        });

                        // Add POI for named landmarks
                        if (!string.IsNullOrEmpty(bName))
                        {
                            Vector2 center = Vector2.zero;
                            for (int i = 0; i < pts.Count; i++) center += pts[i];
                            center /= pts.Count;

                            pois.Add(new MapPOI
                            {
                                pos = center,
                                label = bName,
                                color = isMosque ? new Color(1f, 0.85f, 0.3f) : new Color(0.9f, 0.9f, 0.9f)
                            });
                        }
                    }
                    else if (tags["highway"] != null)
                    {
                        string hName = tags["name"] != null ? (string)tags["name"] : "";
                        string hType = tags["highway"].ToString();
                        float w = (hType == "pedestrian" || hType == "living_street") ? 4f : 3f;

                        roads.Add(new MapRoad
                        {
                            pts = pts,
                            width = w,
                            name = hName
                        });

                        // Add POI for main named streets
                        if (!string.IsNullOrEmpty(hName))
                        {
                            Vector2 mid = pts[pts.Count / 2];
                            pois.Add(new MapPOI
                            {
                                pos = mid,
                                label = hName,
                                color = new Color(0.35f, 0.85f, 1f)
                            });
                        }
                    }
                }

                // Adjust dynamic max zoom to cover city bounds comfortably
                if (minX < maxX && minZ < maxZ)
                {
                    float cityDim = Mathf.Max(maxX - minX, maxZ - minZ);
                    maxZoomMeters = Mathf.Max(600f, cityDim * 1.25f);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[MedinaMapManager] Error parsing overpass JSON: " + ex.Message);
            }
        }

        void Update()
        {
            // 1. Toggle: the Map action (Tab / M / gamepad View); Escape closes.
            bool toggle = Tunisia.Player.GameInput.MapPressed;
            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) esc = true;
#endif

            if (toggle)
            {
                ToggleMap();
            }
            else if (esc && isMapOpen)
            {
                SetMapActive(false);
            }

            if (isMapOpen)
            {
                HandlePanAndZoom();
            }
        }

        public void ToggleMap()
        {
            // Prevent double-toggle in the same frame
            if (Time.frameCount == lastToggleFrame) return;
            lastToggleFrame = Time.frameCount;
            SetMapActive(!isMapOpen);
        }

        public void SetMapActive(bool active)
        {
            isMapOpen = active;
            lastToggleFrame = Time.frameCount;

            // Lock / unlock third person controls
            if (player)
            {
                var tp = player.GetComponent<ThirdPersonPlayer>();
                if (tp) tp.isInputLocked = active;
            }

            if (active)
            {
                // Dynamically refresh data in case city or origin changed
                CheckAndRefreshMapData();

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                CenterOnPlayer();
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void CenterOnPlayer()
        {
            if (player)
            {
                mapCenter = new Vector2(player.position.x, player.position.z);
                panOffset = Vector2.zero;
            }
        }

        void HandlePanAndZoom()
        {
            // Mouse Scroll Zoom
            float scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null) scroll = Mouse.current.scroll.ReadValue().y * 0.05f;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { if (Mathf.Abs(scroll) < 0.01f) scroll = Input.GetAxis("Mouse ScrollWheel") * 10f; } catch { }
#endif
            if (Mathf.Abs(scroll) > 0.01f)
            {
                currentZoom = Mathf.Clamp(currentZoom - scroll * 24f, minZoomMeters, maxZoomMeters);
            }

            // Right-Click Drag Pan
            bool rmb = false;
            Vector2 mousePos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                rmb = mouse.rightButton.isPressed;
                mousePos = mouse.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (!rmb && Input.GetMouseButton(1))
                {
                    rmb = true;
                    mousePos = Input.mousePosition;
                }
            }
            catch { }
#endif

            if (rmb)
            {
                if (!isDragging)
                {
                    isDragging = true;
                    lastMousePos = mousePos;
                }
                else
                {
                    Vector2 delta = mousePos - lastMousePos;
                    lastMousePos = mousePos;
                    float worldPerPixel = currentZoom / 800f;
                    panOffset.x -= delta.x * worldPerPixel;
                    panOffset.y -= delta.y * worldPerPixel;
                }
            }
            else
            {
                isDragging = false;
            }

            // Spacebar to re-center
            bool space = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) space = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { if (Input.GetKeyDown(KeyCode.Space)) space = true; } catch { }
#endif
            if (space) CenterOnPlayer();
        }

        // ------------------------------------------------------------- GUI Rendering

        void InitStyles()
        {
            if (stylesReady) return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            titleStyle.normal.textColor = new Color(1f, 0.88f, 0.45f);

            districtStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            districtStyle.normal.textColor = new Color(0.1f, 0.95f, 1f);

            coordStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            coordStyle.normal.textColor = new Color(0.75f, 0.82f, 0.92f);

            poiStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            hintStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            closeBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            stylesReady = true;
        }

        bool photoMode;
        void OnEnable() => Tunisia.Core.EventBus.Subscribe<Tunisia.Core.PhotoModeChanged>(OnPhotoMode);
        void OnDisable() => Tunisia.Core.EventBus.Unsubscribe<Tunisia.Core.PhotoModeChanged>(OnPhotoMode);
        void OnPhotoMode(Tunisia.Core.PhotoModeChanged e) => photoMode = e.Active;

        void OnGUI()
        {
            if (photoMode) return;   // keep photos clean
            InitStyles();

            // Raw IMGUI Key Event Interception with frame guard to avoid double-toggle
            Event e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Tab || e.keyCode == KeyCode.M)
                {
                    ToggleMap();
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Escape && isMapOpen)
                {
                    SetMapActive(false);
                    e.Use();
                }
            }

            // Closed State: a small clickable hint in the bottom-left (the HUD owns the top corners)
            if (!isMapOpen)
            {
                GUI.backgroundColor = new Color(0.10f, 0.14f, 0.20f, 0.85f);
                if (GUI.Button(new Rect(18, Screen.height - 56, 140, 38), "[TAB] CARTE", hintStyle))
                {
                    ToggleMap();
                }
                return;
            }

            // Open State: Draw Complete Tactical Map
            DrawMapGUI();
        }

        /// A diamond pin with a dark outline.
        static void MapPin(Vector2 c, Color color)
        {
            GL.Begin(GL.QUADS);
            GL.Color(new Color(0.05f, 0.07f, 0.1f, 1f));
            GL.Vertex3(c.x, c.y - 13f, 0); GL.Vertex3(c.x + 13f, c.y, 0); GL.Vertex3(c.x, c.y + 13f, 0); GL.Vertex3(c.x - 13f, c.y, 0);
            GL.Color(color);
            GL.Vertex3(c.x, c.y - 10f, 0); GL.Vertex3(c.x + 10f, c.y, 0); GL.Vertex3(c.x, c.y + 10f, 0); GL.Vertex3(c.x - 10f, c.y, 0);
            GL.End();
        }

        void DrawMapGUI()
        {
            float sw = Screen.width;
            float sh = Screen.height;

            // 1. Dark Fullscreen Overlay
            CreateLineMaterial();
            lineMat.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix();

            GL.Begin(GL.QUADS);
            GL.Color(new Color(0.04f, 0.05f, 0.08f, 0.90f));
            GL.Vertex3(0, 0, 0);
            GL.Vertex3(sw, 0, 0);
            GL.Vertex3(sw, sh, 0);
            GL.Vertex3(0, sh, 0);
            GL.End();

            // 2. Centered Map Viewport Box
            float boxSize = Mathf.Min(sw * 0.82f, sh * 0.82f, 850f);
            Rect mapRect = new Rect((sw - boxSize) * 0.5f, (sh - boxSize) * 0.5f + 10f, boxSize, boxSize);

            // Map Backdrop
            GL.Begin(GL.QUADS);
            GL.Color(new Color(0.11f, 0.13f, 0.18f, 1f));
            GL.Vertex3(mapRect.x, mapRect.y, 0);
            GL.Vertex3(mapRect.x + mapRect.width, mapRect.y, 0);
            GL.Vertex3(mapRect.x + mapRect.width, mapRect.y + mapRect.height, 0);
            GL.Vertex3(mapRect.x, mapRect.y + mapRect.height, 0);
            GL.End();

            // Viewport center in world meters
            Vector2 curCenter = mapCenter + panOffset;
            float aspect = 1f;
            float halfW = currentZoom * 0.5f;
            float halfH = (currentZoom / aspect) * 0.5f;

            // Helper Lambda: World meters to Screen Pixels inside mapRect
            Vector2 WorldToMap(Vector2 w)
            {
                float nx = (w.x - (curCenter.x - halfW)) / currentZoom;
                float ny = (w.y - (curCenter.y - halfH)) / currentZoom;
                return new Vector2(
                    mapRect.x + nx * mapRect.width,
                    mapRect.y + (1f - ny) * mapRect.height
                );
            }

            // 3. Draw Roads
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.32f, 0.36f, 0.44f, 0.9f));
            foreach (var road in roads)
            {
                for (int i = 0; i < road.pts.Count - 1; i++)
                {
                    Vector2 p1 = WorldToMap(road.pts[i]);
                    Vector2 p2 = WorldToMap(road.pts[i + 1]);
                    Vector2 dir = (p2 - p1).normalized;
                    Vector2 n = new Vector2(-dir.y, dir.x) * 2f;
                    GL.Vertex3(p1.x, p1.y, 0); GL.Vertex3(p2.x, p2.y, 0);
                    GL.Vertex3(p1.x + n.x, p1.y + n.y, 0); GL.Vertex3(p2.x + n.x, p2.y + n.y, 0);
                    GL.Vertex3(p1.x - n.x, p1.y - n.y, 0); GL.Vertex3(p2.x - n.x, p2.y - n.y, 0);
                }
            }
            GL.End();

            // 4. Draw Buildings (Footprint Polygons)
            GL.Begin(GL.TRIANGLES);
            foreach (var b in buildings)
            {
                if (b.pts.Count < 3) continue;
                GL.Color(b.color);

                Vector2 p0 = WorldToMap(b.pts[0]);
                for (int i = 1; i < b.pts.Count - 1; i++)
                {
                    Vector2 p1 = WorldToMap(b.pts[i]);
                    Vector2 p2 = WorldToMap(b.pts[i + 1]);
                    GL.Vertex3(p0.x, p0.y, 0);
                    GL.Vertex3(p1.x, p1.y, 0);
                    GL.Vertex3(p2.x, p2.y, 0);
                }
            }
            GL.End();

            // Building Outlines
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.18f, 0.20f, 0.25f, 0.8f));
            foreach (var b in buildings)
            {
                for (int i = 0; i < b.pts.Count - 1; i++)
                {
                    Vector2 p1 = WorldToMap(b.pts[i]);
                    Vector2 p2 = WorldToMap(b.pts[i + 1]);
                    GL.Vertex3(p1.x, p1.y, 0);
                    GL.Vertex3(p2.x, p2.y, 0);
                }
            }
            GL.End();

            // 4b. The GPS: route, next stop, and the uncle's parked taxi.
            if (Tunisia.World.City.Gps.Active && Tunisia.World.City.Gps.Route.Count > 1)
            {
                var route = Tunisia.World.City.Gps.Route;
                GL.Begin(GL.QUADS);
                GL.Color(Tunisia.World.City.Gps.Color);
                for (int i = 0; i + 1 < route.Count; i++)
                {
                    Vector2 a = WorldToMap(new Vector2(route[i].x, route[i].z));
                    Vector2 b = WorldToMap(new Vector2(route[i + 1].x, route[i + 1].z));
                    Vector2 d = b - a;
                    if (d.sqrMagnitude < 1e-4f) continue;
                    Vector2 n = new Vector2(-d.y, d.x).normalized * 3f;
                    GL.Vertex3(a.x + n.x, a.y + n.y, 0); GL.Vertex3(b.x + n.x, b.y + n.y, 0);
                    GL.Vertex3(b.x - n.x, b.y - n.y, 0); GL.Vertex3(a.x - n.x, a.y - n.y, 0);
                }
                GL.End();
            }
            if (Tunisia.World.City.Gps.Active) MapPin(WorldToMap(new Vector2(Tunisia.World.City.Gps.Target.x, Tunisia.World.City.Gps.Target.z)), Tunisia.World.City.Gps.Color);
            if (Tunisia.World.City.Gps.HasMarker) MapPin(WorldToMap(new Vector2(Tunisia.World.City.Gps.Marker.x, Tunisia.World.City.Gps.Marker.z)), new Color(1f, 0.8f, 0.2f));
            if (Tunisia.World.City.Gps.HasHint) MapPin(WorldToMap(new Vector2(Tunisia.World.City.Gps.Hint.x, Tunisia.World.City.Gps.Hint.z)), new Color(0.4f, 0.75f, 1f));

            // 5. Player Indicator (Vibrant Cyan Arrow + Pulsing Radar)
            if (player)
            {
                Vector2 playerWorld = new Vector2(player.position.x, player.position.z);
                Vector2 pMap = WorldToMap(playerWorld);

                // Radar Ripple Wave
                float pulse = (Time.unscaledTime * 1.5f) % 1f;
                float r = 8f + pulse * 28f;
                GL.Begin(GL.LINES);
                GL.Color(new Color(0f, 0.95f, 1f, (1f - pulse) * 0.9f));
                int segs = 24;
                for (int i = 0; i < segs; i++)
                {
                    float a1 = (i / (float)segs) * Mathf.PI * 2f;
                    float a2 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                    GL.Vertex3(pMap.x + Mathf.Cos(a1) * r, pMap.y + Mathf.Sin(a1) * r, 0);
                    GL.Vertex3(pMap.x + Mathf.Cos(a2) * r, pMap.y + Mathf.Sin(a2) * r, 0);
                }
                GL.End();

                // Arrow Geometry pointing with player heading
                float yaw = player.eulerAngles.y;
                float rad = (yaw - 90f) * Mathf.Deg2Rad;
                Vector2 fwd = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 rgt = new Vector2(-fwd.y, fwd.x);

                Vector2 tip = pMap + fwd * 15f;
                Vector2 left = pMap - fwd * 8f + rgt * 7f;
                Vector2 right = pMap - fwd * 8f - rgt * 7f;
                Vector2 mid = pMap - fwd * 4f;

                GL.Begin(GL.TRIANGLES);
                GL.Color(new Color(0f, 0.95f, 1f, 1f));
                GL.Vertex3(tip.x, tip.y, 0);
                GL.Vertex3(left.x, left.y, 0);
                GL.Vertex3(mid.x, mid.y, 0);

                GL.Vertex3(tip.x, tip.y, 0);
                GL.Vertex3(mid.x, mid.y, 0);
                GL.Vertex3(right.x, right.y, 0);

                // White Inner Core
                GL.Color(Color.white);
                Vector2 innerLeft = pMap + (left - pMap) * 0.5f;
                Vector2 innerRight = pMap + (right - pMap) * 0.5f;
                GL.Vertex3(tip.x, tip.y, 0);
                GL.Vertex3(innerLeft.x, innerLeft.y, 0);
                GL.Vertex3(innerRight.x, innerRight.y, 0);
                GL.End();
            }

            // 6. Viewport Border Frame
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.28f, 0.35f, 0.48f, 1f));
            GL.Vertex3(mapRect.x, mapRect.y, 0); GL.Vertex3(mapRect.x + mapRect.width, mapRect.y, 0);
            GL.Vertex3(mapRect.x + mapRect.width, mapRect.y, 0); GL.Vertex3(mapRect.x + mapRect.width, mapRect.y + mapRect.height, 0);
            GL.Vertex3(mapRect.x + mapRect.width, mapRect.y + mapRect.height, 0); GL.Vertex3(mapRect.x, mapRect.y + mapRect.height, 0);
            GL.Vertex3(mapRect.x, mapRect.y + mapRect.height, 0); GL.Vertex3(mapRect.x, mapRect.y, 0);
            GL.End();

            GL.PopMatrix();

            // --------------------------------------------------------- 2D Text Overlay
            // Compass Rose in Top-Right
            GUI.color = new Color(0f, 0.95f, 1f, 0.95f);
            GUI.Label(new Rect(mapRect.x + mapRect.width - 50, mapRect.y + 12, 40, 45), "▲\nN", titleStyle);

            // Landmark POI Labels
            foreach (var p in pois)
            {
                Vector2 pos = WorldToMap(p.pos);
                if (mapRect.Contains(pos))
                {
                    poiStyle.normal.textColor = p.color;
                    GUI.Label(new Rect(pos.x - 70, pos.y - 12, 140, 24), "• " + p.label, poiStyle);
                }
            }

            // Header Title
            GUI.color = Color.white;
            GUI.Label(new Rect(0, mapRect.y - 50, sw, 35), "C A R T E   T A C T I Q U E   -   T U N I S", titleStyle);

            // Footer District & Info
            if (player)
            {
                string district = GetNearestDistrict(player.position);
                GUI.Label(new Rect(0, mapRect.y + mapRect.height + 8, sw, 25), district, districtStyle);

                string coords = $"X: {player.position.x:F0}m  |  Z: {player.position.z:F0}m  |  Cap: {player.eulerAngles.y:F0}°  |  Zoom: {currentZoom:F0}m";
                GUI.Label(new Rect(0, mapRect.y + mapRect.height + 32, sw, 20), coords, coordStyle);
            }

            // Controls Hint
            GUI.Label(new Rect(0, mapRect.y + mapRect.height + 52, sw, 20), "TAB / M / Echap: Fermer  |  Molette: Zoom  |  Clic-Droit Glisser: Deplacer  |  Espace: Centrer", coordStyle);

            // Close Button in Top Right of Window
            GUI.backgroundColor = new Color(0.8f, 0.2f, 0.2f, 0.9f);
            if (GUI.Button(new Rect(sw - 130, 20, 110, 36), "✕ FERMER", closeBtnStyle))
            {
                SetMapActive(false);
            }
        }

        string GetNearestDistrict(Vector3 pos)
        {
            Vector2 p = new Vector2(pos.x, pos.z);
            float bestDist = float.MaxValue;
            string bestLabel = "";

            for (int i = 0; i < pois.Count; i++)
            {
                float d = Vector2.Distance(p, pois[i].pos);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestLabel = pois[i].label;
                }
            }

            if (bestDist < 120f && !string.IsNullOrEmpty(bestLabel))
            {
                return bestLabel.ToUpperInvariant();
            }

            return "CENTRE-VILLE DE TUNIS";
        }

        static void CreateLineMaterial()
        {
            if (!lineMat)
            {
                Shader shader = Shader.Find("Hidden/Internal-Colored");
                lineMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                lineMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                lineMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                lineMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                lineMat.SetInt("_ZWrite", 0);
            }
        }
    }
}
