using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Native acceptance checks run only in the disposable project, never in the user's live scene.
public static class AvatarCrouchChecks
{
    [Serializable] private sealed class Report
    {
        public string generatedUtc = DateTime.UtcNow.ToString("O");
        public string scope = "Native sampled grounding, planted ankles, flexion and pose-following proxies; not device or visual-motion signoff";
        public int samples;
        public float minimumSoleY, maximumFootDrift, crouchKneeDegrees, hipsLowering;
        public List<string> passed = new List<string>(), errors = new List<string>();
    }
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Validate() => Run(false);
    public static void Capture() => Run(true);
    public static void PrepareAndValidate()
    {
        if (!Application.dataPath.Replace('\\', '/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))
            throw new InvalidOperationException("Disposable copy only.");
        AvatarCrouchTools.BakeBundled(); Run(false);
    }
    public static void CaptureAndSmoke() { Run(true); SplatProjectTools.ValidateProject(); SplatPlayModeSmoke.Begin(); }
    private static void Require(bool condition, string name)
    { if (!condition) throw new InvalidOperationException(name); }
    private static void Sample(Animator animator, string state, float time)
    {
        var target = animator.GetComponentInParent<AvatarTarget>();
        typeof(AvatarTarget).GetMethod("RestoreLegPose", Private).Invoke(target, null);
        animator.Rebind(); animator.speed = 1;
        animator.SetInteger("MotionState", state == "Idle" ? -1 : state == "Traverse" ? 0 :
            state == "TelegraphDodge" ? 1 : state == "Dodge" ? 2 : state == "Recover" ? 3 : 4);
        animator.Play(state, 0, time); animator.Update(0f);
        float weight = state == "Dodge" ? 1 : state == "TelegraphDodge" ? time : state == "Recover" ? 1-time : 0;
        typeof(AvatarTarget).GetMethod("ApplyCrouchPose", Private).Invoke(target, new object[] { weight, 1f });
    }
    private static Transform Bone(Animator animator, string name) => animator.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    private static void Run(bool capture)
    {
        if (!Application.dataPath.Replace('\\', '/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))
            throw new InvalidOperationException("Run native acceptance only in the disposable project.");
        string output = Path.GetFullPath("../../Phase10_1"); Directory.CreateDirectory(output);
        var report = new Report(); GameObject root = null; Mesh mesh = null;
        try
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
            mesh = new Mesh();
            float floor = GameObject.Find("Environment/Floor").GetComponent<Collider>().bounds.max.y;
            GameObject photo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().First(g => g.name == "PhotoStand");
            photo.SetActive(false);
            var definition = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(AvatarSetupTools.BundledDefinition);
            root = Object.Instantiate(definition.targetPrefab, new Vector3(0, floor + 1.23f, 7), Quaternion.identity); root.SetActive(true);
            var target = root.GetComponent<AvatarTarget>(); var animator = target.VisualAnimator;
            Require(target.HitPoseReferencesReady, "Missing pose-following hitbox references");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var leftFoot = Bone(animator, "Bip01 L Foot"); var rightFoot = Bone(animator, "Bip01 R Foot");
            var hips = Bone(animator, "Bip01 Pelvis"); var thigh = Bone(animator, "Bip01 L Thigh"); var calf = Bone(animator, "Bip01 L Calf");
            Sample(animator, "Idle", .4f);
            Vector3 leftAnchor = leftFoot.position, rightAnchor = rightFoot.position; float standingHips = hips.position.y;
            foreach (string state in new[] { "Idle", "TelegraphDodge", "Dodge", "Recover", "HitReact" })
            for (int frame = 0; frame <= 60; frame++)
            {
                Sample(animator, state, frame / 60f);
                typeof(AvatarTarget).GetMethod("CacheHitPose", Private).Invoke(target, null);
                typeof(AvatarTarget).GetMethod("ApplyHitPose", Private).Invoke(target, null);
                float minimum = float.PositiveInfinity;
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    renderer.BakeMesh(mesh);
                    foreach (Vector3 vertex in mesh.vertices) minimum = Mathf.Min(minimum, renderer.transform.TransformPoint(vertex).y - floor);
                }
                float drift = Mathf.Max(Vector3.Distance(leftAnchor, leftFoot.position), Vector3.Distance(rightAnchor, rightFoot.position));
                report.minimumSoleY = report.samples == 0 ? minimum : Mathf.Min(report.minimumSoleY, minimum);
                report.maximumFootDrift = Mathf.Max(report.maximumFootDrift, drift); report.samples++;
                Require(minimum >= -.01f, state + " penetrates floor at " + frame + ": " + minimum);
                if (state != "Idle") Require(drift <= .06f, state + " loses planted ankle contact: " + drift);
                var head = root.GetComponentsInChildren<SphereCollider>().Single();
                Require(Vector3.Distance(head.transform.position, Bone(animator, "Bip01 Head").position) < .001f, "Head scoring region loses animated head");
                if (state == "Dodge" && frame == 30)
                {
                    report.crouchKneeDegrees = 180 - Vector3.Angle(thigh.position - calf.position, leftFoot.position - calf.position);
                    report.hipsLowering = standingHips - hips.position.y;
                    Require(report.crouchKneeDegrees > 30, "Knees do not articulate during crouch");
                    Require(report.hipsLowering > .12f && report.hipsLowering < .35f, "Crouch does not lower the hips naturally");
                }
            }
            report.passed.Add("305 native poses: soles remain above floor within 1 cm tolerance");
            report.passed.Add("Crouch entry/hold/recovery retain planted ankles within 6 cm");
            report.passed.Add("Crouch bends knees over 30 degrees and lowers hips without translating the root");
            report.passed.Add("Existing head proxy follows the animated bone in every sampled pose");
            Sample(animator, "Dodge", .5f); Vector3 steadyHips = hips.position;
            for (int i = 0; i < 120; i++)
            {
                typeof(AvatarTarget).GetMethod("RestoreLegPose", Private).Invoke(target, null);
                typeof(AvatarTarget).GetMethod("ApplyCrouchPose", Private).Invoke(target, new object[] { 1f, 1f/60f });
                Require(Vector3.Distance(hips.position, steadyHips) < .0001f, "Crouch offsets accumulate across frames");
            }
            report.passed.Add("120 repeated procedural frames do not accumulate hip displacement");
            Require(root.transform.position == new Vector3(0, floor + 1.23f, 7), "Grounding translated the physics root");
            Sample(animator, "Dodge", .5f); Vector3 localHead = root.transform.InverseTransformPoint(Bone(animator, "Bip01 Head").position);
            root.transform.position += new Vector3(1, 0, .5f);
            typeof(AvatarTarget).GetMethod("CacheHitPose", Private).Invoke(target, null);
            typeof(AvatarTarget).GetMethod("ApplyHitPose", Private).Invoke(target, null);
            Require(Vector3.Distance(root.GetComponentsInChildren<SphereCollider>().Single().transform.localPosition, localHead) < .001f,
                "Hit proxy depends on interpolated world root position");
            report.passed.Add("Translated target preserves local pose-following collider alignment");
            root.transform.position -= new Vector3(1, 0, .5f);
            if (capture) CaptureViews(root, animator, output);
        }
        catch (Exception exception) { report.errors.Add(exception.ToString()); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(output, "CrouchChecks.json"), JsonUtility.ToJson(report, true));
            Object.DestroyImmediate(mesh); if (root != null) Object.DestroyImmediate(root);
        }
    }
    private static void CaptureViews(GameObject root, Animator animator, string output)
    {
        var camera = Camera.main; Vector3 position = camera.transform.position; Quaternion rotation = camera.transform.rotation;
        var render = new RenderTexture(960, 720, 24); render.Create();
        var texture = new Texture2D(960, 720, TextureFormat.RGB24, false); var previous = RenderTexture.active;
        Directory.CreateDirectory(Path.Combine(output, "Captures"));
        try
        {
            camera.targetTexture = render;
            foreach (string state in new[] { "Idle", "TelegraphDodge", "Dodge", "Recover" })
            foreach (string view in new[] { "Gameplay", "Front", "Side" })
            {
                Sample(animator, state, .5f);
                typeof(AvatarTarget).GetMethod("ApplyArmPose", Private).Invoke(root.GetComponent<AvatarTarget>(),
                    new object[] { state == "Dodge" ? TargetMovementState.Dodge : state == "TelegraphDodge" ? TargetMovementState.TelegraphDodge : TargetMovementState.Recover, 0f, false });
                camera.transform.SetPositionAndRotation(position, rotation);
                if (view != "Gameplay") { camera.transform.position = new Vector3(view == "Side" ? 3.2f : 0, 1.2f, view == "Side" ? 7 : 3.8f); camera.transform.LookAt(new Vector3(0, 1.2f, 7)); }
                // In an Editor executeMethod no player-loop skinning job runs between manual Camera.Render
                // calls. Render CPU-baked posed geometry for these stills; real Play Mode gets its own capture.
                var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>();
                var snapshots = new List<GameObject>(); var meshes = new List<Mesh>();
                try
                {
                    foreach (var skin in skins)
                    {
                        var baked = new Mesh(); skin.BakeMesh(baked); meshes.Add(baked);
                        var snapshot = new GameObject("PosedMeshCapture"); snapshots.Add(snapshot);
                        snapshot.transform.SetParent(skin.transform, false);
                        snapshot.AddComponent<MeshFilter>().sharedMesh = baked;
                        snapshot.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                        skin.enabled = false;
                    }
                    camera.Render(); camera.Render(); RenderTexture.active = render;
                    texture.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); texture.Apply();
                    File.WriteAllBytes(Path.Combine(output, "Captures", state + "-" + view + ".png"), texture.EncodeToPNG());
                }
                finally
                {
                    foreach (var skin in skins) skin.enabled = true;
                    foreach (var snapshot in snapshots) Object.DestroyImmediate(snapshot);
                    foreach (var baked in meshes) Object.DestroyImmediate(baked);
                }
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation); camera.targetTexture = null;
            RenderTexture.active = previous; render.Release(); Object.DestroyImmediate(render); Object.DestroyImmediate(texture);
        }
    }
}
