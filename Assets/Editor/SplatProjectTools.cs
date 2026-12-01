using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Explicit requests/menu actions only. Never stops Play Mode or saves user scenes.
[InitializeOnLoad]
public static class SplatProjectTools
{
    private const string GameScene = "Assets/_Project/Scenes/GameScene.unity";
    private static double nextCheck;
    private static string lastWait;
    private static string Root => Directory.GetParent(Application.dataPath).FullName;
    private static string Output => Path.Combine(Root, "Builds", "Validation");

    [Serializable]
    public sealed class Report
    {
        public string generatedUtc = DateTime.UtcNow.ToString("O");
        public string unityVersion = Application.unityVersion;
        public string mode = "Editor preview checks; not a Play Mode/device test";
        public List<string> passed = new List<string>();
        public List<string> errors = new List<string>();
        public List<string> warnings = new List<string>();
        public double fourPatternGenerationMilliseconds;
        public long fourPatternNativeBytes;
        public string apkPath;
    }

    static SplatProjectTools()
    {
        if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += PollRequest;
    }

    private static void PollRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 1;
        string request = Path.Combine(Output, "EditorRequest.txt");
        if (!File.Exists(request)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            string wait = "Waiting for Unity to leave Play Mode and finish importing. No scenes were saved or closed.";
            if (lastWait != wait) { File.WriteAllText(Path.Combine(Output, "EditorStatus.txt"), wait); lastWait = wait; }
            return;
        }
        string action = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            File.WriteAllText(Path.Combine(Output, "EditorStatus.txt"), "Running " + action);
            if (action == "validate") ValidateProject();
            else if (action == "build") BuildDevelopmentApk();
            else if (action == "prepare-avatar") AvatarSetupTools.PrepareBundledGeneric();
            else throw new InvalidOperationException("Unknown validation request: " + action);
            File.WriteAllText(Path.Combine(Output, "EditorStatus.txt"), "Completed " + action);
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(Output, "EditorStatus.txt"), exception.ToString());
            UnityEngine.Debug.LogException(exception);
        }
    }

    [MenuItem("Tools/Splat/Validate saved project")]
    public static void ValidateProject() { RunValidation(); }

    private static Report RunValidation()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before running saved-project validation.");
        Directory.CreateDirectory(Output);
        var report = new Report();
        Scene preview = default;
        try
        {
            preview = EditorSceneManager.OpenPreviewScene(GameScene);
            var objects = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(transform => transform.gameObject).ToArray();
            Check(report, objects.All(go => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) == 0), "No missing scene scripts");
            GameSession session = objects.Select(go => go.GetComponent<GameSession>()).FirstOrDefault(item => item != null);
            GameScore score = objects.Select(go => go.GetComponent<GameScore>()).FirstOrDefault(item => item != null);
            RoundUI ui = objects.Select(go => go.GetComponent<RoundUI>()).FirstOrDefault(item => item != null);
            ProjectileLauncher launcher = objects.Select(go => go.GetComponent<ProjectileLauncher>()).FirstOrDefault(item => item != null);
            Check(report, session != null && score != null && ui != null && launcher != null, "Required gameplay components present");
            RequiredReferences(report, session, "gameScore", "splatterTemplate");
            RequiredReferences(report, score, "session");
            RequiredReferences(report, ui, "session", "gameScore", "settings", "playerCamera");
            RequiredReferences(report, launcher, "projectilePrefab", "playerCamera", "gameScore", "gameAudio", "gameHaptics");
            foreach (GameAudio audio in objects.Select(go => go.GetComponent<GameAudio>()).Where(item => item != null))
                RequiredReferences(report, audio, "session", "throwClip", "impactClip", "photoHitClip");
            var targets = objects.Select(go => go.GetComponent<ScoreTarget>()).Where(item => item != null).ToArray();
            Check(report, targets.Length == 1 && targets[0].gameObject.name == "PhotoSurface", "Only PhotoSurface scores");
            var photo = objects.FirstOrDefault(go => go.name == "PhotoSurface");
            Check(report, photo != null && photo.GetComponent<RectangularSplatterSurface>() != null, "Photo has explicit clipping bounds");
            MovingTarget moving = objects.Select(go => go.GetComponent<MovingTarget>()).FirstOrDefault(item => item != null);
            Check(report, moving != null && moving.transform.parent == null && moving.name == "PhotoStand",
                "Moving target is on the visible root PhotoStand");
            RequiredReferences(report, moving, "session", "playerCamera", "leftWall", "rightWall");
            var modes = objects.Select(go => go.GetComponent<TargetModeController>()).FirstOrDefault(item => item != null);
            RequiredReferences(report, modes, "session", "gameScore", "settings", "photoTarget", "floor", "avatarDefinition");
            AvatarTargetDefinition avatar = AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(AvatarSetupTools.BundledDefinition);
            if (avatar != null && avatar.IsReady)
            {
                AvatarTarget target = avatar.targetPrefab.GetComponent<AvatarTarget>();
                Check(report, !avatar.targetPrefab.activeSelf && target.GetComponent<MovingTarget>() != null &&
                    !target.VisualAnimator.applyRootMotion, "Prepared avatar has an inactive physics root and animation root motion disabled");
                Check(report, avatar.targetPrefab.GetComponentsInChildren<AvatarHitRegion>(true).Length == 3,
                    "Prepared avatar has explicit head/body/leg scoring regions");
                Check(report, target.PoseReferencesReady, "Prepared avatar has explicit torso and arm pose references");
                Check(report, target.HitPoseReferencesReady, "Prepared avatar has foot and existing collider references for pose-following hits");
                Check(report, target.VisualAnimator.runtimeAnimatorController.animationClips.Length >= 5 &&
                    target.VisualAnimator.runtimeAnimatorController.animationClips.All(c => c.humanMotion),
                    "Prepared avatar controller uses five Humanoid clips");
                Material[] materials = avatar.targetPrefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).ToArray();
                Check(report, materials.Length >= 3 && materials.All(m => m.shader != null && m.shader.name.StartsWith("Universal Render Pipeline/") &&
                    m.GetTexture("_BaseMap") != null), "Avatar materials have URP shaders and assigned diffuse textures");
                Check(report, materials.Select(m => m.GetTexture("_BaseMap")).OfType<Texture2D>().All(t => t.width <= 1024 && t.height <= 1024),
                    "Avatar diffuse textures respect the 1024-pixel import limit");
            }
            else report.warnings.Add("Generic avatar assets are downloaded but native prefab/rig preparation or readiness is incomplete. Static/moving photo fallback remains available.");
            Rigidbody targetBody = moving != null ? moving.GetComponent<Rigidbody>() : null;
            Check(report, targetBody != null && targetBody.isKinematic && !targetBody.useGravity &&
                targetBody.interpolation == RigidbodyInterpolation.Interpolate, "Target body is kinematic, gravity-free and interpolated");
            Check(report, photo != null && targetBody != null && photo.GetComponents<MeshCollider>().Count(collider => collider.enabled) == 1 &&
                photo.GetComponents<MeshCollider>().All(collider => collider.GetComponentInParent<Rigidbody>() == targetBody),
                "One verified photo collider is enabled; duplicate is retained disabled on the target body");
            report.warnings.Add("Native preview attachment checks do not verify visible interpolation. Duplicate collider was disabled after isolated native real-projectile collision/scoring equivalence checks passed.");
            Check(report, EditorBuildSettings.scenes.Length > 0 && EditorBuildSettings.scenes[0].enabled &&
                EditorBuildSettings.scenes[0].path == GameScene, "Playable scene is the build entry point");
            Material template = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_TomatoSplatterTemplate.mat");
            Check(report, template != null && template.shader != null && template.shader.name == "Universal Render Pipeline/Unlit" &&
                template.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") && template.renderQueue == 3000, "Transparent splatter build dependency configured");
            Check(report, PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android) == "com.asnaugames.splashmates", "Android package identifier configured");
            report.warnings.Add("Physical-device touch, Back, audio/haptics, app lifecycle, frame time and memory profiling remain manual checks.");
            report.warnings.Add("Store artwork/icon, rights for the user-supplied photo, production signing, and store policy review require owner review.");
            ValidateNativeGeometry(report, template);
        }
        catch (Exception exception) { report.errors.Add(exception.ToString()); }
        finally
        {
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            File.WriteAllText(Path.Combine(Output, "UnityValidation.json"), JsonUtility.ToJson(report, true));
        }
        UnityEngine.Debug.Log($"Splat validation: {report.passed.Count} passed, {report.errors.Count} errors. Report: Builds/Validation/UnityValidation.json");
        return report;
    }

    private static void RequiredReferences(Report report, Object component, params string[] fields)
    {
        if (component == null) { report.errors.Add("Required component missing"); return; }
        var serialized = new SerializedObject(component);
        foreach (string field in fields)
        {
            SerializedProperty property = serialized.FindProperty(field);
            Check(report, property != null && property.objectReferenceValue != null, component.GetType().Name + "." + field + " assigned");
        }
    }

    private static void Check(Report report, bool valid, string description)
    {
        if (valid) report.passed.Add(description); else report.errors.Add(description);
    }

    private static void ValidateNativeGeometry(Report report, Material template)
    {
        Scene scratch = EditorSceneManager.NewPreviewScene();
        var owned = new List<Object>();
        UnityEngine.Random.State randomState = UnityEngine.Random.state;
        try
        {
            Type placement = typeof(GameSession).Assembly.GetType("SplatterPlacement");
            MethodInfo clip = placement.GetMethod("CreateClippedMesh", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo resolve = placement.GetMethod("ResolveSurfaceNormal", BindingFlags.Static | BindingFlags.NonPublic);
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(box, scratch);
            box.transform.localScale = new Vector3(0.1f, 2.2f, 0.08f);
            ValidateClip(report, clip, resolve, box.GetComponent<Collider>(), new Vector3(0.04f, 1.08f, -0.04f), new Vector3(0.6f, 0.2f, -0.8f), "Native box corner clipping", owned);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(quad, scratch);
            quad.transform.position = new Vector3(4f, 0f, 0f);
            quad.transform.localScale = new Vector3(1.6f, 2.2f, 1f);
            quad.AddComponent<RectangularSplatterSurface>();
            ValidateClip(report, clip, resolve, quad.GetComponent<Collider>(), new Vector3(4.78f, 1.08f, 0f), new Vector3(0.6f, 0.2f, -0.8f), "Native photo corner clipping", owned);
            ValidateNativeAttachment(report, scratch, quad, clip, owned);

            var scoreObject = new GameObject("ValidationScore");
            SceneManager.MoveGameObjectToScene(scoreObject, scratch);
            GameScore score = scoreObject.AddComponent<GameScore>();
            score.ResetScore();
            if (score.CanAcceptHits)
            {
                for (int i = 0; i < 4; i++) score.RegisterTargetHit(10, Vector3.zero);
                Check(report, score.CurrentScore == 50 && score.CurrentStreak == 4 && score.CurrentMultiplier == 2, "Native score awards and combo progression");
                score.ResetCombo();
                Check(report, score.CurrentScore == 50 && score.CurrentStreak == 0, "Native miss/reset preserves earned points");
            }
            else report.warnings.Add("Preview behaviours are inactive in this Editor context; runtime score integration requires Play Mode.");

            if (template != null)
            {
                var material = new Material(template); owned.Add(material);
                material.SetColor("_BaseColor", new Color(0.8f, 0.7f, 0.6f, 0.5f));
                quad.GetComponent<Renderer>().sharedMaterial = material;
                PhotoHitFeedback pulse = quad.AddComponent<PhotoHitFeedback>();
                typeof(PhotoHitFeedback).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pulse, null);
                MethodInfo play = typeof(PhotoHitFeedback).GetMethod("Play", BindingFlags.NonPublic | BindingFlags.Instance);
                if (!pulse.isActiveAndEnabled)
                {
                    report.warnings.Add("Preview photo behaviour is inactive; visual pulse requires Play Mode.");
                }
                else
                {
                play.Invoke(pulse, null);
                var block = new MaterialPropertyBlock(); quad.GetComponent<Renderer>().GetPropertyBlock(block);
                Color first = block.GetColor("_BaseColor");
                play.Invoke(pulse, null); quad.GetComponent<Renderer>().GetPropertyBlock(block);
                Check(report, first == block.GetColor("_BaseColor") && first.r > 0.8f && Mathf.Approximately(first.a, 0.5f), "Native photo pulse is bounded and preserves alpha");
                typeof(PhotoHitFeedback).GetMethod("Restore", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pulse, null);
                quad.GetComponent<Renderer>().GetPropertyBlock(block);
                Check(report, block.isEmpty && Mathf.Approximately(material.GetColor("_BaseColor").r, 0.8f), "Native photo pulse restores renderer without editing material");
                }
            }

            var oldTexture = new Texture2D(16,16,TextureFormat.RGBA32,false); owned.Add(oldTexture);
            var newTexture = new Texture2D(16,16,TextureFormat.RGBA32,false); owned.Add(newTexture);
            var pixels = new Color32[256];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = new Color(i / 255f, (255-i) / 255f, (i % 17) / 16f, (i % 31) / 30f);
                oldTexture.SetPixel(i % 16, i / 16, c); pixels[i] = c;
            }
            oldTexture.Apply(); newTexture.SetPixels32(pixels); newTexture.Apply();
            Color32[] oldPixels = oldTexture.GetPixels32(), newPixels = newTexture.GetPixels32();
            int delta = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                delta = Math.Max(delta, Math.Abs(oldPixels[i].r-newPixels[i].r));
                delta = Math.Max(delta, Math.Abs(oldPixels[i].g-newPixels[i].g));
                delta = Math.Max(delta, Math.Abs(oldPixels[i].b-newPixels[i].b));
                delta = Math.Max(delta, Math.Abs(oldPixels[i].a-newPixels[i].a));
            }
            Check(report, delta <= 1, "Bulk upload matches per-pixel RGBA32 conversion within one channel unit");
            MethodInfo generate = typeof(TomatoSplatterEffect).GetMethod("GenerateSplatterTexture", BindingFlags.Static | BindingFlags.NonPublic);
            var stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < 4; i++)
            {
                Texture2D texture = (Texture2D)generate.Invoke(null, null); owned.Add(texture);
                report.fourPatternNativeBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
                Check(report, texture.width == 256 && texture.height == 256 && !texture.isReadable, "Generated pattern " + (i + 1) + " has bounded size and released CPU pixels");
            }
            stopwatch.Stop(); report.fourPatternGenerationMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
        }
        finally
        {
            UnityEngine.Random.state = randomState;
            EditorSceneManager.ClosePreviewScene(scratch);
            foreach (Object value in owned) if (value != null) Object.DestroyImmediate(value);
        }
    }

    private static void ValidateNativeAttachment(Report report, Scene scratch, GameObject photo, MethodInfo clip, List<Object> owned)
    {
        var root = new GameObject("ValidationMovingTarget");
        SceneManager.MoveGameObjectToScene(root, scratch);
        Rigidbody body = root.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        MovingTarget target = root.AddComponent<MovingTarget>();
        photo.transform.SetParent(root.transform, false);
        Vector3 impact = photo.transform.TransformPoint(new Vector3(0.48f, 0.48f, 0f));
        Vector3 normal = -photo.transform.forward;
        Quaternion rotation = Quaternion.LookRotation(normal);
        Mesh mesh = (Mesh)clip.Invoke(null, new object[] { impact, normal, rotation, 1f, photo.GetComponent<Collider>() });
        if (mesh == null) { report.errors.Add("Native attached edge stamp was not clipped"); return; }
        owned.Add(mesh);
        var stamp = new GameObject("ValidationAttachedStamp"); SceneManager.MoveGameObjectToScene(stamp, scratch);
        stamp.transform.SetPositionAndRotation(impact + normal * .003f, rotation);
        Vector3 initial = stamp.transform.position;
        typeof(MovingTarget).GetMethod("AttachSplatter", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(target, new object[] { stamp.transform });
        Check(report, stamp.transform.parent != null && stamp.transform.parent.parent == root.transform &&
            (stamp.transform.position - initial).sqrMagnitude < .0000001f, "Native production attachment preserves the stamp world pose");
        Vector3[] vertices = mesh.vertices;
        Vector3[] localVertices = vertices.Select(vertex => root.transform.InverseTransformPoint(stamp.transform.TransformPoint(vertex))).ToArray();
        var wallStamp = new GameObject("ValidationStationaryStamp"); SceneManager.MoveGameObjectToScene(wallStamp, scratch);
        wallStamp.transform.position = new Vector3(-4f, 2f, 8f);
        Vector3 wallPosition = wallStamp.transform.position;
        root.transform.SetPositionAndRotation(new Vector3(3f, 1.7f, 7f), Quaternion.Euler(0f, 20f, 0f));
        bool follows = true;
        for (int i = 0; i < vertices.Length; i++)
            follows &= (stamp.transform.TransformPoint(vertices[i]) - root.transform.TransformPoint(localVertices[i])).sqrMagnitude < .0000001f;
        Check(report, follows, "Native clipped vertices follow the target-local attachment without deformation");
        Check(report, wallStamp.transform.position == wallPosition, "Native wall stamp stays stationary while target moves");
    }

    private static void ValidateClip(Report report, MethodInfo clip, MethodInfo resolve, Collider collider,
        Vector3 position, Vector3 contactNormal, string description, List<Object> owned)
    {
        Vector3 normal = (Vector3)resolve.Invoke(null, new object[] {collider, contactNormal});
        Quaternion rotation = Quaternion.AngleAxis(27f, normal) * Quaternion.LookRotation(normal);
        Mesh mesh = (Mesh)clip.Invoke(null, new object[] {position,normal,rotation,1f,collider});
        if (mesh == null) { report.errors.Add(description + ": clipping bypassed"); return; }
        owned.Add(mesh);
        Bounds bounds = collider is BoxCollider box ? new Bounds(box.center,box.size) : new Bounds(Vector3.zero,new Vector3(1,1,0));
        bool fits = mesh.vertexCount >= 3;
        foreach (Vector3 vertex in mesh.vertices)
        {
            Vector3 p = collider.transform.InverseTransformPoint(position + rotation * vertex);
            fits &= p.x >= bounds.min.x-0.0001f && p.x <= bounds.max.x+0.0001f && p.y >= bounds.min.y-0.0001f && p.y <= bounds.max.y+0.0001f;
        }
        Check(report, fits, description);
    }

    [MenuItem("Tools/Splat/Build development APK")]
    public static void BuildDevelopmentApk()
    {
        Report report = RunValidation();
        if (report.errors.Count > 0) throw new InvalidOperationException("Resolve validation errors before building.");
        if (PlayerSettings.Android.useCustomKeystore)
            throw new InvalidOperationException("Custom signing is configured. No signing settings were changed; use the owner's signing workflow.");
        string apk = Path.Combine(Root,"Builds","Android","SplashMates-Development.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(apk));
        bool previousBundle = EditorUserBuildSettings.buildAppBundle;
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport build = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] {GameScene}, target = BuildTarget.Android, locationPathName = apk,
                options = BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.DetailedBuildReport });
            report.mode = "Unity Android development build: " + build.summary.result;
            if (build.summary.result == BuildResult.Succeeded) report.apkPath = apk;
            else report.errors.Add("Build failed: " + build.summary.totalErrors + " errors; inspect Editor.log.");
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = previousBundle;
            File.WriteAllText(Path.Combine(Output,"AndroidBuild.json"),JsonUtility.ToJson(report,true));
        }
    }
}
