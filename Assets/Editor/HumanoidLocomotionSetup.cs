using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// Imports the CC0 humanoid and builds the locomotion controller on the Player.
public static class HumanoidLocomotionSetup
{
    public const string FbxPath = "Assets/Characters/Quaternius/AnimationLibrary_Unity_Standard.fbx";
    public const string ControllerPath = "Assets/Characters/PlayerLocomotion.controller";

    [MenuItem("Tunisia/Setup Humanoid Locomotion")]
    public static void SetupFromMenu()
    {
        var report = Setup();
        Debug.Log(report);
    }

    public static string Setup()
    {
        if (!File.Exists(FbxPath))
            return "Missing " + FbxPath;

        ConfigureImporter();
        var clips = LoadClips();
        var controller = BuildController(clips);
        string placed = PlaceOnPlayer(controller);
        AssetDatabase.SaveAssets();
        return placed + " Clips: " + string.Join(", ", clips.Select(c => c.name));
    }

    static void ConfigureImporter()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.globalScale = 1f;

        var clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.clipAnimations;
        foreach (var clip in clips)
        {
            bool loop = clip.name.Contains("Loop") || clip.name.Contains("Idle");
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = false;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static AnimationClip[] LoadClips()
    {
        return AssetDatabase.LoadAllAssetsAtPath(FbxPath)
            .OfType<AnimationClip>()
            .Where(c => c != null && !c.name.StartsWith("__preview"))
            .ToArray();
    }

    static AnimationClip Find(AnimationClip[] clips, params string[] names)
    {
        foreach (var name in names)
        {
            var exact = clips.FirstOrDefault(c => c.name == name || c.name.EndsWith("|" + name, System.StringComparison.Ordinal));
            if (exact != null) return exact;
        }
        foreach (var name in names)
        {
            var partial = clips.FirstOrDefault(c => c.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0);
            if (partial != null) return partial;
        }
        return null;
    }

    static AnimatorController BuildController(AnimationClip[] clips)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (existing != null) return existing;

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

        var idleClip = Find(clips, "Idle_Loop", "Idle");
        var walkClip = Find(clips, "Walk_Loop", "Walking");
        var jogClip = Find(clips, "Jog_Fwd_Loop", "Jog");
        var sprintClip = Find(clips, "Sprint_Loop", "Run");
        var jumpClip = Find(clips, "Jump_Start", "Jump");
        var fallClip = Find(clips, "Jump_Loop", "Fall");
        var landClip = Find(clips, "Jump_Land", "Land");

        var machine = controller.layers[0].stateMachine;

        var idle = machine.AddState("Idle", new Vector3(0, 0, 0));
        idle.motion = idleClip;

        var loco = machine.AddState("Locomotion", new Vector3(280, 0, 0));
        loco.motion = BuildBlendTree(controller, walkClip, jogClip, sprintClip);

        var jump = machine.AddState("Jump", new Vector3(0, 120, 0));
        jump.motion = jumpClip;

        var fall = machine.AddState("Fall", new Vector3(280, 120, 0));
        fall.motion = fallClip != null ? fallClip : jumpClip;

        var land = machine.AddState("Land", new Vector3(140, 220, 0));
        land.motion = landClip != null ? landClip : idleClip;

        machine.defaultState = idle;

        var toLoco = idle.AddTransition(loco);
        toLoco.hasExitTime = false;
        toLoco.duration = 0.15f;
        toLoco.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
        toLoco.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        var toIdle = loco.AddTransition(idle);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.18f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
        toIdle.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        var idleToFall = idle.AddTransition(fall);
        idleToFall.hasExitTime = false;
        idleToFall.duration = 0.1f;
        idleToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

        var locoToFall = loco.AddTransition(fall);
        locoToFall.hasExitTime = false;
        locoToFall.duration = 0.1f;
        locoToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

        var anyJump = machine.AddAnyStateTransition(jump);
        anyJump.hasExitTime = false;
        anyJump.duration = 0.05f;
        anyJump.canTransitionToSelf = false;
        anyJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        var jumpToFall = jump.AddTransition(fall);
        jumpToFall.hasExitTime = true;
        jumpToFall.exitTime = 0.75f;
        jumpToFall.duration = 0.08f;
        jumpToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

        var jumpToLand = jump.AddTransition(land);
        jumpToLand.hasExitTime = true;
        jumpToLand.exitTime = 0.55f;
        jumpToLand.duration = 0.05f;
        jumpToLand.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        var fallToLand = fall.AddTransition(land);
        fallToLand.hasExitTime = false;
        fallToLand.duration = 0.05f;
        fallToLand.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        var landToIdle = land.AddTransition(idle);
        landToIdle.hasExitTime = true;
        landToIdle.exitTime = 0.75f;
        landToIdle.duration = 0.12f;
        landToIdle.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");

        var landToLoco = land.AddTransition(loco);
        landToLoco.hasExitTime = true;
        landToLoco.exitTime = 0.45f;
        landToLoco.duration = 0.1f;
        landToLoco.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static BlendTree BuildBlendTree(AnimatorController controller, AnimationClip walk, AnimationClip jog, AnimationClip sprint)
    {
        var tree = new BlendTree
        {
            name = "Locomotion",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };
        if (walk != null) tree.AddChild(walk, 1.6f);
        if (jog != null) tree.AddChild(jog, 4.2f);
        if (sprint != null) tree.AddChild(sprint, 6.5f);
        else if (jog != null) tree.AddChild(jog, 6.5f);
        AssetDatabase.AddObjectToAsset(tree, controller);
        return tree;
    }

    static string PlaceOnPlayer(RuntimeAnimatorController controller)
    {
        var player = GameObject.Find("Player");
        if (player == null) return "Player was not in the open scene.";

        var mover = player.GetComponent<ThirdPersonPlayer>();
        if (mover != null)
        {
            mover.walkSpeed = 1.6f;
            mover.runSpeed = 4.2f;
            mover.turboSpeed = 6.5f;
            mover.acceleration = 10f;
            mover.deceleration = 14f;
            mover.turnSmoothTime = 0.1f;
            mover.jumpHeight = 1.35f;
            EditorUtility.SetDirty(mover);
        }

        var procedural = player.GetComponent<ProceduralCharacterAnimator>();
        if (procedural != null)
        {
            procedural.enabled = false;
            EditorUtility.SetDirty(procedural);
        }

        var celebrity = player.transform.Find("Celebrity_OnsJabeur");
        if (celebrity != null) celebrity.gameObject.SetActive(false);

        var old = player.transform.Find(HumanoidLocomotion.AvatarChildName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var avatar = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        avatar.name = HumanoidLocomotion.AvatarChildName;
        avatar.transform.SetParent(player.transform, false);

        var animator = avatar.GetComponent<Animator>();
        if (animator == null) animator = avatar.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        FitToCharacterController(player, avatar);

        var locomotion = player.GetComponent<HumanoidLocomotion>();
        if (locomotion == null) locomotion = player.AddComponent<HumanoidLocomotion>();
        locomotion.animator = animator;
        EditorUtility.SetDirty(locomotion);
        EditorUtility.SetDirty(player);

        var renderers = avatar.GetComponentsInChildren<Renderer>();
        return "Placed humanoid on Player. Renderers: " + renderers.Length + ". Height local Y " + avatar.transform.localPosition.y.ToString("0.00");
    }

    static void FitToCharacterController(GameObject player, GameObject avatar)
    {
        var cc = player.GetComponent<CharacterController>();
        float feetLocalY = -0.9f;
        if (cc != null) feetLocalY = cc.center.y - cc.height * 0.5f;

        avatar.transform.localRotation = Quaternion.identity;
        avatar.transform.localScale = Vector3.one;
        avatar.transform.localPosition = new Vector3(0f, feetLocalY, 0f);

        var renderers = avatar.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float height = bounds.size.y;
        if (height < 0.2f || height > 3.5f)
        {
            float scale = 1.75f / Mathf.Max(height, 0.01f);
            avatar.transform.localScale = Vector3.one * scale;
        }

        // Recompute after scale so the feet sit on the controller bottom.
        renderers = avatar.GetComponentsInChildren<Renderer>();
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float footDelta = bounds.min.y - (player.transform.position.y + feetLocalY);
        avatar.transform.position -= new Vector3(0f, footDelta, 0f);
    }
}
