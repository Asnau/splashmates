using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Refine only owned generic assets, preserving GUIDs and licensed source assets.
public static class AvatarCrouchTools
{
    [MenuItem("Tools/Splat/Fix bundled crouch animation")]
    public static void BakeBundled()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode first.");
        var definition = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(AvatarSetupTools.BundledDefinition);
        if (definition == null || definition.targetPrefab == null) throw new InvalidOperationException("Prepared avatar missing.");
        string prefabPath = AssetDatabase.GetAssetPath(definition.targetPrefab);
        if (!Owned(prefabPath)) throw new InvalidOperationException("Only owned generic assets can be refined.");
        var target = definition.targetPrefab.GetComponent<AvatarTarget>();
        var controller = (AnimatorController)target.VisualAnimator.runtimeAnimatorController;
        if (!Owned(AssetDatabase.GetAssetPath(controller))) throw new InvalidOperationException("Unowned controller.");
        var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToArray();
        var idle = (AnimationClip)states.Single(s => s.name == "Idle").motion;
        foreach (string name in new[] { "TelegraphDodge", "Dodge", "Recover", "HitReact" })
        {
            var state = states.Single(s => s.name == name); AnimationClip clip;
            if (name == "Recover")
            {
                string path = Path.GetDirectoryName(AssetDatabase.GetAssetPath(idle)).Replace('\\', '/') + "/SplatCrouchRecovery.anim";
                clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = UnityEngine.Object.Instantiate(idle); AssetDatabase.CreateAsset(clip, path); }
                state.motion = clip;
            }
            else clip = (AnimationClip)state.motion;
            if (clip == idle || !Owned(AssetDatabase.GetAssetPath(clip))) throw new InvalidOperationException("Unowned/shared pose clip.");
            string clipName = name == "Recover" ? "SplatCrouchRecovery" : clip.name;
            // The valid idle body-height/leg base supports the coordinated procedural crouch.
            // Do not retain the old extracted locked-knee pose and its incorrect body height.
            EditorUtility.CopySerialized(idle, clip); clip.name = clipName; EditorUtility.SetDirty(clip);
            state.mirrorParameterActive = false; state.mirror = false; state.iKOnFeet = false; EditorUtility.SetDirty(state);
        }
        EditorUtility.SetDirty(controller);
        GameObject editable = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var avatar = editable.GetComponent<AvatarTarget>(); var serialized = new SerializedObject(avatar);
            Animator animator = avatar.VisualAnimator;
            string[] fields = { "leftUpperLeg", "leftLowerLeg", "leftFoot", "rightUpperLeg", "rightLowerLeg", "rightFoot" };
            string[] bones = { "Bip01 L Thigh", "Bip01 L Calf", "Bip01 L Foot", "Bip01 R Thigh", "Bip01 R Calf", "Bip01 R Foot" };
            Transform[] hierarchy = animator.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < fields.Length; i++) serialized.FindProperty(fields[i]).objectReferenceValue = hierarchy.Single(t => t.name == bones[i]);
            var regions = avatar.GetComponentsInChildren<AvatarHitRegion>(true);
            serialized.FindProperty("headCollider").objectReferenceValue = regions.Single(r => r.name == "HeadHitbox").GetComponent<SphereCollider>();
            serialized.FindProperty("bodyCollider").objectReferenceValue = regions.Single(r => r.name == "BodyHitbox").GetComponent<CapsuleCollider>();
            serialized.FindProperty("legsCollider").objectReferenceValue = regions.Single(r => r.name == "LegsHitbox").GetComponent<CapsuleCollider>();
            serialized.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(editable, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(editable); }
        definition.assetProvenance = "Microsoft Rocketbox, MIT; pinned 0943055db6ec570bcef9f2c8b41c9e5467c808f9. Idle/walk-derived Humanoid bases; Splat procedural planted-leg crouch and arm guard/reactions.";
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssets();
        Debug.Log("Prepared grounded animation base and explicit leg/proxy references for coordinated two-leg crouch.");
    }
    private static bool Owned(string path) => path.StartsWith("Assets/_Project/Avatars/Prepared/", StringComparison.Ordinal) ||
        path.StartsWith("Assets/_Project/Avatars/Generated/", StringComparison.Ordinal);
}
