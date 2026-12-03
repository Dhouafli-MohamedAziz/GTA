using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Tunisia.UI;
using Tunisia.Vehicles;
using Tunisia.World.Lighting;

public static class SetupGTAStreetViewExperience
{
    private const string BuntingDir = "Assets/Generated/StreetView/";

    [MenuItem("Tunisia/Setup GTA Street View Experience")]
    public static void ExecuteSetup()
    {
        if (!Directory.Exists(BuntingDir)) Directory.CreateDirectory(BuntingDir);

        // 1. Clean up old generated elements
        var oldProps = GameObject.Find("GTA_Street_Props");
        if (oldProps != null) Undo.DestroyObjectImmediate(oldProps);

        var oldDetails = GameObject.Find("StreetView_Authentic_Details");
        if (oldDetails != null) Undo.DestroyObjectImmediate(oldDetails);

        var oldPeds = GameObject.Find("Street_Pedestrians");
        if (oldPeds != null) Undo.DestroyObjectImmediate(oldPeds);

        // 2. Build World Props (Date Palms & Signals)
        GTAWorldPropsBuilder.BuildProps();

        // 3. Perfect Bourguiba Memorial:
        // Set rotation to (0, 180, 0) so the horse points WEST (-X) and wings extend North/South!
        var mem = GameObject.Find("BourguibaMemorial");
        if (mem != null)
        {
            mem.transform.position = new Vector3(-62f, 0.16f, 0f);
            mem.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Clean up dark crowd barrier slabs from plaza foundation so travertine marble wings are visible
            var plaza = mem.transform.Find("Plaza_Foundation");
            if (plaza != null)
            {
                for (int i = plaza.childCount - 1; i >= 0; i--)
                {
                    var ch = plaza.GetChild(i);
                    if (ch.name.StartsWith("CrowdBarrier"))
                    {
                        Undo.DestroyObjectImmediate(ch.gameObject);
                    }
                }
            }
            EditorUtility.SetDirty(mem);
        }

        // 4. Create Street View Specific Features (Tunisian Flag Lamp Post, Sky Bunting, Cafe, Pedestrians)
        BuildStreetViewDetails();

        // 5. Ensure GTA_Managers GameObject exists with GTA_HUD and GTAAtmosphere
        var managersObj = GameObject.Find("GTA_Managers");
        if (managersObj == null)
        {
            managersObj = new GameObject("GTA_Managers");
            Undo.RegisterCreatedObjectUndo(managersObj, "Create GTA_Managers");
        }

        if (managersObj.GetComponent<GTA_HUD>() == null)
        {
            managersObj.AddComponent<GTA_HUD>();
        }

        var atmo = managersObj.GetComponent<GTAAtmosphere>();
        if (atmo == null)
        {
            atmo = managersObj.AddComponent<GTAAtmosphere>();
        }
        atmo.sunAngle = new Vector3(28f, 250f, 0f); // Warm Mediterranean sun shining along the avenue
        atmo.sunColor = new Color(1.0f, 0.84f, 0.64f);
        atmo.sunIntensity = 2.4f;
        atmo.fogColor = new Color(0.85f, 0.79f, 0.74f);
        atmo.fogStart = 60f;
        atmo.fogEnd = 450f;
        atmo.ApplyAtmosphere();

        // 6. Ensure Player is positioned properly facing West down the avenue
        var player = GameObject.Find("Player");
        if (player != null)
        {
            player.transform.position = new Vector3(-46.0f, 1.25f, 0f);
            player.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
            EditorUtility.SetDirty(player);
        }

        // 7. Set Main Camera position for the authentic Street View perspective
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(-40.5f, 2.50f, 0.35f);
            cam.transform.rotation = Quaternion.Euler(0.5f, 270f, 0f);
            cam.fieldOfView = 64f;
            EditorUtility.SetDirty(cam);
        }

        // 8. Ensure Traffic Manager is active and has TunisTrafficSystem
        var trafficMgr = GameObject.Find("Traffic_Manager");
        if (trafficMgr == null)
        {
            trafficMgr = new GameObject("Traffic_Manager");
            trafficMgr.AddComponent<TunisTrafficSystem>();
            Undo.RegisterCreatedObjectUndo(trafficMgr, "Create Traffic_Manager");
        }
        else if (trafficMgr.GetComponent<TunisTrafficSystem>() == null)
        {
            trafficMgr.AddComponent<TunisTrafficSystem>();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("<color=green>[SetupGTAStreetViewExperience] Authentic Street View GTA scene configured!</color>");
    }

    private static void BuildStreetViewDetails()
    {
        var root = new GameObject("StreetView_Authentic_Details");
        Undo.RegisterCreatedObjectUndo(root, "Build StreetView Details");

        var flagRedMat = GetOrCreateMat("Flag_Red.mat", new Color(0.88f, 0.04f, 0.08f), 0.2f);
        var flagWhiteMat = GetOrCreateMat("Flag_White.mat", new Color(0.96f, 0.96f, 0.96f), 0.2f);
        var poleMat = GetOrCreateMat("LampPost_DarkMetal.mat", new Color(0.12f, 0.13f, 0.14f), 0.6f, 0.85f);
        var barrierMat = GetOrCreateMat("Pedestrian_GalvanizedBarrier.mat", new Color(0.75f, 0.77f, 0.80f), 0.7f, 0.9f);
        var awningMat = GetOrCreateMat("Cafe_GreenAwning.mat", new Color(0.14f, 0.42f, 0.20f), 0.2f);
        var billboardMat = GetOrCreateMat("GoSport_Billboard.mat", new Color(0.85f, 0.10f, 0.12f), 0.3f);
        var billboardTextMat = GetOrCreateMat("Billboard_Text.mat", new Color(0.98f, 0.98f, 0.98f), 0.4f);

        // --- 1. Iconic Tall Lamppost with hanging Tunisian National Flag (seen prominently on right in photo) ---
        var flagPoleObj = new GameObject("TunisianFlag_StreetLampPost_Right");
        flagPoleObj.transform.SetParent(root.transform, false);
        flagPoleObj.transform.position = new Vector3(-45.5f, 0.08f, 5.2f);

        // Tall steel pole
        Prim(PrimitiveType.Cylinder, flagPoleObj.transform, "Pole",
            new Vector3(0f, 4.5f, 0f), new Vector3(0.12f, 4.5f, 0.12f), poleMat);

        // Horizontal outrigger arm for flag at Y = 5.8m
        Prim(PrimitiveType.Cylinder, flagPoleObj.transform, "Outrigger_Arm",
            new Vector3(0f, 5.8f, -0.60f), new Vector3(0.035f, 0.60f, 0.035f), poleMat, Quaternion.Euler(90f, 0f, 0f));

        // Two-sided visible Tunisian national flag hanging down into view
        var flagBox = Prim(PrimitiveType.Cube, flagPoleObj.transform, "NationalFlag_Body",
            new Vector3(0f, 4.5f, -0.60f), new Vector3(0.04f, 2.5f, 1.15f), flagRedMat);

        // White circle on front and back
        Prim(PrimitiveType.Cylinder, flagPoleObj.transform, "WhiteCrest_Front",
            new Vector3(0.025f, 4.7f, -0.60f), new Vector3(0.50f, 0.01f, 0.50f), flagWhiteMat, Quaternion.Euler(0f, 0f, 90f));
        Prim(PrimitiveType.Cylinder, flagPoleObj.transform, "WhiteCrest_Back",
            new Vector3(-0.025f, 4.7f, -0.60f), new Vector3(0.50f, 0.01f, 0.50f), flagWhiteMat, Quaternion.Euler(0f, 0f, 90f));

        // Red crescent & star accent inside white crest
        Prim(PrimitiveType.Cylinder, flagPoleObj.transform, "RedCrescent_Front",
            new Vector3(0.035f, 4.7f, -0.60f), new Vector3(0.28f, 0.01f, 0.28f), flagRedMat, Quaternion.Euler(0f, 0f, 90f));
        Prim(PrimitiveType.Cylinder, flagPoleObj.transform, "RedCrescent_Back",
            new Vector3(-0.035f, 4.7f, -0.60f), new Vector3(0.28f, 0.01f, 0.28f), flagRedMat, Quaternion.Euler(0f, 0f, 90f));

        // --- 2. Overhead Criss-Crossing Tunisian Bunting (matching the festive pennants in the sky) ---
        var buntingRoot = new GameObject("Sky_Bunting_CrissCross");
        buntingRoot.transform.SetParent(root.transform, false);

        for (int b = 0; b < 10; b++)
        {
            float xCenter = -44f - (b * 18f);
            float x1 = xCenter + 3f;
            float x2 = xCenter - 5f;
            float z1 = -18f;
            float z2 = 18f;

            Vector3 startPt = new Vector3(x1, 10.8f, z1);
            Vector3 endPt = new Vector3(x2, 10.8f, z2);
            Vector3 midPt = (startPt + endPt) * 0.5f + Vector3.down * 1.1f;

            int pennantCount = 14;
            for (int p = 0; p <= pennantCount; p++)
            {
                float t = p / (float)pennantCount;
                Vector3 pos = Vector3.Lerp(Vector3.Lerp(startPt, midPt, t), Vector3.Lerp(midPt, endPt, t), t);

                // Thin 3D box so visible from both front and back
                Prim(PrimitiveType.Cube, buntingRoot.transform, $"Pennant_{b}_{p}",
                    pos, new Vector3(0.03f, 0.45f, 0.55f), flagRedMat);
            }
        }

        // --- 3. Light Galvanized Pedestrian Crowd Barriers (matching foreground of photo) ---
        var barriersRoot = new GameObject("Pedestrian_Barriers");
        barriersRoot.transform.SetParent(root.transform, false);

        float[] barrierPositionsZ = new float[] { -4.2f, -2.4f, 2.4f, 4.2f };
        foreach (float bz in barrierPositionsZ)
        {
            var bar = new GameObject("CrowdBarrier");
            bar.transform.SetParent(barriersRoot.transform, false);
            bar.transform.position = new Vector3(-45.2f, 0.08f, bz);
            bar.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // Thin round tubular steel rails
            Prim(PrimitiveType.Cylinder, bar.transform, "TopRail",
                new Vector3(0f, 0.85f, 0f), new Vector3(0.03f, 0.85f, 0.03f), barrierMat, Quaternion.Euler(0f, 0f, 90f));
            Prim(PrimitiveType.Cylinder, bar.transform, "BottomRail",
                new Vector3(0f, 0.12f, 0f), new Vector3(0.025f, 0.85f, 0.025f), barrierMat, Quaternion.Euler(0f, 0f, 90f));
            Prim(PrimitiveType.Cylinder, bar.transform, "Leg_L",
                new Vector3(-0.85f, 0.45f, 0f), new Vector3(0.03f, 0.45f, 0.03f), barrierMat);
            Prim(PrimitiveType.Cylinder, bar.transform, "Leg_R",
                new Vector3(0.85f, 0.45f, 0f), new Vector3(0.03f, 0.45f, 0.03f), barrierMat);

            // Vertical spokes
            for (int v = -3; v <= 3; v++)
            {
                Prim(PrimitiveType.Cylinder, bar.transform, $"Spoke_{v}",
                    new Vector3(v * 0.22f, 0.48f, 0f), new Vector3(0.015f, 0.34f, 0.015f), barrierMat);
            }
        }

        // --- 4. Right Side White Colonial Buildings with French Balconies & GO SPORT Billboard ---
        var colonialBuildings = new GameObject("Colonial_Street_Facade_Right");
        colonialBuildings.transform.SetParent(root.transform, false);
        colonialBuildings.transform.position = new Vector3(-70f, 0f, 22.5f);

        var facadeMat = GetOrCreateMat("Colonial_WhitePlaster.mat", new Color(0.92f, 0.91f, 0.88f), 0.2f);
        var shutterMat = GetOrCreateMat("Colonial_BlueShutters.mat", new Color(0.18f, 0.35f, 0.55f), 0.3f);
        var glassMat = GetOrCreateMat("Colonial_WindowGlass.mat", new Color(0.15f, 0.20f, 0.25f), 0.9f, 0.5f);

        Prim(PrimitiveType.Cube, colonialBuildings.transform, "Colonial_Building_Block",
            new Vector3(0f, 9.5f, 0f), new Vector3(45f, 19f, 12f), facadeMat);

        for (int floor = 1; floor <= 4; floor++)
        {
            float floorY = floor * 4.2f;
            for (int w = -3; w <= 3; w++)
            {
                float winX = w * 5.5f;

                Prim(PrimitiveType.Cube, colonialBuildings.transform, $"Window_{floor}_{w}",
                    new Vector3(winX, floorY, -6.05f), new Vector3(1.6f, 2.4f, 0.1f), glassMat);

                Prim(PrimitiveType.Cube, colonialBuildings.transform, $"Shutter_L_{floor}_{w}",
                    new Vector3(winX - 1.1f, floorY, -6.08f), new Vector3(0.55f, 2.4f, 0.08f), shutterMat);
                Prim(PrimitiveType.Cube, colonialBuildings.transform, $"Shutter_R_{floor}_{w}",
                    new Vector3(winX + 1.1f, floorY, -6.08f), new Vector3(0.55f, 2.4f, 0.08f), shutterMat);

                if (floor == 2 || floor == 4)
                {
                    Prim(PrimitiveType.Cube, colonialBuildings.transform, $"Balcony_{floor}_{w}",
                        new Vector3(winX, floorY - 0.9f, -6.6f), new Vector3(2.6f, 0.85f, 0.95f), poleMat);
                }
            }
        }

        for (int a = -2; a <= 2; a++)
        {
            Prim(PrimitiveType.Cube, colonialBuildings.transform, $"Shop_Awning_{a}",
                new Vector3(a * 7.5f, 3.2f, -6.9f), new Vector3(5.5f, 0.35f, 1.8f), awningMat, Quaternion.Euler(18f, 0f, 0f));
        }

        var billboardObj = new GameObject("Rooftop_Billboard_GoSport");
        billboardObj.transform.SetParent(colonialBuildings.transform, false);
        billboardObj.transform.localPosition = new Vector3(-8f, 20.8f, -4.5f);

        Prim(PrimitiveType.Cube, billboardObj.transform, "SignBoard",
            new Vector3(0f, 0f, 0f), new Vector3(8.5f, 3.2f, 0.4f), billboardMat);
        Prim(PrimitiveType.Cube, billboardObj.transform, "Lettering",
            new Vector3(0f, 0f, -0.22f), new Vector3(7.2f, 1.6f, 0.08f), billboardTextMat);

        // --- 5. Street Pedestrians Walking on Promenade (matching street life in photo) ---
        var pedsRoot = new GameObject("Street_Pedestrians");
        Undo.RegisterCreatedObjectUndo(pedsRoot, "Create Pedestrians");

        var pedSkinMat = GetOrCreateMat("Ped_Skin.mat", new Color(0.85f, 0.68f, 0.54f), 0.3f);
        var pedBlueMat = GetOrCreateMat("Ped_BlueShirt.mat", new Color(0.12f, 0.42f, 0.82f), 0.3f);
        var pedJeansMat = GetOrCreateMat("Ped_Jeans.mat", new Color(0.18f, 0.25f, 0.40f), 0.2f);
        var pedStripeMat = GetOrCreateMat("Ped_StripeShirt.mat", new Color(0.88f, 0.90f, 0.92f), 0.3f);
        var pedHatMat = GetOrCreateMat("Ped_Hat.mat", new Color(0.20f, 0.70f, 0.65f), 0.3f);

        // Pedestrian 1: Young man in blue shirt & jeans (as seen walking away in photo)
        SpawnPedestrian(pedsRoot.transform, new Vector3(-51.5f, 0.16f, 0.5f), pedSkinMat, pedBlueMat, pedJeansMat);

        // Pedestrian 2: Young man in striped tank top & hat (as seen walking away in photo)
        var p2 = SpawnPedestrian(pedsRoot.transform, new Vector3(-50.5f, 0.16f, -0.9f), pedSkinMat, pedStripeMat, pedJeansMat);
        Prim(PrimitiveType.Cylinder, p2.transform, "Hat",
            new Vector3(0f, 1.78f, 0f), new Vector3(0.28f, 0.06f, 0.28f), pedHatMat);

        // Pedestrian 3 & 4: People strolling further down the promenade
        SpawnPedestrian(pedsRoot.transform, new Vector3(-68.0f, 0.16f, -1.8f), pedSkinMat, pedHatMat, pedJeansMat);
        SpawnPedestrian(pedsRoot.transform, new Vector3(-74.0f, 0.16f, 2.2f), pedSkinMat, pedBlueMat, pedJeansMat);
    }

    private static GameObject SpawnPedestrian(Transform parent, Vector3 pos, Material skinMat, Material shirtMat, Material pantsMat)
    {
        var ped = new GameObject("Pedestrian");
        ped.transform.SetParent(parent, false);
        ped.transform.position = pos;
        ped.transform.rotation = Quaternion.Euler(0f, 270f, 0f); // Facing West down the avenue

        // Legs (Pants)
        Prim(PrimitiveType.Cylinder, ped.transform, "Leg_L",
            new Vector3(0.12f, 0.45f, 0f), new Vector3(0.12f, 0.45f, 0.12f), pantsMat);
        Prim(PrimitiveType.Cylinder, ped.transform, "Leg_R",
            new Vector3(-0.12f, 0.45f, 0f), new Vector3(0.12f, 0.45f, 0.12f), pantsMat);

        // Torso (Shirt)
        Prim(PrimitiveType.Cube, ped.transform, "Torso",
            new Vector3(0f, 1.18f, 0f), new Vector3(0.38f, 0.55f, 0.22f), shirtMat);

        // Head
        Prim(PrimitiveType.Sphere, ped.transform, "Head",
            new Vector3(0f, 1.62f, 0f), new Vector3(0.24f, 0.28f, 0.24f), skinMat);

        // Arms
        Prim(PrimitiveType.Cylinder, ped.transform, "Arm_L",
            new Vector3(0.24f, 1.15f, 0f), new Vector3(0.08f, 0.35f, 0.08f), skinMat);
        Prim(PrimitiveType.Cylinder, ped.transform, "Arm_R",
            new Vector3(-0.24f, 1.15f, 0f), new Vector3(0.08f, 0.35f, 0.08f), skinMat);

        return ped;
    }

    private static GameObject Prim(PrimitiveType type, Transform parent, string name,
                                    Vector3 localPos, Vector3 localScale, Material mat,
                                    Quaternion? localRot = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (localRot.HasValue) go.transform.localRotation = localRot.Value;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;

        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return go;
    }

    private static Material GetOrCreateMat(string fileName, Color color, float smoothness, float metallic = 0f)
    {
        string path = BuntingDir + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = fileName };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
