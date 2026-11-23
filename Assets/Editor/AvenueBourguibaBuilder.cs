using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;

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

    [MenuItem("Tunisia/Build Avenue Bourguiba")]
    public static void BuildAvenueBourguiba()
    {
        EnsureDirectories();

        // 1. Create or load materials
        var matPavement = GetOrCreateMaterial("Bourguiba_Pavement.mat", new Color(0.82f, 0.81f, 0.79f), 0.15f);
        var matCurb = GetOrCreateMaterial("Bourguiba_Curb.mat", new Color(0.45f, 0.44f, 0.42f), 0.1f);
        var matSoil = GetOrCreateMaterial("Bourguiba_TreeSoil.mat", new Color(0.25f, 0.22f, 0.18f), 0.05f);
        var matFoliage = GetOrCreateMaterial("Bourguiba_FicusFoliage.mat", new Color(0.18f, 0.36f, 0.15f), 0.25f);
        var matTrunk = GetOrCreateMaterial("Bourguiba_FicusTrunk.mat", new Color(0.35f, 0.31f, 0.26f), 0.1f);
        var matPedestal = GetOrCreateMaterial("Bourguiba_MemorialPedestal.mat", new Color(0.92f, 0.90f, 0.86f), 0.35f);
        var matBronze = GetOrCreateMaterial("Bourguiba_BronzeStatue.mat", new Color(0.24f, 0.22f, 0.18f), 0.4f, 0.75f);
        var matIronFence = GetOrCreateMaterial("Bourguiba_GreenIron.mat", new Color(0.12f, 0.25f, 0.16f), 0.4f, 0.6f);
        var matLamp = GetOrCreateMaterial("Bourguiba_LampPost.mat", new Color(0.14f, 0.16f, 0.15f), 0.5f, 0.8f);
        var matFlagRed = GetOrCreateMaterial("Bourguiba_FlagRed.mat", new Color(0.91f, 0.02f, 0.08f), 0.2f);
        var matFlagWhite = GetOrCreateMaterial("Bourguiba_FlagWhite.mat", new Color(0.96f, 0.96f, 0.96f), 0.2f);
        var matCafeUmbrella = GetOrCreateMaterial("Bourguiba_CafeUmbrella.mat", new Color(0.15f, 0.45f, 0.22f), 0.2f);
        var matAfricaGlass = GetOrCreateMaterial("Bourguiba_AfricaGlass.mat", new Color(0.11f, 0.19f, 0.28f), 0.9f, 0.4f);
        var matAfricaFins = GetOrCreateMaterial("Bourguiba_AfricaFins.mat", new Color(0.92f, 0.93f, 0.95f), 0.2f);
        var matInteriorMinistry = GetOrCreateMaterial("Bourguiba_MinistryStone.mat", new Color(0.78f, 0.75f, 0.70f), 0.15f);

        // 2. Find or create root GameObject in scene
        var existingRoot = GameObject.Find("AvenueBourguiba");
        if (existingRoot != null)
        {
            Undo.DestroyObjectImmediate(existingRoot);
        }

        var root = new GameObject("AvenueBourguiba");
        Undo.RegisterCreatedObjectUndo(root, "Build Avenue Bourguiba");

        // 3. Create Ficus Tree Prefab if not present
        var ficusPrefab = CreateFicusTreePrefab(matTrunk, matFoliage);

        // 4. Create Memorial Prefab
        var memorialPrefab = CreateMemorialPrefab(matPedestal, matBronze);

        // 5. Build Central Promenade and Tree Planters
        BuildPromenadePlatform(root.transform, matPavement, matCurb, matSoil, matIronFence, ficusPrefab);

        // 6. Instantiate Bourguiba Memorial at Eastern Plaza Entrance
        var memorialInstance = (GameObject)PrefabUtility.InstantiatePrefab(memorialPrefab, root.transform);
        memorialInstance.transform.position = new Vector3(-58f, 0.15f, 0f);
        memorialInstance.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Facing East towards Clock Tower

        // 7. Add Parisian Street Lamps & Benches along Promenade
        BuildStreetFurniture(root.transform, matLamp, matIronFence, matCafeUmbrella);

        // 8. Add Overhead Tunisian Flag Bunting
        BuildTunisianBunting(root.transform, matFlagRed, matFlagWhite);

        // 9. Add Landmark Buildings (Hotel Africa Tower & Ministry of Interior)
        BuildLandmarkBuildings(root.transform, matAfricaGlass, matAfricaFins, matInteriorMinistry);

        EditorUtility.SetDirty(root);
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
        return mat;
    }

    private static GameObject CreateFicusTreePrefab(Material matTrunk, Material matFoliage)
    {
        string prefabPath = PREFAB_DIR + "FicusTree_Bourguiba.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null) return existing;

        var treeRoot = new GameObject("FicusTree_Bourguiba");

        // Trunk: gnarled cylinder
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(treeRoot.transform);
        trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        trunk.transform.localScale = new Vector3(0.55f, 1.8f, 0.55f);
        trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;

        // Trunk root flair
        var rootFlair = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rootFlair.name = "RootFlair";
        rootFlair.transform.SetParent(treeRoot.transform);
        rootFlair.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        rootFlair.transform.localScale = new Vector3(0.85f, 0.3f, 0.85f);
        rootFlair.GetComponent<Renderer>().sharedMaterial = matTrunk;

        // Foliage Crown: dense rounded manicured ficus canopy (4 overlapping spheres)
        var crownCenter = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crownCenter.name = "Canopy_Center";
        crownCenter.transform.SetParent(treeRoot.transform);
        crownCenter.transform.localPosition = new Vector3(0f, 4.2f, 0f);
        crownCenter.transform.localScale = new Vector3(4.8f, 3.2f, 4.8f);
        crownCenter.GetComponent<Renderer>().sharedMaterial = matFoliage;

        var crownTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crownTop.name = "Canopy_Top";
        crownTop.transform.SetParent(treeRoot.transform);
        crownTop.transform.localPosition = new Vector3(0f, 5.0f, 0f);
        crownTop.transform.localScale = new Vector3(3.6f, 2.2f, 3.6f);
        crownTop.GetComponent<Renderer>().sharedMaterial = matFoliage;

        var crownEast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crownEast.name = "Canopy_East";
        crownEast.transform.SetParent(treeRoot.transform);
        crownEast.transform.localPosition = new Vector3(1.2f, 3.8f, 0f);
        crownEast.transform.localScale = new Vector3(3.2f, 2.5f, 3.2f);
        crownEast.GetComponent<Renderer>().sharedMaterial = matFoliage;

        var crownWest = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crownWest.name = "Canopy_West";
        crownWest.transform.SetParent(treeRoot.transform);
        crownWest.transform.localPosition = new Vector3(-1.2f, 3.8f, 0f);
        crownWest.transform.localScale = new Vector3(3.2f, 2.5f, 3.2f);
        crownWest.GetComponent<Renderer>().sharedMaterial = matFoliage;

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

        // Main walking mall extends from X = -40m (Clock Tower roundabout opening) to X = -320m (past Hotel Africa)
        float startX = -40f;
        float endX = -320f;
        float length = Mathf.Abs(endX - startX);
        float centerX = (startX + endX) * 0.5f;
        float promenadeWidth = 15.5f;

        // Paved Walkway slab
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = "Promenade_PavedSlab";
        slab.transform.SetParent(promenadeRoot.transform);
        slab.transform.localPosition = new Vector3(centerX, 0.08f, 0f);
        slab.transform.localScale = new Vector3(length, 0.16f, promenadeWidth);
        slab.GetComponent<Renderer>().sharedMaterial = matPavement;

        // Curbs (North edge and South edge)
        var curbNorth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        curbNorth.name = "Curb_North";
        curbNorth.transform.SetParent(promenadeRoot.transform);
        curbNorth.transform.localPosition = new Vector3(centerX, 0.12f, (promenadeWidth * 0.5f) + 0.15f);
        curbNorth.transform.localScale = new Vector3(length, 0.24f, 0.35f);
        curbNorth.GetComponent<Renderer>().sharedMaterial = matCurb;

        var curbSouth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        curbSouth.name = "Curb_South";
        curbSouth.transform.SetParent(promenadeRoot.transform);
        curbSouth.transform.localPosition = new Vector3(centerX, 0.12f, (-promenadeWidth * 0.5f) - 0.15f);
        curbSouth.transform.localScale = new Vector3(length, 0.24f, 0.35f);
        curbSouth.GetComponent<Renderer>().sharedMaterial = matCurb;

        // Planter Beds and Ficus Trees in 2 parallel rows flanking the central walk
        // Row Z = +5.2m (North side) and Z = -5.2m (South side)
        float treeSpacing = 9.2f;
        float treeStartX = -68f; // Behind the memorial plaza
        float treeEndX = -315f;

        var treesRoot = new GameObject("Ficus_Trees_DoubleAvenue");
        treesRoot.transform.SetParent(promenadeRoot.transform);

        var plantersRoot = new GameObject("Tree_Planter_Beds");
        plantersRoot.transform.SetParent(promenadeRoot.transform);

        for (float x = treeStartX; x >= treeEndX; x -= treeSpacing)
        {
            // North Tree and Planter
            CreateTreeWithPlanter(new Vector3(x, 0.15f, 5.2f), plantersRoot.transform, treesRoot.transform, matSoil, matFence, ficusPrefab);

            // South Tree and Planter
            CreateTreeWithPlanter(new Vector3(x, 0.15f, -5.2f), plantersRoot.transform, treesRoot.transform, matSoil, matFence, ficusPrefab);
        }
    }

    private static void CreateTreeWithPlanter(Vector3 pos, Transform planterParent, Transform treeParent, Material matSoil, Material matFence, GameObject ficusPrefab)
    {
        // Soil bed
        var planter = GameObject.CreatePrimitive(PrimitiveType.Cube);
        planter.name = "PlanterSoil";
        planter.transform.SetParent(planterParent);
        planter.transform.position = new Vector3(pos.x, pos.y + 0.02f, pos.z);
        planter.transform.localScale = new Vector3(6.5f, 0.05f, 2.6f);
        planter.GetComponent<Renderer>().sharedMaterial = matSoil;

        // Low protective green fence border around the bed
        var fenceN = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fenceN.name = "Fence_Border";
        fenceN.transform.SetParent(planterParent);
        fenceN.transform.position = new Vector3(pos.x, pos.y + 0.18f, pos.z + 1.35f);
        fenceN.transform.localScale = new Vector3(6.6f, 0.35f, 0.08f);
        fenceN.GetComponent<Renderer>().sharedMaterial = matFence;

        var fenceS = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fenceS.name = "Fence_Border";
        fenceS.transform.SetParent(planterParent);
        fenceS.transform.position = new Vector3(pos.x, pos.y + 0.18f, pos.z - 1.35f);
        fenceS.transform.localScale = new Vector3(6.6f, 0.35f, 0.08f);
        fenceS.GetComponent<Renderer>().sharedMaterial = matFence;

        // Tree
        var tree = (GameObject)PrefabUtility.InstantiatePrefab(ficusPrefab, treeParent);
        tree.transform.position = pos;
        // Subtle random rotation for natural foliage variety
        float rot = Mathf.Sin(pos.x * 0.4f) * 180f;
        tree.transform.rotation = Quaternion.Euler(0f, rot, 0f);
    }

    private static void BuildStreetFurniture(Transform parent, Material matLamp, Material matBench, Material matUmbrella)
    {
        var furnitureRoot = new GameObject("Street_Furniture");
        furnitureRoot.transform.SetParent(parent);

        // Parisian curved street lamp posts placed every 24 meters along the promenade
        for (float x = -48f; x >= -315f; x -= 22f)
        {
            CreateLampPost(new Vector3(x, 0.15f, 7.2f), furnitureRoot.transform, matLamp);
            CreateLampPost(new Vector3(x, 0.15f, -7.2f), furnitureRoot.transform, matLamp);

            // Benches nestled between tree planters
            CreateBench(new Vector3(x - 5f, 0.15f, 3.4f), furnitureRoot.transform, matBench, 0f);
            CreateBench(new Vector3(x - 5f, 0.15f, -3.4f), furnitureRoot.transform, matBench, 180f);
        }

        // Sidewalk cafe terraces along the North side (Bourguiba cafes with green umbrellas)
        var cafeRoot = new GameObject("Cafe_Terraces");
        cafeRoot.transform.SetParent(furnitureRoot.transform);

        float[] cafePositionsX = new float[] { -85f, -115f, -150f, -190f };
        foreach (float cx in cafePositionsX)
        {
            for (int r = 0; r < 3; r++)
            {
                var umb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                umb.name = "Cafe_Umbrella";
                umb.transform.SetParent(cafeRoot.transform);
                umb.transform.position = new Vector3(cx + (r * 3.5f), 1.8f, 13.5f);
                umb.transform.localScale = new Vector3(2.8f, 0.15f, 2.8f);
                umb.GetComponent<Renderer>().sharedMaterial = matUmbrella;

                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Umbrella_Pole";
                pole.transform.SetParent(cafeRoot.transform);
                pole.transform.position = new Vector3(cx + (r * 3.5f), 0.9f, 13.5f);
                pole.transform.localScale = new Vector3(0.08f, 0.9f, 0.08f);
                pole.GetComponent<Renderer>().sharedMaterial = matBench;
            }
        }
    }

    private static void CreateLampPost(Vector3 pos, Transform parent, Material matLamp)
    {
        var lampObj = new GameObject("Parisian_LampPost");
        lampObj.transform.SetParent(parent);
        lampObj.transform.position = pos;

        // Base & Column
        var column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        column.name = "Column";
        column.transform.SetParent(lampObj.transform);
        column.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        column.transform.localScale = new Vector3(0.25f, 2.6f, 0.25f);
        column.GetComponent<Renderer>().sharedMaterial = matLamp;

        // Curved arm arching inward toward promenade
        float inwardZ = (pos.z > 0f) ? -0.7f : 0.7f;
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

    private static void CreateBench(Vector3 pos, Transform parent, Material matBench, float rotY)
    {
        var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bench.name = "Boulevard_Bench";
        bench.transform.SetParent(parent);
        bench.transform.position = new Vector3(pos.x, pos.y + 0.35f, pos.z);
        bench.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        bench.transform.localScale = new Vector3(2.2f, 0.45f, 0.65f);
        bench.GetComponent<Renderer>().sharedMaterial = matBench;
    }

    private static void BuildTunisianBunting(Transform parent, Material matRed, Material matWhite)
    {
        var buntingRoot = new GameObject("Tunisian_Flag_Bunting");
        buntingRoot.transform.SetParent(parent);

        // Strings crisscross across the promenade every 18 meters from X = -45m to X = -280m
        for (float x = -45f; x >= -280f; x -= 18f)
        {
            var cable = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cable.name = "Bunting_Cable";
            cable.transform.SetParent(buntingRoot.transform);
            cable.transform.position = new Vector3(x, 5.3f, 0f);
            cable.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cable.transform.localScale = new Vector3(0.04f, 7.5f, 0.04f);
            cable.GetComponent<Renderer>().sharedMaterial = matRed;

            // Hang 10 alternating red and white pennants along each cross cable
            for (int p = 0; p < 10; p++)
            {
                float flagZ = -6.5f + (p * 1.45f);
                var flag = GameObject.CreatePrimitive(PrimitiveType.Quad);
                flag.name = "Flag_Pennant";
                flag.transform.SetParent(buntingRoot.transform);
                // Slight droop toward the middle
                float sag = Mathf.Cos((flagZ / 7.5f) * Mathf.PI * 0.5f) * 0.6f;
                flag.transform.position = new Vector3(x, 5.1f - sag, flagZ);
                flag.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                flag.transform.localScale = new Vector3(0.65f, 0.5f, 1f);
                flag.GetComponent<Renderer>().sharedMaterial = (p % 2 == 0) ? matRed : matWhite;
            }
        }
    }

    private static void BuildLandmarkBuildings(Transform parent, Material matAfricaGlass, Material matAfricaFins, Material matMinistry)
    {
        var landmarksRoot = new GameObject("Avenue_Landmark_Buildings");
        landmarksRoot.transform.SetParent(parent);

        // 1. Hotel Africa Skyscraper (Iconic 22-story dark blue tower visible in background)
        // Position: X = -255m, Z = -42m (South side of Bourguiba)
        var hotelAfrica = new GameObject("Hotel_Africa_Tower");
        hotelAfrica.transform.SetParent(landmarksRoot.transform);
        hotelAfrica.transform.position = new Vector3(-255f, 0f, -42f);

        // Main glass tower shaft (height 72m, 22 floors)
        var towerBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
        towerBody.name = "Tower_CurtainWall";
        towerBody.transform.SetParent(hotelAfrica.transform);
        towerBody.transform.localPosition = new Vector3(0f, 36f, 0f);
        towerBody.transform.localScale = new Vector3(26f, 72f, 18f);
        towerBody.GetComponent<Renderer>().sharedMaterial = matAfricaGlass;

        // White vertical structural ribs along the facade
        for (int f = -4; f <= 4; f++)
        {
            var finN = GameObject.CreatePrimitive(PrimitiveType.Cube);
            finN.name = "Vertical_Fin_North";
            finN.transform.SetParent(hotelAfrica.transform);
            finN.transform.localPosition = new Vector3(f * 2.8f, 36f, 9.2f);
            finN.transform.localScale = new Vector3(0.35f, 72f, 0.6f);
            finN.GetComponent<Renderer>().sharedMaterial = matAfricaFins;
        }

        // Rooftop Penthouse and Antenna
        var roofScreen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roofScreen.name = "Roof_Penthouse";
        roofScreen.transform.SetParent(hotelAfrica.transform);
        roofScreen.transform.localPosition = new Vector3(0f, 74f, 0f);
        roofScreen.transform.localScale = new Vector3(20f, 4f, 14f);
        roofScreen.GetComponent<Renderer>().sharedMaterial = matAfricaFins;

        var antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        antenna.name = "Communications_Antenna";
        antenna.transform.SetParent(hotelAfrica.transform);
        antenna.transform.localPosition = new Vector3(0f, 82f, 0f);
        antenna.transform.localScale = new Vector3(0.4f, 6f, 0.4f);
        antenna.GetComponent<Renderer>().sharedMaterial = matAfricaFins;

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
}
