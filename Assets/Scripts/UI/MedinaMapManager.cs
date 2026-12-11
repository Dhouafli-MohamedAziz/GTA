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

        [Header("Map Data Origin")]
        public double mapOriginLat = Tunisia.World.City.TunisCityGenerator.OriginLat;
        public double mapOriginLon = Tunisia.World.City.TunisCityGenerator.OriginLon;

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
        struct VisibleMapPOI
        {
            public MapPOI poi;
            public float distanceSquared;
        }

        readonly List<MapPoly> buildings = new List<MapPoly>();
        readonly List<MapRoad> roads = new List<MapRoad>();
        readonly List<MapPOI> pois = new List<MapPOI>();
        readonly List<Vector2> clippedPolygonA = new List<Vector2>();
        readonly List<Vector2> clippedPolygonB = new List<Vector2>();
        readonly List<VisibleMapPOI> visiblePois = new List<VisibleMapPOI>(8);
        readonly List<Rect> placedPoiLabels = new List<Rect>(8);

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

            if (builder != null && builder.overpassJson != null)
                overpassJson = builder.overpassJson;

            GetMapOrigin(out double curLat, out double curLon);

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

            GetMapOrigin(out double originLat, out double originLon);
            lastParsedLat = originLat;
            lastParsedLon = originLon;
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

                        Vector3 w = GeoUtils.ToWorld((double)g["lat"], (double)g["lon"], originLat, originLon);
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

        void GetMapOrigin(out double lat, out double lon)
        {
            if (builder != null && builder.overpassJson != null)
            {
                lat = builder.originLat;
                lon = builder.originLon;
            }
            else
            {
                lat = mapOriginLat;
                lon = mapOriginLon;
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
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip,
                wordWrap = false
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

            // 3. Draw Roads
            GL.Begin(GL.LINES);
            GL.Color(new Color(0.32f, 0.36f, 0.44f, 0.9f));
            foreach (var road in roads)
            {
                for (int i = 0; i < road.pts.Count - 1; i++)
                {
                    Vector2 p1 = WorldToMap(road.pts[i], mapRect, curCenter, currentZoom);
                    Vector2 p2 = WorldToMap(road.pts[i + 1], mapRect, curCenter, currentZoom);
                    if (!ClipLineToRect(ref p1, ref p2, mapRect)) continue;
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
                var clipped = ClipPolygonToRect(b.pts, mapRect, curCenter, currentZoom);
                if (clipped.Count < 3) continue;
                GL.Color(b.color);

                Vector2 p0 = clipped[0];
                for (int i = 1; i < clipped.Count - 1; i++)
                {
                    Vector2 p1 = clipped[i];
                    Vector2 p2 = clipped[i + 1];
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
                var clipped = ClipPolygonToRect(b.pts, mapRect, curCenter, currentZoom);
                for (int i = 0; i < clipped.Count; i++)
                {
                    Vector2 p1 = clipped[i];
                    Vector2 p2 = clipped[(i + 1) % clipped.Count];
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
                    Vector2 a = WorldToMap(new Vector2(route[i].x, route[i].z), mapRect, curCenter, currentZoom);
                    Vector2 b = WorldToMap(new Vector2(route[i + 1].x, route[i + 1].z), mapRect, curCenter, currentZoom);
                    if (!ClipLineToRect(ref a, ref b, mapRect)) continue;
                    Vector2 d = b - a;
                    if (d.sqrMagnitude < 1e-4f) continue;
                    Vector2 n = new Vector2(-d.y, d.x).normalized * 3f;
                    GL.Vertex3(a.x + n.x, a.y + n.y, 0); GL.Vertex3(b.x + n.x, b.y + n.y, 0);
                    GL.Vertex3(b.x - n.x, b.y - n.y, 0); GL.Vertex3(a.x - n.x, a.y - n.y, 0);
                }
                GL.End();
            }
            if (Tunisia.World.City.Gps.Active)
            {
                Vector2 pos = WorldToMap(new Vector2(Tunisia.World.City.Gps.Target.x, Tunisia.World.City.Gps.Target.z), mapRect, curCenter, currentZoom);
                if (mapRect.Contains(pos)) MapPin(pos, Tunisia.World.City.Gps.Color);
            }
            if (Tunisia.World.City.Gps.HasMarker)
            {
                Vector2 pos = WorldToMap(new Vector2(Tunisia.World.City.Gps.Marker.x, Tunisia.World.City.Gps.Marker.z), mapRect, curCenter, currentZoom);
                if (mapRect.Contains(pos)) MapPin(pos, new Color(1f, 0.8f, 0.2f));
            }
            if (Tunisia.World.City.Gps.HasHint)
            {
                Vector2 pos = WorldToMap(new Vector2(Tunisia.World.City.Gps.Hint.x, Tunisia.World.City.Gps.Hint.z), mapRect, curCenter, currentZoom);
                if (mapRect.Contains(pos)) MapPin(pos, new Color(0.4f, 0.75f, 1f));
            }

            // 5. Player Indicator (Vibrant Cyan Arrow + Pulsing Radar)
            if (player)
            {
                Vector2 playerWorld = new Vector2(player.position.x, player.position.z);
                Vector2 pMap = WorldToMap(playerWorld, mapRect, curCenter, currentZoom);

                if (mapRect.Contains(pMap))
                {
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

            DrawPoiLabels(curCenter, mapRect);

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

        void DrawPoiLabels(Vector2 curCenter, Rect mapRect)
        {
            const int maxLabels = 5;
            visiblePois.Clear();

            foreach (var poi in pois)
            {
                Vector2 pos = WorldToMap(poi.pos, mapRect, curCenter, currentZoom);
                if (!mapRect.Contains(pos)) continue;

                float distanceSquared = (poi.pos - curCenter).sqrMagnitude;
                int insertAt = visiblePois.Count;
                for (int i = 0; i < visiblePois.Count; i++)
                {
                    if (distanceSquared < visiblePois[i].distanceSquared)
                    {
                        insertAt = i;
                        break;
                    }
                }

                if (insertAt >= maxLabels) continue;
                visiblePois.Insert(insertAt, new VisibleMapPOI { poi = poi, distanceSquared = distanceSquared });
                if (visiblePois.Count > maxLabels) visiblePois.RemoveAt(maxLabels);
            }

            placedPoiLabels.Clear();
            foreach (var visible in visiblePois)
            {
                Vector2 pos = WorldToMap(visible.poi.pos, mapRect, curCenter, currentZoom);
                float width = Mathf.Min(132f, mapRect.width - 12f);
                Rect labelRect = new Rect(
                    Mathf.Clamp(pos.x - width * 0.5f, mapRect.xMin + 6f, mapRect.xMax - width - 6f),
                    Mathf.Clamp(pos.y - 12f, mapRect.yMin + 6f, mapRect.yMax - 30f),
                    width,
                    24f);
                Rect paddedRect = new Rect(labelRect.x - 4f, labelRect.y - 2f, labelRect.width + 8f, labelRect.height + 4f);

                bool overlaps = false;
                foreach (var placed in placedPoiLabels)
                {
                    if (placed.Overlaps(paddedRect))
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps) continue;

                poiStyle.normal.textColor = visible.poi.color;
                GUI.Label(labelRect, visible.poi.label, poiStyle);
                placedPoiLabels.Add(paddedRect);
            }
        }

        List<Vector2> ClipPolygonToRect(List<Vector2> worldPoints, Rect rect, Vector2 center, float zoom)
        {
            clippedPolygonA.Clear();
            clippedPolygonB.Clear();
            for (int i = 0; i < worldPoints.Count; i++)
                clippedPolygonA.Add(WorldToMap(worldPoints[i], rect, center, zoom));

            List<Vector2> input = clippedPolygonA;
            List<Vector2> output = clippedPolygonB;
            for (int edge = 0; edge < 4 && input.Count > 0; edge++)
            {
                ClipPolygonEdge(input, output, rect, edge);
                List<Vector2> swap = input;
                input = output;
                output = swap;
            }
            return input;
        }

        static void ClipPolygonEdge(List<Vector2> input, List<Vector2> output, Rect rect, int edge)
        {
            output.Clear();
            Vector2 previous = input[input.Count - 1];
            bool previousInside = IsInsideMapRect(previous, rect, edge);
            for (int i = 0; i < input.Count; i++)
            {
                Vector2 current = input[i];
                bool currentInside = IsInsideMapRect(current, rect, edge);
                if (currentInside != previousInside)
                    output.Add(IntersectMapRectEdge(previous, current, rect, edge));
                if (currentInside)
                    output.Add(current);
                previous = current;
                previousInside = currentInside;
            }
        }

        static bool IsInsideMapRect(Vector2 point, Rect rect, int edge)
        {
            switch (edge)
            {
                case 0: return point.x >= rect.xMin;
                case 1: return point.x <= rect.xMax;
                case 2: return point.y >= rect.yMin;
                default: return point.y <= rect.yMax;
            }
        }

        static Vector2 IntersectMapRectEdge(Vector2 a, Vector2 b, Rect rect, int edge)
        {
            if (edge < 2)
            {
                float x = edge == 0 ? rect.xMin : rect.xMax;
                float t = (x - a.x) / (b.x - a.x);
                return new Vector2(x, Mathf.Lerp(a.y, b.y, t));
            }

            float y = edge == 2 ? rect.yMin : rect.yMax;
            float ratio = (y - a.y) / (b.y - a.y);
            return new Vector2(Mathf.Lerp(a.x, b.x, ratio), y);
        }

        static bool ClipLineToRect(ref Vector2 a, ref Vector2 b, Rect rect)
        {
            Vector2 delta = b - a;
            float enter = 0f;
            float exit = 1f;
            if (!ClipLineTest(-delta.x, a.x - rect.xMin, ref enter, ref exit)
                || !ClipLineTest(delta.x, rect.xMax - a.x, ref enter, ref exit)
                || !ClipLineTest(-delta.y, a.y - rect.yMin, ref enter, ref exit)
                || !ClipLineTest(delta.y, rect.yMax - a.y, ref enter, ref exit))
                return false;

            Vector2 start = a;
            a = start + delta * enter;
            b = start + delta * exit;
            return true;
        }

        static bool ClipLineTest(float p, float q, ref float enter, ref float exit)
        {
            if (Mathf.Approximately(p, 0f)) return q >= 0f;
            float ratio = q / p;
            if (p < 0f)
            {
                if (ratio > exit) return false;
                if (ratio > enter) enter = ratio;
            }
            else
            {
                if (ratio < enter) return false;
                if (ratio < exit) exit = ratio;
            }
            return true;
        }

        static Vector2 WorldToMap(Vector2 world, Rect mapRect, Vector2 center, float zoom)
        {
            float nx = (world.x - (center.x - zoom * 0.5f)) / zoom;
            float ny = (world.y - (center.y - zoom * 0.5f)) / zoom;
            return new Vector2(
                mapRect.x + nx * mapRect.width,
                mapRect.y + (1f - ny) * mapRect.height
            );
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
