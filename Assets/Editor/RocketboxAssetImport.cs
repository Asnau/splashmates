using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Scoped to our downloaded subset. Hierarchy corrections follow Microsoft's MIT-licensed import guidance.
public sealed class RocketboxAssetImport : AssetPostprocessor
{
    private bool Ours => assetPath.StartsWith("Assets/ThirdParty/Rocketbox/", StringComparison.Ordinal);
    private void OnPreprocessModel()
    {
        if (!Ours) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importCameras = false; importer.importLights = false;
        importer.importBlendShapes = false; importer.importAnimation = assetPath.Contains("/Animations/");
        var bones = new List<HumanBone>();
        Add(bones, "Hips", "Bip01 Pelvis"); Add(bones, "Spine", "Bip01 Spine");
        Add(bones, "Chest", "Bip01 Spine1"); Add(bones, "UpperChest", "Bip01 Spine2");
        Add(bones, "Neck", "Bip01 Neck"); Add(bones, "Head", "Bip01 Head");
        foreach (string side in new[] { "Left", "Right" })
        {
            string prefix = "Bip01 " + (side == "Left" ? "L " : "R ");
            Add(bones, side + "Shoulder", prefix + "Clavicle"); Add(bones, side + "UpperArm", prefix + "UpperArm");
            Add(bones, side + "LowerArm", prefix + "Forearm"); Add(bones, side + "Hand", prefix + "Hand");
            Add(bones, side + "UpperLeg", prefix + "Thigh"); Add(bones, side + "LowerLeg", prefix + "Calf");
            Add(bones, side + "Foot", prefix + "Foot"); Add(bones, side + "Toes", prefix + "Toe0");
        }
        HumanDescription human = importer.humanDescription;
        human.skeleton = Array.Empty<SkeletonBone>();
        human.human = bones.ToArray(); importer.humanDescription = human;
    }
    private static void Add(List<HumanBone> bones, string human, string bone) => bones.Add(new HumanBone {
        humanName = human, boneName = bone, limit = new HumanLimit { useDefaultValues = true } });

    private void OnPostprocessModel(GameObject root)
    {
        if (!Ours) return;
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform bone in transforms) bone.name = bone.name.Replace("Bip02", "Bip01");
        Transform pelvis = transforms.FirstOrDefault(t => t.name == "Bip01 Pelvis");
        Transform chest = transforms.FirstOrDefault(t => t.name == "Bip01 Spine2");
        if (pelvis == null || chest == null) return;
        foreach (string side in new[] { "L", "R" })
        {
            Transform thigh = transforms.FirstOrDefault(t => t.name == "Bip01 " + side + " Thigh");
            if (thigh != null) thigh.SetParent(pelvis, true);
            Transform shoulder = transforms.FirstOrDefault(t => t.name == "Bip01 " + side + " Clavicle");
            if (shoulder != null)
            {
                shoulder.SetParent(chest, true);
                // Upstream Rocketbox's Humanoid T-pose calibration (MIT); otherwise valid rigs can retain raised arms.
                shoulder.rotation = side == "L" ? new Quaternion(-.7215106f, 0f, 0f, .6924035f)
                    : new Quaternion(0f, -.6925546f, .721365f, 0f);
            }
            Transform arm = transforms.FirstOrDefault(t => t.name == "Bip01 " + side + " UpperArm");
            if (arm != null) arm.localRotation = Quaternion.identity;
        }
        string preferred = transforms.Any(t => t.name.ToLowerInvariant().Contains("lowpoly") && !t.name.ToLowerInvariant().Contains("ultralowpoly"))
            ? "lowpoly" : transforms.Any(t => t.name.ToLowerInvariant().Contains("midpoly")) ? "midpoly" : "hipoly";
        foreach (Transform node in transforms)
            if (node.name.IndexOf("poly", StringComparison.OrdinalIgnoreCase) >= 0)
                node.gameObject.SetActive(node.name.IndexOf(preferred, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    node.name.IndexOf("ultralowpoly", StringComparison.OrdinalIgnoreCase) < 0);
        // Material names are settled here; some import callbacks see a temporary material name.
        foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach(Material material in renderer.sharedMaterials)if(material!=null)ConfigureMaterial(material);
    }
    private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
    {
        if (!Ours) return;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }
    private void OnPreprocessTexture()
    {
        if (!Ours) return;
        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 1024; importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings {
            name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_6x6 });
    }
    private void OnPostprocessMaterial(Material material)
    {
        if (!Ours) return;
        ConfigureMaterial(material);
    }
    private static void ConfigureMaterial(Material material)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return;
        material.shader = shader; material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", .2f);
        string name = material.name.ToLowerInvariant();
        string texture = name.Contains("head") ? "m002_head_color" : name.Contains("opacity") ? "m002_opacity_color" : "m002_body_color";
        Texture2D image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Rocketbox/Textures/" + texture + ".tga");
        if (image != null) material.SetTexture("_BaseMap", image);
        if (name.Contains("opacity"))
        {
            material.SetFloat("_AlphaClip", 1f); material.SetFloat("_Cutoff", .4f); material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_ALPHATEST_ON"); material.renderQueue = 2450;
        }
    }
}
