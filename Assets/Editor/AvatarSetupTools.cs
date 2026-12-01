using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public sealed class AvatarSetupTools : EditorWindow
{
    private GameObject model;
    private AnimationClip idle, move, telegraph, dodge, hit;
    private string provenance = "";
    private bool rights;
    private const string Generated = "Assets/_Project/Avatars/Generated";
    public const string BundledDefinition = "Assets/_Project/Avatars/GenericAvatarDefinition.asset";

    [InitializeOnLoadMethod]
    private static void RegisterPendingPreparation()
    {
        EditorApplication.update -= RunPendingPreparation;
        EditorApplication.update += RunPendingPreparation;
    }
    private static void RunPendingPreparation()
    {
        const string request = "Builds/Validation/AvatarPreparePending.txt";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try
        {
            PrepareBundledGeneric();
            File.WriteAllText("Builds/Validation/AvatarPreparationStatus.txt", "Completed licensed generic avatar preparation; native preview/gameplay approval pending.");
        }
        catch (Exception exception)
        {
            File.WriteAllText("Builds/Validation/AvatarPreparationStatus.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Tools/Splat/Avatar setup")]
    public static void Open() => GetWindow<AvatarSetupTools>("Avatar setup");
    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Use a licensed Humanoid model and clips. Original photo and source assets are preserved. Generated setup still needs visual/animation review.", MessageType.Info);
        model = (GameObject)EditorGUILayout.ObjectField("Humanoid model", model, typeof(GameObject), false);
        idle = Clip("Idle", idle); move = Clip("Lateral movement", move); telegraph = Clip("Telegraph", telegraph);
        dodge = Clip("Dodge", dodge); hit = Clip("Hit reaction", hit);
        provenance = EditorGUILayout.TextField("Source / license", provenance);
        rights = EditorGUILayout.Toggle("Usage rights confirmed", rights);
        if (GUILayout.Button("Create avatar target assets"))
        {
            try { Build(model, idle, move, telegraph, dodge, hit, provenance, rights); }
            catch (Exception exception) { Debug.LogException(exception); }
        }
    }
    private static AnimationClip Clip(string label, AnimationClip value) =>
        (AnimationClip)EditorGUILayout.ObjectField(label, value, typeof(AnimationClip), false);

    [MenuItem("Tools/Splat/Prepare bundled generic avatar")]
    public static void PrepareBundledGeneric()
    {
        const string source = "Assets/ThirdParty/Rocketbox/";
        if (!File.Exists(source + "LICENSE.md")) throw new InvalidOperationException("Download the licensed subset with Tests/FetchRocketboxAssets.ps1 first.");
        foreach (string path in new[] { source + "Models/Male_Adult_01.fbx", source + "Animations/Idle.fbx", source + "Animations/Walk.fbx" })
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(source + "Models/Male_Adult_01.fbx");
        AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(source + "Animations/Idle.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
        AnimationClip walk = AssetDatabase.LoadAllAssetsAtPath(source + "Animations/Walk.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
        EnsureFolder(Generated);
        AnimationClip tell = MakePose("Telegraph", .25f, -.12f, .08f);
        AnimationClip dodge = MakePose("Dodge", .35f, -.3f, .2f);
        AnimationClip hit = MakePose("HitReact", .28f, .28f, -.12f);
        Build(model, idle, walk, tell, dodge, hit,
            "Microsoft Rocketbox, MIT; pinned 0943055db6ec570bcef9f2c8b41c9e5467c808f9. Original idle/walk; Splat-authored muscle-pose tell/dodge/reaction clips.", true);
        string created = File.ReadAllText("Builds/Validation/AvatarSetup.txt");
        var prepared = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(created);
        var bundled = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(BundledDefinition);
        if (bundled != null)
        {
            bundled.targetPrefab = prepared.targetPrefab; bundled.assetProvenance = prepared.assetProvenance;
            bundled.usageRightsConfirmed = true; EditorUtility.SetDirty(bundled); AssetDatabase.SaveAssets();
        }
        RefineBundledPoses();
    }

    public static void RefineBundledPoses()
    {
        var definition = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(BundledDefinition);
        if (definition == null || definition.targetPrefab == null) throw new InvalidOperationException("Prepare the generic avatar first.");
        string prefabPath = AssetDatabase.GetAssetPath(definition.targetPrefab);
        GameObject editable = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            AvatarTarget target = editable.GetComponent<AvatarTarget>();
            WirePoseBones(target, target.VisualAnimator);
            PrefabUtility.SaveAsPrefabAsset(editable, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(editable); }
        var controller = (AnimatorController)definition.targetPrefab.GetComponent<AvatarTarget>().VisualAnimator.runtimeAnimatorController;
        var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToArray();
        AnimationClip idle = RelaxedCopy("Idle", "SplatRelaxedIdle");
        AnimationClip walk = RelaxedCopy("Walk", "SplatRelaxedWalk");
        states.First(s => s.name == "Idle").motion = idle;
        states.First(s => s.name == "Recover").motion = idle;
        states.First(s => s.name == "Traverse").motion = walk;
        EditorUtility.SetDirty(controller);
        GameObject preview = Instantiate(definition.targetPrefab); preview.hideFlags = HideFlags.HideAndDontSave; preview.SetActive(true);
        try
        {
            Animator animator = preview.GetComponent<AvatarTarget>().VisualAnimator;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.Rebind(); animator.SetInteger("MotionState", -1);
            animator.Play("Idle", 0, .4f); animator.Update(.02f);
            var pose = new HumanPose();
            using (var handler = new HumanPoseHandler(animator.avatar, animator.transform)) handler.GetHumanPose(ref pose);
            EditorCurveBinding[] roots = AnimationUtility.GetCurveBindings(idle).Where(b => b.type == typeof(Animator) &&
                (b.propertyName.StartsWith("RootT.") || b.propertyName.StartsWith("RootQ."))).ToArray();
            if (!roots.Any(b => b.propertyName == "RootT.y")) throw new InvalidOperationException("Idle clip has no Humanoid root-height curve; inspect the animation import.");
            foreach (string name in new[] { "TelegraphDodge", "Dodge", "HitReact" })
            {
                AnimationClip clip = (AnimationClip)states.First(s => s.name == name).motion;
                if (!AssetDatabase.GetAssetPath(clip).StartsWith(Generated + "/", StringComparison.Ordinal) &&
                    !AssetDatabase.GetAssetPath(clip).StartsWith("Assets/_Project/Avatars/Prepared/", StringComparison.Ordinal))
                    throw new InvalidOperationException("Refinement is limited to owned generated pose clips.");
                float duration = name == "TelegraphDodge" ? .25f : name == "Dodge" ? .35f : .28f;
                float lean = name == "HitReact" ? .28f : name == "Dodge" ? -.3f : -.12f;
                for (int i = 0; i < HumanTrait.MuscleName.Length; i++)
                {
                    string muscle = HumanTrait.MuscleName[i]; float basis = pose.muscles[i];
                    float delta = muscle == "Spine Front-Back" ? lean : muscle == "Spine Left-Right" ? Math.Abs(lean) * .6f :
                        muscle.Contains("Lower Leg Stretch") ? -.08f : 0f;
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle),
                        new AnimationCurve(new Keyframe(0f, basis), new Keyframe(duration * .4f, Mathf.Clamp(basis + delta, -1f, 1f)), new Keyframe(duration, basis)));
                }
                foreach (EditorCurveBinding binding in roots)
                {
                    float value = AnimationUtility.GetEditorCurve(idle, binding).Evaluate(idle.length * .4f);
                    AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, duration, value));
                }
                EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds/Validation");
            File.WriteAllText("Builds/Validation/AvatarPoseRefinement.txt", "Retained idle muscle baseline and Humanoid root curves: " +
                string.Join(", ", roots.Select(b => b.propertyName)));
        }
        finally { DestroyImmediate(preview); }
        AvatarCrouchTools.BakeBundled();
    }

    public static void ReimportAndRefine()
    {
        foreach (string path in new[] { "Models/Male_Adult_01.fbx", "Animations/Idle.fbx", "Animations/Walk.fbx" })
            AssetDatabase.ImportAsset("Assets/ThirdParty/Rocketbox/" + path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        RefineBundledPoses();
    }

    private static AnimationClip RelaxedCopy(string file, string name)
    {
        AnimationClip source = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Rocketbox/Animations/" + file + ".fbx")
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        string path = Generated + "/" + name + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = Instantiate(source); AssetDatabase.CreateAsset(clip, path); }
        else EditorUtility.CopySerialized(source, clip);
        clip.name = name;
        foreach (string side in new[] { "Left", "Right" })
        {
            var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), side + " Arm Down-Up");
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding) ?? AnimationCurve.Constant(0f, source.length, 0f);
            Keyframe[] keys = curve.keys;
            for (int i = 0; i < keys.Length; i++) keys[i].value = Mathf.Clamp(keys[i].value - .35f, -1f, 1f);
            curve.keys = keys; AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
        EditorUtility.SetDirty(clip); return clip;
    }

    private static AnimationClip MakePose(string name, float duration, float spine, float knees)
    {
        var clip = new AnimationClip { name = name, frameRate = 30f };
        foreach (string muscle in HumanTrait.MuscleName)
        {
            float value = muscle == "Spine Front-Back" ? spine : muscle.Contains("Lower Leg Stretch") ? -Math.Abs(knees) :
                muscle == "Spine Left-Right" ? Math.Abs(spine) * .6f : 0f;
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle),
                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(duration * .4f, value), new Keyframe(duration, 0f)));
        }
        string path = AssetDatabase.GenerateUniqueAssetPath(Generated + "/" + name + ".anim");
        AssetDatabase.CreateAsset(clip, path); return clip;
    }

    private static void Build(GameObject source, AnimationClip idle, AnimationClip move, AnimationClip tell, AnimationClip dodge, AnimationClip hit,
        string provenance, bool rights)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode before creating avatar assets.");
        if (source == null || !AssetDatabase.Contains(source) || !rights || string.IsNullOrWhiteSpace(provenance) ||
            new[] { idle, move, tell, dodge, hit }.Any(c => c == null)) throw new InvalidOperationException("Assign a model, all five clips, and source/license confirmation.");
        Animator sourceAnimator = source.GetComponentInChildren<Animator>(true);
        if (sourceAnimator == null || sourceAnimator.avatar == null || !sourceAnimator.avatar.isValid || !sourceAnimator.avatar.isHuman)
            throw new InvalidOperationException("Model needs a valid Humanoid rig. Review the FBX Rig tab and Configure pose before building.");
        EnsureFolder(Generated);
        string folder = AssetDatabase.GenerateUniqueAssetPath(Generated + "/GenericAvatar"); EnsureFolder(folder);
        string controllerPath = folder + "/Avatar.controller";
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("MotionState", AnimatorControllerParameterType.Int);
        controller.AddParameter("DodgeDirection", AnimatorControllerParameterType.Float);
        controller.AddParameter("MirrorDodge", AnimatorControllerParameterType.Bool);
        var stateMachine = controller.layers[0].stateMachine;
        string[] names = { "Idle", "Traverse", "TelegraphDodge", "Dodge", "Recover", "HitReact" };
        AnimationClip[] clips = { idle, move, tell, dodge, idle, hit };
        for (int i = 0; i < names.Length; i++)
        {
            AnimatorState state = stateMachine.AddState(names[i]); state.motion = clips[i];
            if (names[i] == "TelegraphDodge" || names[i] == "Dodge")
            { state.mirrorParameter = "MirrorDodge"; state.mirrorParameterActive = true; }
            if (i == 0) stateMachine.defaultState = state;
            var transition = stateMachine.AddAnyStateTransition(state);
            transition.hasExitTime = false; transition.hasFixedDuration = true; transition.duration = .06f;
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.Equals, i - 1, "MotionState");
        }
        var root = new GameObject("AvatarTarget"); root.SetActive(false);
        try
        {
            Rigidbody body = root.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            root.AddComponent<MovingTarget>(); AvatarTarget target = root.AddComponent<AvatarTarget>();
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            visual.name = "Visual";
            visual.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up) * visual.transform.localRotation;
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
                if (!renderer.gameObject.activeInHierarchy && !renderer.gameObject.activeSelf) DestroyImmediate(renderer);
            Animator animator = visual.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.activeSelf).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("Avatar contains no active renderers.");
            Bounds bounds = renderers[0].bounds; foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < .1f) throw new InvalidOperationException("Avatar renderer bounds are invalid; inspect the imported mesh before normalizing scale.");
            float scale = AvatarTarget.PreparedHeight / Mathf.Max(.01f, bounds.size.y);
            visual.transform.localScale *= scale;
            visual.transform.localPosition = new Vector3(-bounds.center.x * scale, -1.2f - bounds.min.y * scale, -bounds.center.z * scale);
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true)) DestroyImmediate(collider);
            Region(root.transform, "Head", .85f, .48f, .24f, true);
            Region(root.transform, "Body", -.05f, 1.55f, .38f, false);
            Region(root.transform, "Legs", -.8f, .75f, .3f, false);
            var serialized = new SerializedObject(target);
            serialized.FindProperty("visualAnimator").objectReferenceValue = animator;
            serialized.FindProperty("particleTemplate").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_TomatoSplatterTemplate.mat");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            WirePoseBones(target, animator);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/AvatarTarget.prefab");
            var definition = CreateInstance<AvatarTargetDefinition>(); definition.targetPrefab = prefab;
            definition.assetProvenance = provenance; definition.usageRightsConfirmed = rights;
            AssetDatabase.CreateAsset(definition, folder + "/AvatarDefinition.asset"); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds/Validation");
            File.WriteAllText("Builds/Validation/AvatarSetup.txt", folder + "/AvatarDefinition.asset");
            File.WriteAllText("Builds/Validation/AvatarRigReport.txt", "Human rig: " + animator.avatar.isHuman +
                "\nHuman clips: " + string.Join(", ", new[] { idle, move, tell, dodge, hit }.Select(c => c.name + "=" + c.humanMotion)) +
                "\nRenderers: " + renderers.Length + "\nVertices: " + renderers.Sum(r => r is SkinnedMeshRenderer skin && skin.sharedMesh != null ? skin.sharedMesh.vertexCount : 0) +
                "\nMaterials: " + string.Join(", ", renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name + ":" + m.shader.name)));
            Selection.activeObject = definition;
            Debug.Log("Avatar assets created: " + folder + ". Assign the definition to Gameplay > TargetModeController; preview rig, materials, clips and hitboxes before acceptance.");
        }
        finally { DestroyImmediate(root); }
    }

    private static void Region(Transform parent, string name, float y, float height, float radius, bool sphere)
    {
        var region = new GameObject(name + "Hitbox"); region.transform.SetParent(parent, false); region.transform.localPosition = Vector3.up * y;
        if (sphere) region.AddComponent<SphereCollider>().radius = radius;
        else { CapsuleCollider capsule = region.AddComponent<CapsuleCollider>(); capsule.height = height; capsule.radius = radius; }
        region.AddComponent<ScoreTarget>(); region.AddComponent<AvatarHitRegion>();
    }
    private static void WirePoseBones(AvatarTarget target, Animator animator)
    {
        var serialized = new SerializedObject(target);
        string[] fields = { "chest", "hips", "head", "leftArm", "rightArm", "leftForearm", "rightForearm", "leftHand", "rightHand" };
        HumanBodyBones[] bones = { HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm,
            HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
        string[] bundledNames = { "Bip01 Spine1", "Bip01 Pelvis", "Bip01 Head", "Bip01 L UpperArm", "Bip01 R UpperArm",
            "Bip01 L Forearm", "Bip01 R Forearm", "Bip01 L Hand", "Bip01 R Hand" };
        Transform[] hierarchy = animator.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < fields.Length; i++)
        {
            Transform bone = animator.GetBoneTransform(bones[i]) ?? hierarchy.FirstOrDefault(t => t.name == bundledNames[i]);
            if (bone == null) throw new InvalidOperationException("Assign an exposed pose bone for " + fields[i] + "; rig preparation is incomplete.");
            serialized.FindProperty(fields[i]).objectReferenceValue = bone;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
