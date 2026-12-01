using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AvatarVisualChecks
{
    public static void CaptureAndSmoke() { Capture(); SplatPlayModeSmoke.Begin(); }
    public static void Capture()
    {
        if (!Application.dataPath.Replace('\\', '/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))
            throw new InvalidOperationException("Automated capture operates only in the disposable native test copy.");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
        var definition = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(AvatarSetupTools.BundledDefinition);
        if (definition == null || !definition.IsReady) throw new InvalidOperationException("Prepared avatar is required.");
        GameObject photo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().First(go => go.name == "PhotoStand");
        Vector3 targetPosition = photo.transform.position; photo.SetActive(false);
        targetPosition.y = GameObject.Find("Environment/Floor").GetComponent<Collider>().bounds.max.y + AvatarTarget.PreparedHeight * .5f + .03f;
        GameObject root = Object.Instantiate(definition.targetPrefab, targetPosition, Quaternion.identity);
        root.SetActive(true);
        Animator animator = root.GetComponent<AvatarTarget>().VisualAnimator;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.Rebind();
        Camera camera = Camera.main;
        var render = new RenderTexture(1280, 720, 24); render.Create();
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            Directory.CreateDirectory("Builds/Validation/AvatarCaptures"); camera.targetTexture = render;
            var diagnostics = new System.Text.StringBuilder();
            foreach (string state in new[] { "Idle", "Traverse", "TelegraphDodge", "Dodge", "HitReact" })
            {
                animator.SetInteger("MotionState", state == "Idle" ? -1 : state == "Traverse" ? 0 :
                    state == "TelegraphDodge" ? 1 : state == "Dodge" ? 2 : 4);
                animator.Play(state, 0, .4f); animator.Update(.02f);
                typeof(AvatarTarget).GetMethod("ApplyArmPose", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(root.GetComponent<AvatarTarget>(), new object[] { state == "Idle" ? TargetMovementState.Recover :
                        state == "Traverse" ? TargetMovementState.Traverse : state == "TelegraphDodge" ? TargetMovementState.TelegraphDodge :
                        state == "Dodge" ? TargetMovementState.Dodge : TargetMovementState.HitReact, .4f, false });
                using (var poseHandler = new HumanPoseHandler(animator.avatar, animator.transform))
                {
                    var pose = new HumanPose(); poseHandler.GetHumanPose(ref pose);
                    diagnostics.AppendLine(state + " body=" + pose.bodyPosition + " humanScale=" + animator.humanScale +
                        " hips=" + animator.GetBoneTransform(HumanBodyBones.Hips).position + " visual=" + animator.transform.position);
                    if (animator.GetBoneTransform(HumanBodyBones.Hips).position.y < root.transform.position.y - .4f)
                        throw new InvalidOperationException(state + " loses the avatar root height.");
                }
                camera.Render(); // Warm renderer/texture state before retaining the frame.
                camera.Render(); RenderTexture.active = render;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
                File.WriteAllBytes("Builds/Validation/AvatarCaptures/" + state + ".png", image.EncodeToPNG());
            }
            File.WriteAllText("Builds/Validation/AvatarCaptures/PoseDiagnostics.txt", diagnostics.ToString());
            AnimationClip sample = animator.runtimeAnimatorController.animationClips.First(c => c.name.Contains("Idle"));
            File.WriteAllText("Builds/Validation/AvatarCaptures/MuscleBindings.txt", string.Join("\n", HumanTrait.MuscleName.Where(n => n.Contains("Arm"))) +
                "\nACTUAL CLIP BINDINGS\n" + string.Join("\n", AnimationUtility.GetCurveBindings(sample).Where(b => b.propertyName.Contains("Arm")).Select(b => b.propertyName)));
        }
        finally
        {
            camera.targetTexture = null; RenderTexture.active = previous; render.Release();
            Object.DestroyImmediate(image); Object.DestroyImmediate(render); Object.DestroyImmediate(root);
        }
    }
}
