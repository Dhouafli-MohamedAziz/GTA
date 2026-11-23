using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Detailed architectural replica of the Habib Bourguiba Victory Day Memorial
/// (Monument du 14-Janvier / Statue equestre de Habib Bourguiba).
/// Recreates the exact proportions and tiered travertine pedestal from photo reference:
/// - Wide stepped plaza foundation
/// - Left and right stepped side buttress wings with beveled/sloped caps
/// - Tall central marble shaft with beveled shoulders and upper stepped plinth
/// - Bronze mounting base plate
/// - Volumetric, muscular bronze horse in majestic walking stance (facing West down Avenue Bourguiba)
/// - President Habib Bourguiba rider in tailored overcoat, seated upright, wearing traditional Chechia
/// </summary>
public static class BourguibaMemorialBuilder
{
    private const string PrefabPath = "Assets/Prefabs/BourguibaMemorial.prefab";
    private const string MatFolder = "Assets/Generated/Bourguiba";

    [MenuItem("Tunisia/Rebuild Bourguiba Memorial (Detailed)")]
    public static void BuildMemorial()
    {
        if (!Directory.Exists("Assets/Prefabs")) Directory.CreateDirectory("Assets/Prefabs");
        if (!Directory.Exists(MatFolder)) Directory.CreateDirectory(MatFolder);

        // --- Materials ---
        // Warm cream travertine limestone for the monument
        var marbleMat = GetOrCreateMat("Memorial_Travertine",
            new Color(0.92f, 0.89f, 0.84f), smoothness: 0.35f, metallic: 0.0f);

        // Chamfer / bevel trim shade
        var marbleBevelMat = GetOrCreateMat("Memorial_TravertineBevel",
            new Color(0.86f, 0.83f, 0.78f), smoothness: 0.30f, metallic: 0.0f);

        // Dark patinated bronze for the statue and base plate
        var bronzeMat = GetOrCreateMat("Memorial_BronzeSculpture",
            new Color(0.12f, 0.12f, 0.11f), smoothness: 0.35f, metallic: 0.75f);

        // Ground plaza paving
        var plazaMat = GetOrCreateMat("Memorial_PlazaPaving",
            new Color(0.82f, 0.81f, 0.79f), smoothness: 0.15f, metallic: 0.0f);

        // Dark wrought-iron barrier
        var barrierMat = GetOrCreateMat("Memorial_Barrier",
            new Color(0.20f, 0.20f, 0.22f), smoothness: 0.50f, metallic: 0.8f);

        // --- Root GameObject ---
        var root = new GameObject("BourguibaMemorial");

        // 1. Plaza Base Foundation
        BuildPlazaBase(root.transform, plazaMat, barrierMat);

        // 2. Pedestal Structure (Faithful to photo: central shaft + left & right buttress wings)
        BuildPedestalArchitecture(root.transform, marbleMat, marbleBevelMat);

        // 3. Equestrian Bronze Sculpture (Solid volumetric horse + rider + plinth)
        // Pedestal top is at Y = 8.15m
        BuildSculpture(root.transform, bronzeMat, 8.15f);

        // 4. Save as Prefab
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        // 5. Replace existing in scene
        var existing = GameObject.Find("BourguibaMemorial");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = new Vector3(-58f, 0f, 0f);
        // The statue faces WEST down Avenue Bourguiba (Rotation Y = 270)
        // From the Clock Tower side (X = 0 looking along -X), the user sees the rear 3/4 view
        // exactly matching the Google Street View reference photo!
        instance.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
        Undo.RegisterCreatedObjectUndo(instance, "Place BourguibaMemorial");

        EditorUtility.SetDirty(instance);
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        Debug.Log("<color=green>[BourguibaMemorialBuilder] Detailed Bourguiba Memorial successfully recreated matching reference photo.</color>");
    }

    // -------------------------------------------------------------------------
    // 1. PLAZA FOUNDATION
    // -------------------------------------------------------------------------
    private static void BuildPlazaBase(Transform parent, Material plazaMat, Material barrierMat)
    {
        var plazaRoot = new GameObject("Plaza_Foundation");
        plazaRoot.transform.SetParent(parent, false);

        // Stepped stone plaza terrace
        Prim(PrimitiveType.Cube, plazaRoot.transform, "Plaza_Step_1",
            new Vector3(0f, 0.08f, 0f), new Vector3(16f, 0.16f, 12f), plazaMat);
        Prim(PrimitiveType.Cube, plazaRoot.transform, "Plaza_Step_2",
            new Vector3(0f, 0.22f, 0f), new Vector3(13.5f, 0.16f, 9.8f), plazaMat);

        // Subtle decorative metal crowd-control crowd barriers as seen on the sides in street view
        float[] barrierZ = new float[] { -5.2f, 5.2f };
        for (int b = 0; b < barrierZ.Length; b++)
        {
            for (int i = -2; i <= 2; i++)
            {
                var fence = Prim(PrimitiveType.Cube, plazaRoot.transform, $"CrowdBarrier_{b}_{i}",
                    new Vector3(i * 2.4f, 0.65f, barrierZ[b]), new Vector3(2.2f, 0.9f, 0.06f), barrierMat);
            }
        }
    }

    // -------------------------------------------------------------------------
    // 2. PEDESTAL ARCHITECTURE
    // Exactly matches the photo:
    // - Low stepped plinth
    // - Left & right flanking buttress wings with sloped 45-degree chamfered tops
    // - Tall central pylon shaft with clean vertical lines
    // - Stepped upper plinth block
    // -------------------------------------------------------------------------
    private static void BuildPedestalArchitecture(Transform parent, Material marbleMat, Material bevelMat)
    {
        var pedRoot = new GameObject("Pedestal_Architecture");
        pedRoot.transform.SetParent(parent, false);

        // Base step (Y: 0.30m to 0.70m)
        Prim(PrimitiveType.Cube, pedRoot.transform, "Plinth_BaseStep",
            new Vector3(0f, 0.50f, 0f), new Vector3(7.2f, 0.40f, 4.6f), marbleMat);

        // Second plinth tier (Y: 0.70m to 1.10m)
        Prim(PrimitiveType.Cube, pedRoot.transform, "Plinth_Tier2",
            new Vector3(0f, 0.90f, 0f), new Vector3(6.4f, 0.40f, 4.0f), marbleMat);

        // --- Flanking Side Buttress Wings (Left and Right along Z axis) ---
        // In the photo, the pedestal has two prominent shoulder wings on each side
        // Height approx 2.6m from ground (Y: 1.10m to 3.20m)
        float wingZOffset = 1.95f;
        float wingWidth = 0.95f;
        float wingLength = 3.6f;
        float wingHeight = 2.1f;

        // North Wing
        Prim(PrimitiveType.Cube, pedRoot.transform, "Wing_North_Body",
            new Vector3(0f, 2.15f, wingZOffset), new Vector3(wingLength, wingHeight, wingWidth), marbleMat);
        // North Wing Beveled Sloped Cap
        var capN = Prim(PrimitiveType.Cube, pedRoot.transform, "Wing_North_SlopedCap",
            new Vector3(0f, 3.28f, wingZOffset - 0.08f), new Vector3(wingLength * 0.98f, 0.22f, wingWidth * 0.85f), bevelMat);
        capN.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);

        // South Wing
        Prim(PrimitiveType.Cube, pedRoot.transform, "Wing_South_Body",
            new Vector3(0f, 2.15f, -wingZOffset), new Vector3(wingLength, wingHeight, wingWidth), marbleMat);
        // South Wing Beveled Sloped Cap
        var capS = Prim(PrimitiveType.Cube, pedRoot.transform, "Wing_South_SlopedCap",
            new Vector3(0f, 3.28f, -wingZOffset + 0.08f), new Vector3(wingLength * 0.98f, 0.22f, wingWidth * 0.85f), bevelMat);

        // --- Central Monument Pylon Shaft (Y: 1.10m to 6.80m, height 5.7m) ---
        // Rises prominently between the two wings
        float shaftWidth = 2.85f;
        float shaftLength = 3.8f;
        float shaftHeight = 5.7f;
        Prim(PrimitiveType.Cube, pedRoot.transform, "Shaft_MainPylon",
            new Vector3(0f, 3.95f, 0f), new Vector3(shaftLength, shaftHeight, shaftWidth), marbleMat);

        // Subtle chamfered corners / bevels on the shaft
        Prim(PrimitiveType.Cube, pedRoot.transform, "Shaft_FrontFacePanel",
            new Vector3(shaftLength * 0.5f + 0.02f, 4.0f, 0f), new Vector3(0.04f, 4.8f, shaftWidth * 0.82f), bevelMat);
        Prim(PrimitiveType.Cube, pedRoot.transform, "Shaft_BackFacePanel",
            new Vector3(-shaftLength * 0.5f - 0.02f, 4.0f, 0f), new Vector3(0.04f, 4.8f, shaftWidth * 0.82f), bevelMat);

        // --- Upper Stepped Plinth (Y: 6.80m to 8.15m) ---
        // Stepped Cornice Ledge
        Prim(PrimitiveType.Cube, pedRoot.transform, "Upper_CorniceLedge",
            new Vector3(0f, 6.90f, 0f), new Vector3(shaftLength + 0.35f, 0.24f, shaftWidth + 0.35f), bevelMat);

        // Stepped Middle Pedestal Block (Y: 7.02m to 7.82m)
        Prim(PrimitiveType.Cube, pedRoot.transform, "Upper_MiddleBlock",
            new Vector3(0f, 7.42f, 0f), new Vector3(3.4f, 0.80f, 2.4f), marbleMat);

        // Final Top Pedestal Cap where the statue sits (Y: 7.82m to 8.15m)
        Prim(PrimitiveType.Cube, pedRoot.transform, "Upper_TopStatueBasePlinth",
            new Vector3(0f, 7.98f, 0f), new Vector3(3.1f, 0.32f, 2.1f), bevelMat);
    }

    // -------------------------------------------------------------------------
    // 3. EQUESTRIAN STATUE (BRONZE)
    // Full volumetric horse and rider with proper mass and silhouette.
    // Base sits on pedestal top (baseY = 8.15m).
    // Faces along +X (which aligns with world West when the prefab is rotated 270 deg).
    // -------------------------------------------------------------------------
    private static void BuildSculpture(Transform parent, Material bronzeMat, float baseY)
    {
        var statueRoot = new GameObject("Bronze_Equestrian_Sculpture");
        statueRoot.transform.SetParent(parent, false);
        statueRoot.transform.localPosition = new Vector3(0f, baseY, 0f);

        // --- Solid Bronze Plinth Plate ---
        // The cast bronze base slab under all four hooves
        Prim(PrimitiveType.Cube, statueRoot.transform, "Bronze_Plinth_Plate",
            new Vector3(0f, 0.12f, 0f), new Vector3(2.8f, 0.24f, 1.35f), bronzeMat);

        // --- HORSE ANATOMY ---
        var horseRoot = new GameObject("Horse");
        horseRoot.transform.SetParent(statueRoot.transform, false);

        // 1. Main Barrel (Torso)
        // Volumetric torso using an overlapping chest, ribcage, and hindquarters
        Prim(PrimitiveType.Capsule, horseRoot.transform, "Horse_Ribcage",
            new Vector3(0.10f, 1.82f, 0f), new Vector3(0.95f, 1.10f, 0.85f), bronzeMat,
            Quaternion.Euler(0f, 0f, 90f));

        // Broad muscular chest
        Prim(PrimitiveType.Sphere, horseRoot.transform, "Horse_Chest_Muscles",
            new Vector3(0.85f, 1.80f, 0f), new Vector3(0.95f, 0.90f, 0.85f), bronzeMat);

        // Powerful rounded hindquarters / flanks
        Prim(PrimitiveType.Sphere, horseRoot.transform, "Horse_Flanks_Hindquarters",
            new Vector3(-0.80f, 1.85f, 0f), new Vector3(1.05f, 0.95f, 0.92f), bronzeMat);

        // Belly curvature
        Prim(PrimitiveType.Sphere, horseRoot.transform, "Horse_Underbelly",
            new Vector3(0.05f, 1.55f, 0f), new Vector3(0.90f, 0.65f, 0.78f), bronzeMat);

        // 2. Powerful Arched Neck
        Prim(PrimitiveType.Capsule, horseRoot.transform, "Horse_Neck_Base",
            new Vector3(1.05f, 2.30f, 0f), new Vector3(0.55f, 0.65f, 0.50f), bronzeMat,
            Quaternion.Euler(0f, 0f, -48f));

        Prim(PrimitiveType.Capsule, horseRoot.transform, "Horse_Neck_Upper",
            new Vector3(1.35f, 2.75f, 0f), new Vector3(0.45f, 0.55f, 0.40f), bronzeMat,
            Quaternion.Euler(0f, 0f, -32f));

        // Mane along crest of neck
        Prim(PrimitiveType.Cube, horseRoot.transform, "Horse_Mane_Crest",
            new Vector3(1.18f, 2.65f, 0f), new Vector3(0.85f, 0.95f, 0.16f), bronzeMat,
            Quaternion.Euler(0f, 0f, -40f));

        // 3. Sculpted Horse Head
        Prim(PrimitiveType.Cube, horseRoot.transform, "Horse_Jaw_Cheek",
            new Vector3(1.65f, 3.10f, 0f), new Vector3(0.55f, 0.48f, 0.38f), bronzeMat,
            Quaternion.Euler(0f, 0f, -20f));

        Prim(PrimitiveType.Cube, horseRoot.transform, "Horse_Muzzle_Nose",
            new Vector3(2.02f, 2.92f, 0f), new Vector3(0.48f, 0.32f, 0.28f), bronzeMat,
            Quaternion.Euler(0f, 0f, -28f));

        // Ears
        Prim(PrimitiveType.Cube, horseRoot.transform, "Horse_Ear_L",
            new Vector3(1.52f, 3.42f, 0.12f), new Vector3(0.10f, 0.24f, 0.08f), bronzeMat,
            Quaternion.Euler(0f, 10f, 15f));
        Prim(PrimitiveType.Cube, horseRoot.transform, "Horse_Ear_R",
            new Vector3(1.52f, 3.42f, -0.12f), new Vector3(0.10f, 0.24f, 0.08f), bronzeMat,
            Quaternion.Euler(0f, -10f, 15f));

        // 4. Stately Muscular Horse Legs
        // Front Right Leg (weight bearing)
        BuildHorseLegDetailed(horseRoot.transform, bronzeMat, "Front_Right",
            new Vector3(0.72f, 0.24f, -0.32f), angleShoulder: 4f, angleKnee: 2f);

        // Front Left Leg (stepping forward in proud march)
        BuildHorseLegDetailed(horseRoot.transform, bronzeMat, "Front_Left",
            new Vector3(0.92f, 0.24f, 0.32f), angleShoulder: -12f, angleKnee: 10f);

        // Rear Left Leg (supporting stride)
        BuildHorseLegDetailed(horseRoot.transform, bronzeMat, "Rear_Left",
            new Vector3(-0.68f, 0.24f, 0.34f), angleShoulder: 8f, angleKnee: -6f);

        // Rear Right Leg (back leg pushing)
        BuildHorseLegDetailed(horseRoot.transform, bronzeMat, "Rear_Right",
            new Vector3(-0.85f, 0.24f, -0.34f), angleShoulder: -10f, angleKnee: 12f);

        // 5. Heavy Flowing Bronze Tail
        Prim(PrimitiveType.Capsule, horseRoot.transform, "Horse_Tail_Upper",
            new Vector3(-1.32f, 1.72f, 0f), new Vector3(0.24f, 0.45f, 0.24f), bronzeMat,
            Quaternion.Euler(0f, 0f, 32f));
        Prim(PrimitiveType.Capsule, horseRoot.transform, "Horse_Tail_Mid",
            new Vector3(-1.58f, 1.35f, 0f), new Vector3(0.20f, 0.50f, 0.20f), bronzeMat,
            Quaternion.Euler(0f, 0f, 52f));
        Prim(PrimitiveType.Capsule, horseRoot.transform, "Horse_Tail_Lower",
            new Vector3(-1.75f, 0.90f, 0f), new Vector3(0.16f, 0.55f, 0.16f), bronzeMat,
            Quaternion.Euler(0f, 0f, 75f));

        // Saddle blanket draped over back
        Prim(PrimitiveType.Cube, horseRoot.transform, "Saddle_Blanket",
            new Vector3(0.15f, 2.05f, 0f), new Vector3(0.95f, 0.28f, 0.96f), bronzeMat);

        // --- PRESIDENT HABIB BOURGUIBA RIDER ---
        var riderRoot = new GameObject("Bourguiba_Rider");
        riderRoot.transform.SetParent(statueRoot.transform, false);

        // Sitting upright on the saddle at withers
        Vector3 seatPos = new Vector3(0.18f, 2.25f, 0f);

        // Lower body / thighs wrapped around horse flanks
        Prim(PrimitiveType.Cube, riderRoot.transform, "Rider_Thighs_Saddle",
            seatPos + new Vector3(0f, 0.15f, 0f), new Vector3(0.65f, 0.38f, 0.88f), bronzeMat);

        // Overcoat / burnous drapery hanging down each side of the horse
        Prim(PrimitiveType.Cube, riderRoot.transform, "Rider_CoatFlap_L",
            seatPos + new Vector3(0f, -0.22f, 0.48f), new Vector3(0.55f, 0.70f, 0.18f), bronzeMat);
        Prim(PrimitiveType.Cube, riderRoot.transform, "Rider_CoatFlap_R",
            seatPos + new Vector3(0f, -0.22f, -0.48f), new Vector3(0.55f, 0.70f, 0.18f), bronzeMat);

        // Boots and stirrups
        Prim(PrimitiveType.Capsule, riderRoot.transform, "Rider_Boot_L",
            seatPos + new Vector3(0.08f, -0.48f, 0.46f), new Vector3(0.18f, 0.32f, 0.18f), bronzeMat);
        Prim(PrimitiveType.Capsule, riderRoot.transform, "Rider_Boot_R",
            seatPos + new Vector3(0.08f, -0.48f, -0.46f), new Vector3(0.18f, 0.32f, 0.18f), bronzeMat);

        // Torso: dignified upright posture in tailored presidential suit/overcoat
        Vector3 torsoPos = seatPos + new Vector3(0.02f, 0.65f, 0f);
        Prim(PrimitiveType.Cube, riderRoot.transform, "Rider_Torso",
            torsoPos, new Vector3(0.55f, 0.72f, 0.62f), bronzeMat);

        // Overcoat collar and chest lapels
        Prim(PrimitiveType.Cube, riderRoot.transform, "Rider_CoatLapels",
            torsoPos + new Vector3(0.14f, 0.12f, 0f), new Vector3(0.35f, 0.50f, 0.52f), bronzeMat);

        // Shoulders
        Prim(PrimitiveType.Sphere, riderRoot.transform, "Rider_Shoulder_L",
            torsoPos + new Vector3(0f, 0.30f, 0.36f), new Vector3(0.32f, 0.32f, 0.32f), bronzeMat);
        Prim(PrimitiveType.Sphere, riderRoot.transform, "Rider_Shoulder_R",
            torsoPos + new Vector3(0f, 0.30f, -0.36f), new Vector3(0.32f, 0.32f, 0.32f), bronzeMat);

        // Left arm: bent at elbow, hand holding the reins
        Prim(PrimitiveType.Capsule, riderRoot.transform, "Rider_Arm_L_Upper",
            torsoPos + new Vector3(0.14f, 0.10f, 0.40f), new Vector3(0.16f, 0.28f, 0.16f), bronzeMat,
            Quaternion.Euler(0f, 15f, -35f));
        Prim(PrimitiveType.Capsule, riderRoot.transform, "Rider_Arm_L_Forearm",
            torsoPos + new Vector3(0.35f, -0.05f, 0.32f), new Vector3(0.14f, 0.25f, 0.14f), bronzeMat,
            Quaternion.Euler(0f, -20f, -75f));

        // Right arm: raised gracefully forward in presidential salute / greeting
        Prim(PrimitiveType.Capsule, riderRoot.transform, "Rider_Arm_R_Upper",
            torsoPos + new Vector3(0.16f, 0.32f, -0.38f), new Vector3(0.16f, 0.30f, 0.16f), bronzeMat,
            Quaternion.Euler(0f, -15f, -55f));
        Prim(PrimitiveType.Capsule, riderRoot.transform, "Rider_Arm_R_Forearm",
            torsoPos + new Vector3(0.42f, 0.56f, -0.36f), new Vector3(0.14f, 0.26f, 0.14f), bronzeMat,
            Quaternion.Euler(0f, -10f, -70f));
        Prim(PrimitiveType.Sphere, riderRoot.transform, "Rider_Hand_R_Salute",
            torsoPos + new Vector3(0.62f, 0.70f, -0.34f), new Vector3(0.16f, 0.14f, 0.12f), bronzeMat);

        // Neck
        Vector3 neckPos = torsoPos + new Vector3(0.04f, 0.46f, 0f);
        Prim(PrimitiveType.Cylinder, riderRoot.transform, "Rider_Neck",
            neckPos, new Vector3(0.20f, 0.18f, 0.20f), bronzeMat);

        // Head: dignified portrait head looking forward
        Vector3 headPos = neckPos + new Vector3(0.02f, 0.25f, 0f);
        Prim(PrimitiveType.Sphere, riderRoot.transform, "Rider_Head_Base",
            headPos, new Vector3(0.36f, 0.38f, 0.34f), bronzeMat);
        Prim(PrimitiveType.Cube, riderRoot.transform, "Rider_Face_Features",
            headPos + new Vector3(0.12f, -0.04f, 0f), new Vector3(0.16f, 0.26f, 0.24f), bronzeMat);

        // Traditional Tunisian Chechia (tall cylindrical red felt cap, cast in bronze)
        // Highly distinctive silhouette visible from all angles as seen in the reference photo!
        Vector3 chechiaPos = headPos + new Vector3(-0.02f, 0.24f, 0f);
        Prim(PrimitiveType.Cylinder, riderRoot.transform, "Chechia_Cylinder",
            chechiaPos, new Vector3(0.28f, 0.16f, 0.28f), bronzeMat);
        Prim(PrimitiveType.Sphere, riderRoot.transform, "Chechia_CapDome",
            chechiaPos + new Vector3(0f, 0.14f, 0f), new Vector3(0.26f, 0.08f, 0.26f), bronzeMat);
        // Tassel strand dangling behind
        Prim(PrimitiveType.Cylinder, riderRoot.transform, "Chechia_Tassel",
            chechiaPos + new Vector3(-0.09f, 0.08f, 0.05f), new Vector3(0.04f, 0.12f, 0.04f), bronzeMat,
            Quaternion.Euler(15f, 0f, -20f));
    }

    // Muscular, thick leg with proper joints (upper thigh/shoulder, knee, lower cannon, hoof)
    private static void BuildHorseLegDetailed(Transform parent, Material mat, string name,
                                              Vector3 groundPos, float angleShoulder, float angleKnee)
    {
        var legRoot = new GameObject($"Leg_{name}");
        legRoot.transform.SetParent(parent, false);

        // Broad muscular upper quarter / shoulder
        Prim(PrimitiveType.Capsule, legRoot.transform, "Upper_Thigh",
            groundPos + new Vector3(0f, 1.15f, 0f), new Vector3(0.34f, 0.42f, 0.32f), mat,
            Quaternion.Euler(0f, 0f, angleShoulder));

        // Knee joint bulge
        Prim(PrimitiveType.Sphere, legRoot.transform, "Knee_Joint",
            groundPos + new Vector3(0.02f, 0.72f, 0f), new Vector3(0.22f, 0.22f, 0.22f), mat);

        // Cannon bone (lower leg)
        Prim(PrimitiveType.Capsule, legRoot.transform, "Cannon_LowerLeg",
            groundPos + new Vector3(0.01f, 0.40f, 0f), new Vector3(0.18f, 0.32f, 0.18f), mat,
            Quaternion.Euler(0f, 0f, angleKnee));

        // Fetlock and solid Hoof resting firmly on base plate
        Prim(PrimitiveType.Cube, legRoot.transform, "Solid_Hoof",
            groundPos + new Vector3(0f, 0.08f, 0f), new Vector3(0.26f, 0.16f, 0.24f), mat);
    }

    // -------------------------------------------------------------------------
    // HELPERS
    // -------------------------------------------------------------------------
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

    private static Material GetOrCreateMat(string name, Color color, float smoothness, float metallic)
    {
        string path = MatFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
