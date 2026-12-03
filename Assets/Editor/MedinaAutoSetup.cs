using UnityEditor;
using UnityEditor.SceneManagement;
using Tunisia.AI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tunisia.UI;

[InitializeOnLoad]
public static class MedinaAutoSetup
{
    static MedinaAutoSetup()
    {
        EditorApplication.delayCall += AutoCheckScene;
    }

    static void AutoCheckScene()
    {
        // Never touch the scene while entering/inside Play mode: this ran on every domain reload
        // and rebuilt the legacy Medina on top of the new city each time Play was pressed.
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        var activeScene = SceneManager.GetActiveScene();
        if (!activeScene.isLoaded) return;

        // The procedural Tunis centre-ville replaces the legacy MedinaCity blockout.
        if (FindIncludingInactive("TunisCentreVille") != null) return;

        bool needsSave = false;

        // GameObject.Find ignores inactive objects, so a deliberately disabled MedinaCity
        // used to look "missing" and got rebuilt. Search inactive objects too.
        if (FindIncludingInactive("MedinaCity") == null)
        {
            SetupCompleteScene(false);
            return;
        }

        // Ensure MapManager is present in existing scene
        if (GameObject.Find("MapManager") == null)
        {
            var mapGO = new GameObject("MapManager");
            var mapMgr = mapGO.AddComponent<MedinaMapManager>();
            var p = GameObject.FindWithTag("Player");
            mapMgr.player = p ? p.transform : null;
            mapMgr.builder = Object.FindAnyObjectByType<MedinaBuilder>();
            mapMgr.overpassJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/medina.json");
            Undo.RegisterCreatedObjectUndo(mapGO, "Add MapManager");
            needsSave = true;
        }

        if (needsSave)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("<color=green><b>[Medina]</b> MapManager auto-added to scene and saved!</color>");
        }
    }

    static GameObject FindIncludingInactive(string name)
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }

    [MenuItem("Medina/Setup Complete Scene", false, 0)]
    public static void SetupCompleteSceneMenu()
    {
        SetupCompleteScene(true);
    }

    public static void SetupCompleteScene(bool interactive)
    {
        // 1. Ensure MedinaCity exists
        var cityGO = GameObject.Find("MedinaCity");
        if (cityGO == null)
        {
            cityGO = new GameObject("MedinaCity");
            Undo.RegisterCreatedObjectUndo(cityGO, "Create MedinaCity");
        }

        var builder = cityGO.GetComponent<MedinaBuilder>();
        if (builder == null)
        {
            builder = Undo.AddComponent<MedinaBuilder>(cityGO);
        }

        // Assign medina.json
        var jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/medina.json");
        if (jsonAsset != null)
        {
            builder.overpassJson = jsonAsset;
        }

        // Build the city & navmesh
        builder.Build();

        // 2. Ensure Player exists
        var player = GameObject.Find("Player");
        if (player == null)
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.1f, 35f);
            player.transform.localScale = new Vector3(0.7f, 1.0f, 0.7f);

            var col = player.GetComponent<CapsuleCollider>();
            if (col) Object.DestroyImmediate(col);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0f, 0);

            player.AddComponent<ThirdPersonPlayer>();

            var rend = player.GetComponent<Renderer>();
            if (rend)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Diffuse");
                var playerMat = new Material(s) { name = "Player_Material" };
                if (playerMat.HasProperty("_BaseColor")) playerMat.SetColor("_BaseColor", new Color(0.15f, 0.45f, 0.75f));
                else if (playerMat.HasProperty("_Color")) playerMat.SetColor("_Color", new Color(0.15f, 0.45f, 0.75f));
                rend.sharedMaterial = playerMat;
            }

            Undo.RegisterCreatedObjectUndo(player, "Create Player");
        }

        // 3. Setup Camera
        var cam = Camera.main;
        if (cam != null && player != null)
        {
            var tp = player.GetComponent<ThirdPersonPlayer>();
            if (tp != null) tp.cam = cam.transform;
            cam.transform.position = player.transform.position + new Vector3(0, 2f, -4f);
            cam.transform.LookAt(player.transform.position + Vector3.up * 1.5f);
        }

        // 4. Ensure CrowdManager exists
        var crowdGO = GameObject.Find("CrowdManager");
        if (crowdGO == null)
        {
            crowdGO = new GameObject("CrowdManager");
            var crowd = crowdGO.AddComponent<PedestrianCrowd>();
            crowd.player = player ? player.transform : null;
            crowd.count = 45;
            Undo.RegisterCreatedObjectUndo(crowdGO, "Create CrowdManager");
        }

        // 5. Setup Lighting
        var light = Object.FindAnyObjectByType<Light>();
        if (light != null && light.type == LightType.Directional)
        {
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.color = new Color(1f, 0.95f, 0.88f);
            light.intensity = 1.2f;
        }

        // 6. Ensure MapManager exists
        var mapGO = GameObject.Find("MapManager");
        if (mapGO == null)
        {
            mapGO = new GameObject("MapManager");
            var mapMgr = mapGO.AddComponent<MedinaMapManager>();
            mapMgr.player = player ? player.transform : null;
            mapMgr.builder = builder;
            mapMgr.overpassJson = jsonAsset;
            Undo.RegisterCreatedObjectUndo(mapGO, "Create MapManager");
        }

        // Save scene
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("<color=green><b>[Medina]</b> Complete Scene Setup successfully generated and saved!</color>");
        if (interactive)
        {
            EditorUtility.DisplayDialog("Medina Setup", "Medina City, Player, Camera, Pedestrians, and In-Game Map are configured!\n\nPress PLAY to explore, and press TAB for the Map!", "Awesome!");
        }
    }
}
