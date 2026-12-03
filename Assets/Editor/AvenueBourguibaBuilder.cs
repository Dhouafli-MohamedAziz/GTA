using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Procedural generator for Avenue Habib Bourguiba (Clock Tower Entrance).
/// Recreates the central promenade, the double avenue of pruned ficus trees,
/// the Habib Bourguiba Victory Day Memorial equestrian statue, overhead Tunisian
/// flag bunting, Parisian street lamps, cafe terraces, and the Hotel Africa tower.
/// </summary>
public static class AvenueBourguibaBuilder
{
    private const string BOURGUIBA_DIR = "Assets/Generated/Bourguiba/";
    private const string PREFAB_DIR = "Assets/Prefabs/";
    private const float PromenadeWidth = 20f;
    private static readonly Vector3[] AvenuePath =
    {
        new Vector3(-40f, 0f, 0f),
        new Vector3(-130f, 0f, -6f),
        new Vector3(-280f, 0f, -25f),
        new Vector3(-435f, 0f, -46f),
        new Vector3(-515f, 0f, -64f)
    };

    [MenuItem("Tunisia/Build Avenue Bourguiba")]
    public static void BuildAvenueBourguiba()
    {
        EnsureDirectories();

        // 1. Create or load materials
        var matPavement = GetOrCreateMaterial("Bourguiba_Pavement.mat", new Color(0.70f, 0.69f, 0.67f), 0.12f);
        var matCurb = GetOrCreateMaterial("Bourguiba_Curb.mat", new Color(0.55f, 0.54f, 0.51f), 0.1f);
        var matSoil = GetOrCreateMaterial("Bourguiba_TreeSoil.mat", new Color(0.25f, 0.22f, 0.18f), 0.05f);
        var matFoliage = GetOrCreateMaterial("Bourguiba_FicusFoliage.mat", new Color(0.18f, 0.36f, 0.15f), 0.25f);
        var matTrunk = GetOrCreateMaterial("Bourguiba_FicusTrunk.mat", new Color(0.35f, 0.31f, 0.26f), 0.1f);
        var matHedge = GetOrCreateMaterial("Bourguiba_Hedge.mat", new Color(0.10f, 0.28f, 0.11f), 0.05f);
        var matPedestal = GetOrCreateMaterial("Bourguiba_MemorialPedestal.mat", new Color(0.92f, 0.90f, 0.86f), 0.35f);
        var matBronze = GetOrCreateMaterial("Bourguiba_BronzeStatue.mat", new Color(0.24f, 0.22f, 0.18f), 0.4f, 0.75f);
        var matIronFence = GetOrCreateMaterial("Bourguiba_GreenIron.mat", new Color(0.12f, 0.25f, 0.16f), 0.4f, 0.6f);
        var matLamp = GetOrCreateMaterial("Bourguiba_LampPost.mat", new Color(0.14f, 0.16f, 0.15f), 0.5f, 0.8f);
        var matFlagRed = GetOrCreateMaterial("Bourguiba_FlagRed.mat", new Color(0.91f, 0.02f, 0.08f), 0.2f);
        var matFlagWhite = GetOrCreateMaterial("Bourguiba_FlagWhite.mat", new Color(0.96f, 0.96f, 0.96f), 0.2f);
        if (matFlagRed.HasProperty("_Cull")) matFlagRed.SetFloat("_Cull", 0f);
        if (matFlagWhite.HasProperty("_Cull")) matFlagWhite.SetFloat("_Cull", 0f);
        var matCafeUmbrella = GetOrCreateMaterial("Bourguiba_CafeUmbrella.mat", new Color(0.15f, 0.45f, 0.22f), 0.2f);
        var matAfricaGlass = GetOrCreateMaterial("Bourguiba_AfricaGlass.mat", new Color(0.10f, 0.18f, 0.20f), 0.75f, 0.1f);
        var matAfricaFins = GetOrCreateMaterial("Bourguiba_AfricaFins.mat", new Color(0.83f, 0.81f, 0.76f), 0.18f);
        var matAfricaAwning = GetOrCreateMaterial("Bourguiba_AfricaAwning.mat", new Color(0.36f, 0.08f, 0.11f), 0.12f);
        var matInteriorMinistry = GetOrCreateMaterial("Bourguiba_MinistryStone.mat", new Color(0.78f, 0.75f, 0.70f), 0.15f);

        // 2. Find or create root GameObject in scene
        var existingRoot = GameObject.Find("AvenueBourguiba");
        if (existingRoot != null)
        {
            Undo.DestroyObjectImmediate(existingRoot);
        }

        var oldStreetscape = GameObject.Find("Tunis_Streetscape_Props");
        if (oldStreetscape != null)
        {
            Undo.DestroyObjectImmediate(oldStreetscape);
        }

        var root = new GameObject("AvenueBourguiba");
        Undo.RegisterCreatedObjectUndo(root, "Build Avenue Bourguiba");

        // 3. Create Ficus Tree Prefab if not present
        var ficusPrefab = CreateFicusTreePrefab(matTrunk, matFoliage);

        // 4. Create Memorial Prefab
        var memorialPrefab = CreateMemorialPrefab(matPedestal, matBronze);

        // 5. Build Central Promenade and Tree Planters
        BuildPromenadePlatform(root.transform, matPavement, matCurb, matSoil, matIronFence, ficusPrefab);

        // Place du 14-Janvier has dense palms and clipped hedges near the Clock Tower,
        // while the long avenue itself is lined primarily by pollarded ficus trees.
        BuildPlaceGarden(root.transform, matSoil, matHedge, matIronFence);

        // 6. Instantiate Bourguiba Memorial at Eastern Plaza Entrance
        var memorialInstance = (GameObject)PrefabUtility.InstantiatePrefab(memorialPrefab, root.transform);
        memorialInstance.transform.position = new Vector3(-58f, 0.15f, 0f);
        memorialInstance.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Facing East towards Clock Tower

        // 7. Add Parisian Street Lamps & Benches along Promenade
        BuildStreetFurniture(root.transform, matLamp, matIronFence, matCafeUmbrella);

        // 8. Add Overhead Tunisian Flag Bunting
        BuildTunisianBunting(root.transform, matFlagRed, matFlagWhite);

        // 9. Add Landmark Buildings (Hotel Africa Tower & Ministry of Interior)
        BuildLandmarkBuildings(root.transform, matAfricaGlass, matAfricaFins, matAfricaAwning, matInteriorMinistry);
        CorrectAvenueFacadeAssignments();

        RemoveDecorativeColliders(root);
        SetStaticRecursive(root);
        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("<color=green>[AvenueBourguibaBuilder] Avenue Habib Bourguiba successfully constructed and integrated with Clock Tower!</color>");
    }

    private static void EnsureDirectories()
    {
        if (!Directory.Exists(BOURGUIBA_DIR))
        {
            Directory.CreateDirectory(BOURGUIBA_DIR);
            AssetDatabase.Refresh();
        }
        if (!Directory.Exists(PREFAB_DIR))
        {
            Directory.CreateDirectory(PREFAB_DIR);
            AssetDatabase.Refresh();
        }
    }

    private static Material GetOrCreateMaterial(string fileName, Color baseColor, float smoothness, float metallic = 0f)
    {
        string path = BOURGUIBA_DIR + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
        }
        mat.enableInstancing = true;
        return mat;
    }

    private static GameObject CreateFicusTreePrefab(Material matTrunk, Material matFoliage)
    {
        string prefabPath = PREFAB_DIR + "FicusTree_Bourguiba.prefab";
        var treeRoot = new GameObject("FicusTree_Bourguiba");

        // Trunk: gnarled cylinder
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(treeRoot.transform);
        trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        trunk.transform.localScale = new Vector3(0.55f, 1.8f, 0.55f);
        trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;

        // One dense, low-poly crown reads as the clipped ficus wall seen in Street View
        // and keeps the long avenue within its renderer budget.
        var crownCenter = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crownCenter.name = "Canopy_Center";
        crownCenter.transform.SetParent(treeRoot.transform);
        crownCenter.transform.localPosition = new Vector3(0f, 4.6f, 0f);
        crownCenter.transform.localScale = new Vector3(5.6f, 3.2f, 5.2f);
        crownCenter.GetComponent<Renderer>().sharedMaterial = matFoliage;
        Object.DestroyImmediate(crownCenter.GetComponent<Collider>());

        var prefab = PrefabUtility.SaveAsPrefabAsset(treeRoot, prefabPath);
        Object.DestroyImmediate(treeRoot);
        return prefab;
    }

    private static GameObject CreateMemorialPrefab(Material matPedestal, Material matBronze)
    {
        string prefabPath = PREFAB_DIR + "BourguibaMemorial.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null) return existing;

        var memorialRoot = new GameObject("BourguibaMemorial");

        // Step 1: Base plinth
        var base1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        base1.name = "Pedestal_BaseStep";
        base1.transform.SetParent(memorialRoot.transform);
        base1.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        base1.transform.localScale = new Vector3(7.5f, 0.8f, 5.5f);
        base1.GetComponent<Renderer>().sharedMaterial = matPedestal;

        // Step 2: Middle stepped tier
        var base2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        base2.name = "Pedestal_MiddleTier";
        base2.transform.SetParent(memorialRoot.transform);
        base2.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        base2.transform.localScale = new Vector3(5.8f, 2.0f, 4.2f);
        base2.GetComponent<Renderer>().sharedMaterial = matPedestal;

        // Step 3: Main vertical monument shaft
        var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shaft.name = "Pedestal_Shaft";
        shaft.transform.SetParent(memorialRoot.transform);
        shaft.transform.localPosition = new Vector3(0f, 4.0f, 0f);
        shaft.transform.localScale = new Vector3(4.4f, 2.4f, 3.0f);
        shaft.GetComponent<Renderer>().sharedMaterial = matPedestal;

        // Step 4: Top molding cornice
        var cornice = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cornice.name = "Pedestal_Cornice";
        cornice.transform.SetParent(memorialRoot.transform);
        cornice.transform.localPosition = new Vector3(0f, 5.3f, 0f);
        cornice.transform.localScale = new Vector3(4.8f, 0.25f, 3.4f);
        cornice.GetComponent<Renderer>().sharedMaterial = matPedestal;

        // Equestrian Statue (Bronze Sculpture atop Pedestal at Y = 5.4m)
        var statueGroup = new GameObject("Bronze_Equestrian_Statue");
        statueGroup.transform.SetParent(memorialRoot.transform);
        statueGroup.transform.localPosition = new Vector3(0f, 5.4f, 0f);

        // Horse Torso
        var horseBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
        horseBody.name = "Horse_Torso";
        horseBody.transform.SetParent(statueGroup.transform);
        horseBody.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        horseBody.transform.localScale = new Vector3(2.4f, 1.1f, 0.85f);
        horseBody.GetComponent<Renderer>().sharedMaterial = matBronze;

        // Horse Neck and Head
        var horseNeck = GameObject.CreatePrimitive(PrimitiveType.Cube);
        horseNeck.name = "Horse_Neck";
        horseNeck.transform.SetParent(statueGroup.transform);
        horseNeck.transform.localPosition = new Vector3(1.1f, 2.1f, 0f);
        horseNeck.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
        horseNeck.transform.localScale = new Vector3(0.6f, 1.1f, 0.6f);
        horseNeck.GetComponent<Renderer>().sharedMaterial = matBronze;

        var horseHead = GameObject.CreatePrimitive(PrimitiveType.Cube);
        horseHead.name = "Horse_Head";
        horseHead.transform.SetParent(statueGroup.transform);
        horseHead.transform.localPosition = new Vector3(1.5f, 2.5f, 0f);
        horseHead.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
        horseHead.transform.localScale = new Vector3(0.8f, 0.45f, 0.5f);
        horseHead.GetComponent<Renderer>().sharedMaterial = matBronze;

        // 4 Horse Legs
        float[] legX = new float[] { -0.7f, 0.8f };
        float[] legZ = new float[] { -0.32f, 0.32f };
        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < 2; j++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = $"Horse_Leg_{i}_{j}";
                leg.transform.SetParent(statueGroup.transform);
                // Front left leg slightly raised in trotting step
                if (i == 1 && j == 1)
                {
                    leg.transform.localPosition = new Vector3(legX[i] + 0.15f, 0.85f, legZ[j]);
                    leg.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
                    leg.transform.localScale = new Vector3(0.18f, 0.6f, 0.18f);
                }
                else
                {
                    leg.transform.localPosition = new Vector3(legX[i], 0.65f, legZ[j]);
                    leg.transform.localScale = new Vector3(0.18f, 0.65f, 0.18f);
                }
                leg.GetComponent<Renderer>().sharedMaterial = matBronze;
            }
        }

        // Rider (President Habib Bourguiba)
        var riderTorso = GameObject.CreatePrimitive(PrimitiveType.Cube);
        riderTorso.name = "Rider_Torso";
        riderTorso.transform.SetParent(statueGroup.transform);
        riderTorso.transform.localPosition = new Vector3(0.05f, 2.35f, 0f);
        riderTorso.transform.localScale = new Vector3(0.65f, 0.95f, 0.6f);
        riderTorso.GetComponent<Renderer>().sharedMaterial = matBronze;

        var riderHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        riderHead.name = "Rider_Head_Chechia";
        riderHead.transform.SetParent(statueGroup.transform);
        riderHead.transform.localPosition = new Vector3(0.05f, 3.0f, 0f);
        riderHead.transform.localScale = new Vector3(0.42f, 0.48f, 0.42f);
        riderHead.GetComponent<Renderer>().sharedMaterial = matBronze;

        // Raised Right Arm (Saluting forward towards the avenue and Clock Tower)
        var saluteArm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        saluteArm.name = "Rider_SaluteArm";
        saluteArm.transform.SetParent(statueGroup.transform);
        saluteArm.transform.localPosition = new Vector3(0.45f, 2.65f, 0.35f);
        saluteArm.transform.localRotation = Quaternion.Euler(0f, 25f, -65f);
        saluteArm.transform.localScale = new Vector3(0.14f, 0.45f, 0.14f);
        saluteArm.GetComponent<Renderer>().sharedMaterial = matBronze;

        var prefab = PrefabUtility.SaveAsPrefabAsset(memorialRoot, prefabPath);
        Object.DestroyImmediate(memorialRoot);
        return prefab;
    }

    private static void BuildPromenadePlatform(Transform parent, Material matPavement, Material matCurb, Material matSoil, Material matFence, GameObject ficusPrefab)
    {
        var promenadeRoot = new GameObject("Promenade_Structure");
        promenadeRoot.transform.SetParent(parent);
        var plantersRoot = new GameObject("Tree_Planter_Beds");
        plantersRoot.transform.SetParent(promenadeRoot.transform);
        var treesRoot = new GameObject("Ficus_Trees_DoubleAvenue");
        treesRoot.transform.SetParent(promenadeRoot.transform);

        for (int i = 0; i < AvenuePath.Length - 1; i++)
        {
            Vector3 start = AvenuePath[i];
            Vector3 end = AvenuePath[i + 1];
            Vector3 tangent = (end - start).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, tangent);
            float length = Vector3.Distance(start, end);
            Vector3 center = (start + end) * 0.5f;

            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = $"Promenade_PavedSlab_{i:00}";
            slab.transform.SetParent(promenadeRoot.transform);
            slab.transform.localPosition = center + Vector3.up * 0.08f;
            slab.transform.localRotation = rotation;
            slab.transform.localScale = new Vector3(length + 0.5f, 0.16f, PromenadeWidth);
            slab.GetComponent<Renderer>().sharedMaterial = matPavement;

            CreatePathCurb(promenadeRoot.transform, $"Curb_North_{i:00}",
                center + right * (PromenadeWidth * 0.5f + 0.15f), rotation, length, matCurb);
            CreatePathCurb(promenadeRoot.transform, $"Curb_South_{i:00}",
                center - right * (PromenadeWidth * 0.5f + 0.15f), rotation, length, matCurb);
            CreatePathPlantingStrip(plantersRoot.transform, center + right * 6.5f,
                right, rotation, length, matSoil, matFence, $"North_{i:00}");
            CreatePathPlantingStrip(plantersRoot.transform, center - right * 6.5f,
                right, rotation, length, matSoil, matFence, $"South_{i:00}");
        }

        // Planter Beds and Ficus Trees in 2 parallel rows flanking the central walk
        // Street View shows two dense rows enclosing a broad central pedestrian strip.
        float treeSpacing = 8.5f;
        float pathLength = GetPathLength();

        for (float distance = 28f; distance <= pathLength - 5f; distance += treeSpacing)
        {
            SamplePath(distance, out Vector3 center, out Vector3 tangent, out Vector3 right);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, tangent);

            // North Tree and Planter
            PlaceFicusTree(center + right * 6.5f + Vector3.up * 0.15f,
                rotation, treesRoot.transform, ficusPrefab);

            // South Tree and Planter
            PlaceFicusTree(center - right * 6.5f + Vector3.up * 0.15f,
                rotation, treesRoot.transform, ficusPrefab);
        }
    }

    private static void CreatePathCurb(Transform parent, string name, Vector3 center, Quaternion rotation, float length, Material material)
    {
        var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
        curb.name = name;
        curb.transform.SetParent(parent);
        curb.transform.localPosition = center + Vector3.up * 0.12f;
        curb.transform.localRotation = rotation;
        curb.transform.localScale = new Vector3(length + 0.5f, 0.24f, 0.35f);
        curb.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void CreatePathPlantingStrip(
        Transform parent,
        Vector3 center,
        Vector3 right,
        Quaternion rotation,
        float length,
        Material soil,
        Material fence,
        string suffix)
    {
        var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bed.name = $"PlanterSoil_{suffix}";
        bed.transform.SetParent(parent);
        bed.transform.position = center + Vector3.up * 0.17f;
        bed.transform.rotation = rotation;
        bed.transform.localScale = new Vector3(length + 0.5f, 0.05f, 2.8f);
        bed.GetComponent<Renderer>().sharedMaterial = soil;

        for (int side = -1; side <= 1; side += 2)
        {
            var border = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border.name = $"Fence_Border_{suffix}_{side}";
            border.transform.SetParent(parent);
            border.transform.position = center + right * side * 1.45f + Vector3.up * 0.35f;
            border.transform.rotation = rotation;
            border.transform.localScale = new Vector3(length + 0.5f, 0.7f, 0.08f);
            border.GetComponent<Renderer>().sharedMaterial = fence;
        }
    }

    private static void BuildPlaceGarden(Transform parent, Material soil, Material hedge, Material fence)
    {
        var gardenRoot = new GameObject("Place14Janvier_PalmGardens");
        gardenRoot.transform.SetParent(parent, false);

        var palmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Streetscape/Avenue_Palm.prefab");
        float[] gardenZ = { -14.5f, 14.5f };
        foreach (float z in gardenZ)
        {
            var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bed.name = z > 0f ? "PalmGarden_North" : "PalmGarden_South";
            bed.transform.SetParent(gardenRoot.transform, false);
            bed.transform.localPosition = new Vector3(-38f, 0.06f, z);
            bed.transform.localScale = new Vector3(48f, 0.12f, 9f);
            bed.GetComponent<Renderer>().sharedMaterial = soil;

            for (int i = 0; i < 4; i++)
            {
                float x = -22f - i * 10.5f;
                if (palmPrefab != null)
                {
                    var palm = (GameObject)PrefabUtility.InstantiatePrefab(palmPrefab, gardenRoot.transform);
                    palm.name = $"DatePalm_{(z > 0f ? "North" : "South")}_{i:00}";
                    palm.transform.localPosition = new Vector3(x, 0.12f, z);
                    palm.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
                }

                var clippedHedge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                clippedHedge.name = "Clipped_Hedge";
                clippedHedge.transform.SetParent(gardenRoot.transform, false);
                clippedHedge.transform.localPosition = new Vector3(x - 4.8f, 0.65f, z);
                clippedHedge.transform.localScale = new Vector3(4.5f, 1.1f, 2.2f);
                clippedHedge.GetComponent<Renderer>().sharedMaterial = hedge;
            }

            CreateGardenFence(gardenRoot.transform, new Vector3(-38f, 0.35f, z - 4.65f), new Vector3(49f, 0.7f, 0.1f), fence);
            CreateGardenFence(gardenRoot.transform, new Vector3(-38f, 0.35f, z + 4.65f), new Vector3(49f, 0.7f, 0.1f), fence);
        }
    }

    private static void CreateGardenFence(Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var fenceObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fenceObject.name = "Garden_Fence";
        fenceObject.transform.SetParent(parent, false);
        fenceObject.transform.localPosition = position;
        fenceObject.transform.localScale = scale;
        fenceObject.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void PlaceFicusTree(Vector3 pos, Quaternion rotation, Transform treeParent, GameObject ficusPrefab)
    {
        var tree = (GameObject)PrefabUtility.InstantiatePrefab(ficusPrefab, treeParent);
        tree.transform.position = pos;
        // Subtle random rotation for natural foliage variety
        float rot = Mathf.Sin(pos.x * 0.4f) * 180f;
        tree.transform.rotation = rotation * Quaternion.Euler(0f, rot, 0f);
    }

    private static void BuildStreetFurniture(Transform parent, Material matLamp, Material matBench, Material matUmbrella)
    {
        var furnitureRoot = new GameObject("Street_Furniture");
        furnitureRoot.transform.SetParent(parent);

        // Parisian curved street lamp posts placed every 24 meters along the promenade
        float pathLength = GetPathLength();
        for (float distance = 8f; distance <= pathLength - 4f; distance += 22f)
        {
            SamplePath(distance, out Vector3 center, out Vector3 tangent, out Vector3 right);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, tangent);
            CreateLampPost(center + right * 8.6f + Vector3.up * 0.15f,
                rotation, true, furnitureRoot.transform, matLamp);
            CreateLampPost(center - right * 8.6f + Vector3.up * 0.15f,
                rotation, false, furnitureRoot.transform, matLamp);

            // Benches nestled between tree planters
            CreateBench(center + right * 3.8f + Vector3.up * 0.15f,
                rotation, furnitureRoot.transform, matBench);
            CreateBench(center - right * 3.8f + Vector3.up * 0.15f,
                rotation * Quaternion.Euler(0f, 180f, 0f), furnitureRoot.transform, matBench);
        }

        // Sidewalk cafe terraces along the North side (Bourguiba cafes with green umbrellas)
        var cafeRoot = new GameObject("Cafe_Terraces");
        cafeRoot.transform.SetParent(furnitureRoot.transform);

        float[] cafeDistances = { 55f, 90f, 130f, 175f, 225f, 285f, 350f, 420f };
        foreach (float distance in cafeDistances)
        {
            SamplePath(distance, out Vector3 center, out Vector3 tangent, out Vector3 right);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, tangent);
            for (int r = 0; r < 3; r++)
            {
                var umb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                umb.name = "Cafe_Umbrella";
                umb.transform.SetParent(cafeRoot.transform);
                umb.transform.position = center + tangent * (r * 3.5f) + right * 17f + Vector3.up * 1.8f;
                umb.transform.rotation = rotation;
                umb.transform.localScale = new Vector3(2.8f, 0.15f, 2.8f);
                umb.GetComponent<Renderer>().sharedMaterial = matUmbrella;

                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Umbrella_Pole";
                pole.transform.SetParent(cafeRoot.transform);
                pole.transform.position = center + tangent * (r * 3.5f) + right * 17f + Vector3.up * 0.9f;
                pole.transform.localScale = new Vector3(0.08f, 0.9f, 0.08f);
                pole.GetComponent<Renderer>().sharedMaterial = matBench;
            }
        }
    }

    private static void CreateLampPost(Vector3 pos, Quaternion rotation, bool positiveSide, Transform parent, Material matLamp)
    {
        var lampObj = new GameObject("Parisian_LampPost");
        lampObj.transform.SetParent(parent);
        lampObj.transform.position = pos;
        lampObj.transform.rotation = rotation;

        // Base & Column
        var column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        column.name = "Column";
        column.transform.SetParent(lampObj.transform);
        column.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        column.transform.localScale = new Vector3(0.25f, 2.6f, 0.25f);
        column.GetComponent<Renderer>().sharedMaterial = matLamp;

        // Curved arm arching inward toward promenade
        float inwardZ = positiveSide ? -0.7f : 0.7f;
        var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arm.name = "ArchedArm";
        arm.transform.SetParent(lampObj.transform);
        arm.transform.localPosition = new Vector3(0f, 5.2f, inwardZ * 0.5f);
        arm.transform.localScale = new Vector3(0.12f, 0.12f, 0.8f);
        arm.GetComponent<Renderer>().sharedMaterial = matLamp;

        // Lantern head
        var lantern = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lantern.name = "Lantern";
        lantern.transform.SetParent(lampObj.transform);
        lantern.transform.localPosition = new Vector3(0f, 5.0f, inwardZ);
        lantern.transform.localScale = new Vector3(0.45f, 0.6f, 0.45f);
        lantern.GetComponent<Renderer>().sharedMaterial = matLamp;
    }

    private static void CreateBench(Vector3 pos, Quaternion rotation, Transform parent, Material matBench)
    {
        var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bench.name = "Boulevard_Bench";
        bench.transform.SetParent(parent);
        bench.transform.position = new Vector3(pos.x, pos.y + 0.35f, pos.z);
        bench.transform.rotation = rotation;
        bench.transform.localScale = new Vector3(2.2f, 0.45f, 0.65f);
        bench.GetComponent<Renderer>().sharedMaterial = matBench;
    }

    private static void BuildTunisianBunting(Transform parent, Material matRed, Material matWhite)
    {
        var buntingRoot = new GameObject("Tunisian_Flag_Bunting");
        buntingRoot.transform.SetParent(parent);

        // Strings crisscross across the promenade at regular measured intervals.
        float pathLength = GetPathLength();
        var flagStripMesh = GetOrCreateBuntingMesh();
        for (float distance = 5f; distance <= pathLength - 15f; distance += 18f)
        {
            SamplePath(distance, out Vector3 center, out Vector3 tangent, out Vector3 right);
            var cable = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cable.name = "Bunting_Cable";
            cable.transform.SetParent(buntingRoot.transform);
            cable.transform.position = center + Vector3.up * 5.3f;
            cable.transform.up = right;
            cable.transform.localScale = new Vector3(0.04f, PromenadeWidth * 0.5f, 0.04f);
            cable.GetComponent<Renderer>().sharedMaterial = matRed;

            var flags = new GameObject("Flag_Pennants");
            flags.transform.SetParent(buntingRoot.transform);
            flags.transform.position = center + Vector3.up * 5.1f;
            flags.transform.rotation = Quaternion.FromToRotation(Vector3.right, right);
            flags.AddComponent<MeshFilter>().sharedMesh = flagStripMesh;
            flags.AddComponent<MeshRenderer>().sharedMaterials = new[] { matRed, matRed };
        }
    }

    private static Mesh GetOrCreateBuntingMesh()
    {
        const string path = BOURGUIBA_DIR + "Bourguiba_BuntingStrip.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Bourguiba_BuntingStrip" };
            AssetDatabase.CreateAsset(mesh, path);
        }

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var redTriangles = new List<int>();
        var whiteTriangles = new List<int>();
        for (int p = 0; p < 10; p++)
        {
            float x = -8.5f + p * 1.9f;
            float sag = Mathf.Cos((x / 9f) * Mathf.PI * 0.5f) * 0.6f;
            int start = vertices.Count;
            vertices.Add(new Vector3(x - 0.35f, -sag, 0f));
            vertices.Add(new Vector3(x + 0.35f, -sag, 0f));
            vertices.Add(new Vector3(x, -sag - 0.55f, 0f));
            normals.Add(Vector3.back);
            normals.Add(Vector3.back);
            normals.Add(Vector3.back);
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(0.5f, 0f));

            var triangles = p % 2 == 0 ? redTriangles : whiteTriangles;
            triangles.AddRange(new[] { start, start + 1, start + 2 });
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(redTriangles, 0);
        mesh.SetTriangles(whiteTriangles, 1);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void BuildLandmarkBuildings(Transform parent, Material matAfricaGlass, Material matAfricaConcrete, Material matAfricaAwning, Material matMinistry)
    {
        var landmarksRoot = new GameObject("Avenue_Landmark_Buildings");
        landmarksRoot.transform.SetParent(parent);

        // 1. Hotel Africa Skyscraper (Iconic 22-story dark blue tower visible in background)
        // Position: X = -255m, Z = -42m (South side of Bourguiba)
        Vector3 hotelPosition = new Vector3(-255f, 0f, -42f);
        float hotelWidth = 26f;
        float hotelDepth = 18f;
        var osmHotel = GameObject.Find("فندق أفريقا زوالي");
        var osmHotelRenderer = osmHotel != null ? osmHotel.GetComponent<Renderer>() : null;
        if (osmHotelRenderer != null)
        {
            hotelPosition = new Vector3(osmHotelRenderer.bounds.center.x, 0f, osmHotelRenderer.bounds.center.z);
            hotelWidth = Mathf.Clamp(osmHotelRenderer.bounds.size.x * 0.8f, 26f, 38f);
            hotelDepth = Mathf.Clamp(osmHotelRenderer.bounds.size.z * 0.4f, 18f, 26f);
            osmHotelRenderer.enabled = false;
            EditorUtility.SetDirty(osmHotelRenderer);
        }

        var hotelAfrica = new GameObject("Hotel_Africa_Tower");
        hotelAfrica.transform.SetParent(landmarksRoot.transform);
        hotelAfrica.transform.position = hotelPosition;

        // Main glass tower shaft (height 72m, 22 floors)
        var towerBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
        towerBody.name = "Tower_CurtainWall";
        towerBody.transform.SetParent(hotelAfrica.transform);
        towerBody.transform.localPosition = new Vector3(0f, 36f, 0f);
        towerBody.transform.localScale = new Vector3(hotelWidth, 72f, hotelDepth);
        towerBody.GetComponent<Renderer>().sharedMaterial = matAfricaConcrete;

        // Narrow dark window bands framed by pale concrete reproduce the hotel's
        // repetitive modernist grid without requiring hundreds of unique materials.
        for (int floor = 0; floor < 21; floor++)
        {
            float y = 4.6f + floor * 3.2f;
            var windowsNorth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            windowsNorth.name = $"WindowBand_North_{floor:00}";
            windowsNorth.transform.SetParent(hotelAfrica.transform);
            windowsNorth.transform.localPosition = new Vector3(0f, y, hotelDepth * 0.5f + 0.08f);
            windowsNorth.transform.localScale = new Vector3(hotelWidth - 2.5f, 1.45f, 0.18f);
            windowsNorth.GetComponent<Renderer>().sharedMaterial = matAfricaGlass;

            var windowsSouth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            windowsSouth.name = $"WindowBand_South_{floor:00}";
            windowsSouth.transform.SetParent(hotelAfrica.transform);
            windowsSouth.transform.localPosition = new Vector3(0f, y, -hotelDepth * 0.5f - 0.08f);
            windowsSouth.transform.localScale = new Vector3(hotelWidth - 2.5f, 1.45f, 0.18f);
            windowsSouth.GetComponent<Renderer>().sharedMaterial = matAfricaGlass;
        }

        // White vertical structural ribs along the facade
        for (int f = -4; f <= 4; f++)
        {
            var finN = GameObject.CreatePrimitive(PrimitiveType.Cube);
            finN.name = "Vertical_Fin_North";
            finN.transform.SetParent(hotelAfrica.transform);
            finN.transform.localPosition = new Vector3(f * (hotelWidth - 2f) / 8f, 36f, hotelDepth * 0.5f + 0.2f);
            finN.transform.localScale = new Vector3(0.35f, 72f, 0.6f);
            finN.GetComponent<Renderer>().sharedMaterial = matAfricaConcrete;
        }

        // Rooftop Penthouse and Antenna
        var roofScreen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roofScreen.name = "Roof_Penthouse";
        roofScreen.transform.SetParent(hotelAfrica.transform);
        roofScreen.transform.localPosition = new Vector3(0f, 74f, 0f);
        roofScreen.transform.localScale = new Vector3(hotelWidth - 6f, 4f, hotelDepth - 4f);
        roofScreen.GetComponent<Renderer>().sharedMaterial = matAfricaConcrete;

        var antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        antenna.name = "Communications_Antenna";
        antenna.transform.SetParent(hotelAfrica.transform);
        antenna.transform.localPosition = new Vector3(0f, 82f, 0f);
        antenna.transform.localScale = new Vector3(0.4f, 6f, 0.4f);
        antenna.GetComponent<Renderer>().sharedMaterial = matAfricaConcrete;

        var podium = GameObject.CreatePrimitive(PrimitiveType.Cube);
        podium.name = "Hotel_Africa_Podium";
        podium.transform.SetParent(hotelAfrica.transform);
        podium.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        podium.transform.localScale = new Vector3(hotelWidth + 5f, 4.4f, hotelDepth + 5f);
        podium.GetComponent<Renderer>().sharedMaterial = matAfricaConcrete;

        var awning = GameObject.CreatePrimitive(PrimitiveType.Cube);
        awning.name = "Burgundy_Entrance_Awning";
        awning.transform.SetParent(hotelAfrica.transform);
        awning.transform.localPosition = new Vector3(0f, 3.2f, hotelDepth * 0.5f + 3.2f);
        awning.transform.localScale = new Vector3(hotelWidth - 6f, 0.35f, 2.5f);
        awning.GetComponent<Renderer>().sharedMaterial = matAfricaAwning;

        // 2. Ministry of Interior (Ministère de l'Intérieur)
        // Position: X = -135m, Z = -32m (South side)
        var ministry = new GameObject("Ministry_Of_Interior");
        ministry.transform.SetParent(landmarksRoot.transform);
        ministry.transform.position = new Vector3(-135f, 0f, -32f);

        var ministryBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ministryBody.name = "Ministry_MainBlock";
        ministryBody.transform.SetParent(ministry.transform);
        ministryBody.transform.localPosition = new Vector3(0f, 12f, 0f);
        ministryBody.transform.localScale = new Vector3(55f, 24f, 22f);
        ministryBody.GetComponent<Renderer>().sharedMaterial = matMinistry;

        // Horizontal sun louvers along the front facade
        for (int floor = 1; floor <= 5; floor++)
        {
            var louver = GameObject.CreatePrimitive(PrimitiveType.Cube);
            louver.name = $"Louver_Band_Floor_{floor}";
            louver.transform.SetParent(ministry.transform);
            louver.transform.localPosition = new Vector3(0f, floor * 4.2f, 11.2f);
            louver.transform.localScale = new Vector3(53f, 0.4f, 0.8f);
            louver.GetComponent<Renderer>().sharedMaterial = matMinistry;
        }
    }

    private static void RemoveDecorativeColliders(GameObject root)
    {
        string[] decorativeNames =
        {
            "Canopy", "Flag", "Bunting", "Cable", "Umbrella", "Louver",
            "WindowBand", "Vertical_Fin", "Antenna", "Clipped_Hedge"
        };

        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
        {
            foreach (string decorativeName in decorativeNames)
            {
                if (!collider.name.Contains(decorativeName)) continue;
                Object.DestroyImmediate(collider);
                break;
            }
        }
    }

    private static void CorrectAvenueFacadeAssignments()
    {
        var colonial = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Generated/Facades/Colonial_BeauxArts_Facade.mat");
        if (colonial == null) return;

        var builder = Object.FindAnyObjectByType<MedinaBuilder>(FindObjectsInactive.Include);
        var buildings = builder != null ? builder.transform.Find("Buildings") : null;
        if (buildings == null) return;

        // Street View shows a mostly pale, continuous 4-8 floor street wall along
        // both sides of the avenue, with Hotel Africa handled as a separate landmark.
        foreach (Transform building in buildings)
        {
            var renderer = building.GetComponent<Renderer>();
            if (renderer == null || renderer.sharedMaterials.Length == 0) continue;
            if (DistanceToPath(renderer.bounds.center) > 48f) continue;

            var materials = renderer.sharedMaterials;
            materials[0] = colonial;
            renderer.sharedMaterials = materials;
            EditorUtility.SetDirty(renderer);
        }
    }

    private static float GetPathLength()
    {
        float length = 0f;
        for (int i = 0; i < AvenuePath.Length - 1; i++)
            length += Vector3.Distance(AvenuePath[i], AvenuePath[i + 1]);
        return length;
    }

    private static void SamplePath(float distance, out Vector3 position, out Vector3 tangent, out Vector3 right)
    {
        float remaining = Mathf.Clamp(distance, 0f, GetPathLength());
        for (int i = 0; i < AvenuePath.Length - 1; i++)
        {
            Vector3 start = AvenuePath[i];
            Vector3 end = AvenuePath[i + 1];
            float segmentLength = Vector3.Distance(start, end);
            if (remaining <= segmentLength || i == AvenuePath.Length - 2)
            {
                tangent = (end - start).normalized;
                position = Vector3.Lerp(start, end, segmentLength > 0f ? remaining / segmentLength : 0f);
                right = Vector3.Cross(Vector3.up, tangent).normalized;
                return;
            }
            remaining -= segmentLength;
        }

        tangent = Vector3.left;
        right = Vector3.forward;
        position = AvenuePath[AvenuePath.Length - 1];
    }

    private static float DistanceToPath(Vector3 point)
    {
        float closest = float.MaxValue;
        Vector2 point2D = new Vector2(point.x, point.z);
        for (int i = 0; i < AvenuePath.Length - 1; i++)
        {
            Vector2 start = new Vector2(AvenuePath[i].x, AvenuePath[i].z);
            Vector2 end = new Vector2(AvenuePath[i + 1].x, AvenuePath[i + 1].z);
            Vector2 segment = end - start;
            float t = segment.sqrMagnitude > 0f
                ? Mathf.Clamp01(Vector2.Dot(point2D - start, segment) / segment.sqrMagnitude)
                : 0f;
            closest = Mathf.Min(closest, Vector2.Distance(point2D, start + segment * t));
        }
        return closest;
    }

    private static void SetStaticRecursive(GameObject root)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.isStatic = true;
    }
}
