using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Invoked only in the disposable copy; never changes the user's live scene or Play Mode.
public static class SplatPlayModeSmoke
{
    [Serializable] private sealed class Report
    {
        public string generatedUtc = DateTime.UtcNow.ToString("O");
        public string scope = "Isolated Unity Play Mode physics/transform checks; not audio, Android device or motion-quality approval";
        public List<string> passed = new List<string>();
        public List<string> errors = new List<string>();
    }
    private static Report report;
    private static GameSession session;
    private static GameScore score;
    private static MovingTarget photo;
    private static TargetModeController modes;
    private static MeshCollider[] photoColliders;
    private static GameObject projectile;
    private static int phase;
    private static double next, deadline;
    private static Vector3 pausedPosition;
    private static float pausedRemaining;
    private static bool movementObserved;
    private static Quaternion avatarInitialFacing;
    private static Vector3 crouchedHead;

    public static void Begin()
    {
        if (!Application.dataPath.Replace('\\', '/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))
            throw new InvalidOperationException("Native smoke runs only in the disposable Phase9_Remainder/NativeProject copy.");
        report = new Report(); phase = 0; movementObserved = false; deadline = EditorApplication.timeSinceStartup + 120;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    private static void Check(bool value, string name)
    {
        if (!value) throw new InvalidOperationException(name);
        report.passed.Add(name);
    }
    private static void Wait(int following, double seconds = .4)
    { phase = following; next = EditorApplication.timeSinceStartup + seconds; }
    private static void FinishRound()
    {
        object clock = typeof(GameSession).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
        clock.GetType().GetMethod("FinishIfExpired").Invoke(clock, new object[] { double.MaxValue });
    }
    private static void Shoot(Vector3 target)
    {
        score.ResetScore();
        var launcher = Object.FindAnyObjectByType<ProjectileLauncher>();
        GameObject prefab = (GameObject)new SerializedObject(launcher).FindProperty("projectilePrefab").objectReferenceValue;
        projectile = Object.Instantiate(prefab, target - Vector3.forward * .7f, Quaternion.identity);
        typeof(TomatoImpact).GetMethod("SetScoreManager", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(projectile.GetComponent<TomatoImpact>(), new object[] { score });
        Rigidbody body = projectile.GetComponent<Rigidbody>(); body.useGravity = false; body.linearVelocity = Vector3.forward * 8f;
    }
    private static GameObject[] Marks() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
        .Where(t => t.name == "TomatoSplatter").Select(t => t.gameObject).ToArray();

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Native Play Mode smoke timed out at phase " + phase);
            if (phase == 99)
            {
                if (EditorApplication.isPlaying) return;
                EditorApplication.update -= Tick;
                Directory.CreateDirectory("Builds/Validation");
                File.WriteAllText("Builds/Validation/NativePlayModeSmoke.json", JsonUtility.ToJson(report, true));
                EditorApplication.Exit(report.errors.Count == 0 ? 0 : 1);
                return;
            }
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < next) return;
            switch (phase)
            {
                case 0:
                    session = Object.FindAnyObjectByType<GameSession>(); score = Object.FindAnyObjectByType<GameScore>();
                    modes = Object.FindAnyObjectByType<TargetModeController>(); photo = Object.FindAnyObjectByType<MovingTarget>();
                    if (session == null || photo == null || score == null || modes == null) return;
                    photoColliders = photo.GetComponentsInChildren<MeshCollider>();
                    Check(photoColliders.Length == 2, "Both original photo collider components present");
                    foreach (MeshCollider collider in photoColliders) collider.enabled = true;
                    photo.SetMovementEnabled(false); session.StartRound();
                    Wait(1); break;
                case 1:
                    Shoot(photoColliders[0].transform.position); Wait(2); break;
                case 2:
                    Check(score.CurrentScore == 10 && projectile == null, "Real tomato collision scores once with both photo colliders enabled");
                    photoColliders[1].enabled = false; Physics.SyncTransforms();
                    Shoot(photoColliders[0].transform.position); Wait(3); break;
                case 3:
                    Check(score.CurrentScore == 10 && projectile == null, "Real tomato collision preserves center scoring with duplicate disabled");
                    Vector3 edge = photoColliders[0].transform.TransformPoint(new Vector3(.3f, .3f, 0));
                    Check(photoColliders[0].Raycast(new Ray(edge - Vector3.forward, Vector3.forward), out _, 2f),
                        "Remaining photo collider detects inner-edge ray");
                    Shoot(edge); Wait(4); break;
                case 4:
                    Check(score.CurrentScore == 10 && projectile == null, "Remaining photo collider preserves inner-edge collision and scoring");
                    photoColliders[1].enabled = true; photo.SetMovementEnabled(true);
                    pausedPosition = photo.GetComponent<Rigidbody>().position; Wait(14); break;
                case 14:
                    if (!movementObserved && (photo.GetComponent<Rigidbody>().position - pausedPosition).sqrMagnitude > .001f)
                    { movementObserved = true; Check(true, "Native FixedUpdate moves the kinematic target"); }
                    if (photo.MovementState != TargetMovementState.Dodge) break;
                    Shoot(photoColliders[0].transform.position); Wait(15); break;
                case 15:
                    Check(score.CurrentScore == 10 && projectile == null, "A real projectile fired mid-dodge still hits and scores");
                    session.PauseRound(); pausedPosition = photo.GetComponent<Rigidbody>().position; pausedRemaining = session.RemainingSeconds;
                    Wait(6); break;
                case 6:
                    Check(photo.GetComponent<Rigidbody>().position == pausedPosition && Math.Abs(session.RemainingSeconds - pausedRemaining) < .001f,
                        "Native pause freezes target and round budget");
                    session.ResumeRound(); FinishRound();
                    Check(modes.AvatarReady && modes.SelectMode(TargetMode.Avatar), "Prepared humanoid avatar can replace photo through guarded mode switch");
                    session.StartRound(); avatarInitialFacing = Object.FindAnyObjectByType<AvatarTarget>().VisualAnimator.transform.localRotation;
                    Wait(7); break;
                case 7:
                    AvatarTarget avatar = Object.FindAnyObjectByType<AvatarTarget>();
                    Check(Quaternion.Angle(avatar.VisualAnimator.transform.localRotation, avatarInitialFacing) > 20f &&
                        Quaternion.Angle(avatar.transform.rotation, Quaternion.identity) < .01f,
                        "Avatar turns its walking visual while leaving the physics root unrotated");
                    var poseReferences = new SerializedObject(avatar);
                    Transform upper = (Transform)poseReferences.FindProperty("leftArm").objectReferenceValue;
                    Transform lower = (Transform)poseReferences.FindProperty("leftForearm").objectReferenceValue;
                    Vector3 up = (avatar.VisualAnimator.GetBoneTransform(HumanBodyBones.Head).position -
                        avatar.VisualAnimator.GetBoneTransform(HumanBodyBones.Hips).position).normalized;
                    Check(Vector3.Dot((lower.position - upper.position).normalized, up) < -.5f,
                        "Avatar walking pose keeps arms relaxed using a torso-relative basis");
                    modes.ActiveTarget.SetMovementEnabled(false);
                    var regions = Object.FindAnyObjectByType<AvatarTarget>().GetComponentsInChildren<AvatarHitRegion>();
                    Shoot(regions.First(r => r.name == "HeadHitbox").GetComponent<Collider>().bounds.center); Wait(8); break;
                case 8:
                    Check(score.CurrentScore == 10 && projectile == null, "Native avatar head hit scores once");
                    Shoot(Object.FindAnyObjectByType<AvatarTarget>().GetComponentsInChildren<AvatarHitRegion>()
                        .First(r => r.name == "BodyHitbox").GetComponent<Collider>().bounds.center); Wait(9); break;
                case 9:
                    Check(score.CurrentScore == 10 && projectile == null, "Native avatar body hit scores once");
                    Shoot(Object.FindAnyObjectByType<AvatarTarget>().GetComponentsInChildren<AvatarHitRegion>()
                        .First(r => r.name == "LegsHitbox").GetComponent<Collider>().bounds.center); Wait(10); break;
                case 10:
                    Check(score.CurrentScore == 10 && projectile == null, "Native avatar leg hit scores once");
                    Check(Marks().Length == 0, "Avatar hits leave no persistent rectangular or floating stamps");
                    ParticleSystem burst = Object.FindAnyObjectByType<AvatarTarget>().GetComponentInChildren<ParticleSystem>();
                    Check(burst != null && burst.main.maxParticles == 32 && burst.main.simulationSpace == ParticleSystemSimulationSpace.Local,
                        "Avatar burst is bounded and locally simulated");
                    modes.ActiveTarget.SetMovementEnabled(true); Wait(16); break;
                case 16:
                    if (modes.ActiveTarget.MovementState != TargetMovementState.Dodge) break;
                    AvatarTarget ducking = Object.FindAnyObjectByType<AvatarTarget>();
                    Check(ducking.HitPoseReferencesReady, "Crouching avatar retains explicit pose-following scoring proxies");
                    CaptureLiveCrouch();
                    Shoot(ducking.GetComponentsInChildren<SphereCollider>().Single().bounds.center); Wait(17, .22); break;
                case 17:
                    Check(score.CurrentScore == 10 && projectile == null, "Real tomato hits the moving crouched avatar head exactly once");
                    session.PauseRound(); crouchedHead = Object.FindAnyObjectByType<AvatarTarget>().GetComponentInChildren<SphereCollider>().transform.position;
                    Wait(18); break;
                case 18:
                    Check(Vector3.Distance(crouchedHead, Object.FindAnyObjectByType<AvatarTarget>().GetComponentInChildren<SphereCollider>().transform.position) < .001f,
                        "Pause freezes the animated avatar scoring proxy");
                    session.ResumeRound(); FinishRound(); session.StartRound(); Wait(19, .06); break;
                case 19:
                    AvatarTarget resetAvatar = Object.FindAnyObjectByType<AvatarTarget>();
                    Check(resetAvatar.GetComponentsInChildren<SphereCollider>().Single().transform.localPosition.y > .7f,
                        "Retry restores a standing avatar head proxy instead of retaining the crouch");
                    FinishRound(); Check(modes.SelectMode(TargetMode.MovingPhoto), "Photo fallback can be restored");
                    session.StartRound(); photo.SetMovementEnabled(false); Wait(11); break;
                case 11:
                    Collider wall = GameObject.Find("Environment/BackWall").GetComponent<Collider>();
                    for (int i = 0; i < 42; i++)
                    {
                        bool target = i % 2 == 0;
                        TomatoSplatterEffect.Create(target ? photoColliders[0].transform.position : new Vector3(0, 2, 19.9f),
                            Vector3.back, 20f, target ? photoColliders[0] : wall);
                    }
                    Wait(12); break;
                case 12:
                    GameObject[] marks = Marks();
                    Check(marks.Length == 40 && marks.Count(m => m.transform.IsChildOf(photo.transform)) == 20,
                        "Global cap includes attached and static splatters");
                    Object.Destroy(GameObject.Find("SplatterContainer")); Wait(13); break;
                case 13:
                    Check(Marks().Length == 0, "Container cleanup removes tracked target-local splatters too");
                    phase = 99; EditorApplication.isPlaying = false; break;
            }
        }
        catch (Exception exception)
        {
            report.errors.Add("Phase " + phase + ": " + exception); phase = 99;
            Time.timeScale = 1f; EditorApplication.isPlaying = false;
        }
    }

    private static void CaptureLiveCrouch()
    {
        Camera camera = Camera.main;
        Vector3 cameraPosition = camera.transform.position; Quaternion cameraRotation = camera.transform.rotation;
        var render = new RenderTexture(1280, 720, 24); render.Create();
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = render; camera.Render(); RenderTexture.active = render;
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            Directory.CreateDirectory("Builds/Validation");
            File.WriteAllBytes("Builds/Validation/LiveCrouch.png", texture.EncodeToPNG());
            Vector3 targetPosition = Object.FindAnyObjectByType<AvatarTarget>().transform.position;
            camera.transform.position = targetPosition + new Vector3(3.2f, 0, 0);
            camera.transform.LookAt(targetPosition);
            camera.Render(); texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            File.WriteAllBytes("Builds/Validation/LiveCrouch-Side.png", texture.EncodeToPNG());
        }
        finally
        {
            camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            camera.targetTexture = null; RenderTexture.active = previous; render.Release();
            Object.Destroy(render); Object.Destroy(texture);
        }
    }
}
