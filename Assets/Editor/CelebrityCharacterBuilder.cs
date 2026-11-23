using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Procedural 3D character builder for Tunisian celebrity Ons Jabeur ("Minister of Happiness").
/// Constructs the full bipedal athlete model with:
/// - Red and white Tunisian national tennis kit
/// - White athletic visor and dark ponytail
/// - Tennis wristbands and pro running sneakers
/// - Carbon fiber tennis racket slung diagonally on her back
/// - Fully rigged joint hierarchy connected to ProceduralCharacterAnimator for dynamic movement
/// </summary>
public static class CelebrityCharacterBuilder
{
    private const string MatFolder = "Assets/Generated/Celebrity";

    [MenuItem("Tunisia/Build Celebrity Player (Ons Jabeur)")]
    public static void BuildCelebrityPlayer()
    {
        if (!Directory.Exists(MatFolder)) Directory.CreateDirectory(MatFolder);

        // --- Materials ---
        var skinMat = GetOrCreateMat("Ons_Skin", new Color(0.85f, 0.70f, 0.58f), 0.35f);
        var hairMat = GetOrCreateMat("Ons_Hair", new Color(0.12f, 0.10f, 0.08f), 0.20f);
        var redJerseyMat = GetOrCreateMat("Ons_JerseyRed", new Color(0.88f, 0.04f, 0.10f), 0.25f);
        var whiteKitMat = GetOrCreateMat("Ons_KitWhite", new Color(0.96f, 0.96f, 0.96f), 0.25f);
        var visorMat = GetOrCreateMat("Ons_Visor", new Color(0.98f, 0.98f, 0.98f), 0.40f);
        var racketMat = GetOrCreateMat("Ons_RacketFrame", new Color(0.15f, 0.15f, 0.18f), 0.70f, 0.5f);
        var stringsMat = GetOrCreateMat("Ons_RacketStrings", new Color(0.88f, 0.88f, 0.88f), 0.30f);
        var sneakerTrimMat = GetOrCreateMat("Ons_SneakerTrim", new Color(0.88f, 0.04f, 0.10f), 0.30f);

        var playerObj = GameObject.Find("Player");
        if (playerObj == null)
        {
            Debug.LogError("[CelebrityBuilder] Player GameObject not found in open scene!");
            return;
        }

        Undo.RegisterCompleteObjectUndo(playerObj, "Build Celebrity Character");

        // Disable root capsule MeshRenderer so only the celebrity model is visible
        var rootMr = playerObj.GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;

        // Remove old celebrity root if already present
        var oldChar = playerObj.transform.Find("Celebrity_OnsJabeur");
        if (oldChar != null) Undo.DestroyObjectImmediate(oldChar.gameObject);

        // --- Model Root Hierarchy ---
        // Player height is 1.8m, center at (0,0,0). Local Y = -0.9 is ground/feet level.
        var charRoot = new GameObject("Celebrity_OnsJabeur");
        charRoot.transform.SetParent(playerObj.transform, false);
        charRoot.transform.localPosition = new Vector3(0f, -0.90f, 0f);
        charRoot.transform.localRotation = Quaternion.identity;

        var anim = playerObj.GetComponent<ProceduralCharacterAnimator>();
        if (anim == null) anim = playerObj.AddComponent<ProceduralCharacterAnimator>();

        // 1. Hips (root of lower body movement, around Y = 0.95m above feet)
        var hips = new GameObject("Hips");
        hips.transform.SetParent(charRoot.transform, false);
        hips.transform.localPosition = new Vector3(0f, 0.96f, 0f);
        anim.hips = hips.transform;

        // White Tennis Skirt / Athletic Waistband
        Prim(PrimitiveType.Cube, hips.transform, "TennisSkirt_Belt",
            new Vector3(0f, 0f, 0f), new Vector3(0.38f, 0.16f, 0.28f), whiteKitMat);
        Prim(PrimitiveType.Cylinder, hips.transform, "TennisSkirt_Flared",
            new Vector3(0f, -0.12f, 0f), new Vector3(0.44f, 0.12f, 0.36f), whiteKitMat);

        // 2. Torso (Spine & Chest, Y: 0.96 to 1.48m)
        var torso = new GameObject("Torso");
        torso.transform.SetParent(hips.transform, false);
        torso.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        anim.torso = torso.transform;

        // Red National Tennis Jersey
        Prim(PrimitiveType.Cube, torso.transform, "Jersey_Body",
            new Vector3(0f, 0.20f, 0f), new Vector3(0.36f, 0.38f, 0.25f), redJerseyMat);

        // White Collar & Shoulder Trim
        Prim(PrimitiveType.Cube, torso.transform, "Jersey_Collar",
            new Vector3(0f, 0.38f, 0f), new Vector3(0.24f, 0.06f, 0.20f), whiteKitMat);

        // White Side Racing Stripes
        Prim(PrimitiveType.Cube, torso.transform, "Jersey_Stripe_L",
            new Vector3(0.182f, 0.20f, 0f), new Vector3(0.015f, 0.36f, 0.16f), whiteKitMat);
        Prim(PrimitiveType.Cube, torso.transform, "Jersey_Stripe_R",
            new Vector3(-0.182f, 0.20f, 0f), new Vector3(0.015f, 0.36f, 0.16f), whiteKitMat);

        // Tunisian Star & Crescent Crest on Chest
        Prim(PrimitiveType.Sphere, torso.transform, "Crescent_Badge",
            new Vector3(0.08f, 0.28f, 0.13f), new Vector3(0.065f, 0.065f, 0.02f), whiteKitMat);

        // 3. Head & Hair (Y: ~1.50m to 1.78m)
        var head = new GameObject("Head");
        head.transform.SetParent(torso.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.44f, 0f);
        anim.head = head.transform;

        // Neck
        Prim(PrimitiveType.Cylinder, head.transform, "Neck",
            new Vector3(0f, 0.03f, 0f), new Vector3(0.11f, 0.07f, 0.11f), skinMat);

        // Head Base
        Prim(PrimitiveType.Sphere, head.transform, "Head_Face",
            new Vector3(0f, 0.16f, 0f), new Vector3(0.24f, 0.26f, 0.24f), skinMat);

        // Hair Base
        Prim(PrimitiveType.Sphere, head.transform, "Hair_Base",
            new Vector3(0f, 0.20f, -0.04f), new Vector3(0.255f, 0.23f, 0.23f), hairMat);

        // Signature High Sport Ponytail
        var ponyTail = Prim(PrimitiveType.Capsule, head.transform, "Ponytail",
            new Vector3(0f, 0.24f, -0.22f), new Vector3(0.09f, 0.18f, 0.09f), hairMat,
            Quaternion.Euler(-45f, 0f, 0f));

        // White Tennis Visor / Headband
        Prim(PrimitiveType.Cylinder, head.transform, "Visor_Band",
            new Vector3(0f, 0.21f, 0.01f), new Vector3(0.265f, 0.045f, 0.265f), visorMat);
        // Visor Brim
        Prim(PrimitiveType.Cube, head.transform, "Visor_Brim",
            new Vector3(0f, 0.21f, 0.17f), new Vector3(0.24f, 0.025f, 0.14f), visorMat,
            Quaternion.Euler(12f, 0f, 0f));

        // Expressive Sunglasses / Sport Shades
        Prim(PrimitiveType.Cube, head.transform, "Sport_Shades",
            new Vector3(0f, 0.17f, 0.125f), new Vector3(0.21f, 0.055f, 0.04f), racketMat);

        // 4. Pro Tennis Racket (Slung on Back)
        var racketObj = new GameObject("TennisRacket");
        racketObj.transform.SetParent(torso.transform, false);
        racketObj.transform.localPosition = new Vector3(-0.08f, 0.20f, -0.18f);
        racketObj.transform.localRotation = Quaternion.Euler(15f, 25f, -35f);
        anim.racket = racketObj.transform;

        // Handle
        Prim(PrimitiveType.Cylinder, racketObj.transform, "Racket_Handle",
            new Vector3(0f, -0.20f, 0f), new Vector3(0.035f, 0.20f, 0.035f), whiteKitMat);
        // Throat
        Prim(PrimitiveType.Cube, racketObj.transform, "Racket_Throat",
            new Vector3(0f, 0.04f, 0f), new Vector3(0.07f, 0.08f, 0.03f), racketMat);
        // Oval Head Frame
        Prim(PrimitiveType.Cylinder, racketObj.transform, "Racket_HeadFrame",
            new Vector3(0f, 0.28f, 0f), new Vector3(0.28f, 0.02f, 0.36f), racketMat,
            Quaternion.Euler(90f, 0f, 0f));
        // String Grid
        Prim(PrimitiveType.Cylinder, racketObj.transform, "Racket_Strings",
            new Vector3(0f, 0.28f, 0f), new Vector3(0.24f, 0.015f, 0.31f), stringsMat,
            Quaternion.Euler(90f, 0f, 0f));

        // 5. Arms (Shoulders at Y: 0.32m relative to torso)
        // Left Arm
        var armL = new GameObject("Arm_L");
        armL.transform.SetParent(torso.transform, false);
        armL.transform.localPosition = new Vector3(0.24f, 0.32f, 0f);
        anim.leftArm = armL.transform;

        Prim(PrimitiveType.Capsule, armL.transform, "Bicep_L",
            new Vector3(0f, -0.15f, 0f), new Vector3(0.09f, 0.16f, 0.09f), skinMat);
        // White & Red Wristband
        Prim(PrimitiveType.Cylinder, armL.transform, "Wristband_L",
            new Vector3(0f, -0.32f, 0f), new Vector3(0.095f, 0.045f, 0.095f), redJerseyMat);
        Prim(PrimitiveType.Sphere, armL.transform, "Hand_L",
            new Vector3(0f, -0.39f, 0f), new Vector3(0.08f, 0.09f, 0.07f), skinMat);

        // Right Arm
        var armR = new GameObject("Arm_R");
        armR.transform.SetParent(torso.transform, false);
        armR.transform.localPosition = new Vector3(-0.24f, 0.32f, 0f);
        anim.rightArm = armR.transform;

        Prim(PrimitiveType.Capsule, armR.transform, "Bicep_R",
            new Vector3(0f, -0.15f, 0f), new Vector3(0.09f, 0.16f, 0.09f), skinMat);
        Prim(PrimitiveType.Cylinder, armR.transform, "Wristband_R",
            new Vector3(0f, -0.32f, 0f), new Vector3(0.095f, 0.045f, 0.095f), whiteKitMat);
        Prim(PrimitiveType.Sphere, armR.transform, "Hand_R",
            new Vector3(0f, -0.39f, 0f), new Vector3(0.08f, 0.09f, 0.07f), skinMat);

        // 6. Legs (Thighs attached to hips at X = +/- 0.12m)
        // Left Leg
        var legL = new GameObject("Leg_L");
        legL.transform.SetParent(hips.transform, false);
        legL.transform.localPosition = new Vector3(0.12f, -0.08f, 0f);
        anim.leftThigh = legL.transform;

        Prim(PrimitiveType.Capsule, legL.transform, "Thigh_L",
            new Vector3(0f, -0.20f, 0f), new Vector3(0.13f, 0.22f, 0.13f), skinMat);

        var kneeL = new GameObject("Knee_L");
        kneeL.transform.SetParent(legL.transform, false);
        kneeL.transform.localPosition = new Vector3(0f, -0.42f, 0f);
        anim.leftKnee = kneeL.transform;

        // Calf & Shin
        Prim(PrimitiveType.Capsule, kneeL.transform, "Calf_L",
            new Vector3(0f, -0.18f, 0f), new Vector3(0.11f, 0.20f, 0.11f), skinMat);
        // Athletic Sock
        Prim(PrimitiveType.Cylinder, kneeL.transform, "Sock_L",
            new Vector3(0f, -0.34f, 0f), new Vector3(0.115f, 0.06f, 0.115f), whiteKitMat);
        // Pro Tennis Sneaker (Red & White)
        Prim(PrimitiveType.Cube, kneeL.transform, "Sneaker_L",
            new Vector3(0f, -0.42f, 0.05f), new Vector3(0.14f, 0.10f, 0.26f), sneakerTrimMat);
        Prim(PrimitiveType.Cube, kneeL.transform, "Sneaker_L_Sole",
            new Vector3(0f, -0.47f, 0.05f), new Vector3(0.15f, 0.035f, 0.27f), whiteKitMat);

        // Right Leg
        var legR = new GameObject("Leg_R");
        legR.transform.SetParent(hips.transform, false);
        legR.transform.localPosition = new Vector3(-0.12f, -0.08f, 0f);
        anim.rightThigh = legR.transform;

        Prim(PrimitiveType.Capsule, legR.transform, "Thigh_R",
            new Vector3(0f, -0.20f, 0f), new Vector3(0.13f, 0.22f, 0.13f), skinMat);

        var kneeR = new GameObject("Knee_R");
        kneeR.transform.SetParent(legR.transform, false);
        kneeR.transform.localPosition = new Vector3(0f, -0.42f, 0f);
        anim.rightKnee = kneeR.transform;

        Prim(PrimitiveType.Capsule, kneeR.transform, "Calf_R",
            new Vector3(0f, -0.18f, 0f), new Vector3(0.11f, 0.20f, 0.11f), skinMat);
        Prim(PrimitiveType.Cylinder, kneeR.transform, "Sock_R",
            new Vector3(0f, -0.34f, 0f), new Vector3(0.115f, 0.06f, 0.115f), whiteKitMat);
        Prim(PrimitiveType.Cube, kneeR.transform, "Sneaker_R",
            new Vector3(0f, -0.42f, 0.05f), new Vector3(0.14f, 0.10f, 0.26f), sneakerTrimMat);
        Prim(PrimitiveType.Cube, kneeR.transform, "Sneaker_R_Sole",
            new Vector3(0f, -0.47f, 0.05f), new Vector3(0.15f, 0.035f, 0.27f), whiteKitMat);

        EditorUtility.SetDirty(playerObj);
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        Debug.Log("<color=green>[CelebrityBuilder] Ons Jabeur character model and procedural joint rig successfully built onto Player!</color>");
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

    private static Material GetOrCreateMat(string name, Color color, float smoothness, float metallic = 0f)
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
