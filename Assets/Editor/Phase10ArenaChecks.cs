using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

public static class Phase10ArenaChecks
{
    [Serializable] private sealed class Report
    {
        public string generatedUtc = DateTime.UtcNow.ToString("O");
        public string scope = "Isolated native Play Mode arena bounds, floor, visibility, pause, difficulty and reset; not phone performance";
        public List<string> passed = new List<string>(), errors = new List<string>();
        public float minimumX=99, maximumX=-99, minimumZ=99, maximumZ=-99, maximumSpeed, lowestMesh=99;
        public int physicsSamples;
    }
    private static Report report;
    private static int phase;
    private static double deadline, next, lastFixed;
    private static GameSession session;
    private static TargetModeController modes;
    private static MovingTarget mover;
    private static Rigidbody body;
    private static Vector3 previousPosition, pausedPosition;
    private static float pausedTime;
    private static Mesh mesh;
    private static AvatarPreviewUI preview;
    private static GameObject obstacle;
    public static void PrepareAndRun()
    {
        if (!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))
            throw new InvalidOperationException("Disposable project only.");
        ArcadeArenaTools.Apply(); SplatProjectTools.ValidateProject();
        report = new Report(); phase=0; deadline=EditorApplication.timeSinceStartup+100;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
        EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    private static void Check(bool value,string message)
    { if (!value) throw new InvalidOperationException(message); report.passed.Add(message); }
    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup>deadline) throw new TimeoutException("Arena QA phase "+phase);
            if (phase==99)
            {
                if (EditorApplication.isPlaying) return;
                EditorApplication.update-=Tick;
                Directory.CreateDirectory("Builds/Validation"); File.WriteAllText("Builds/Validation/Phase10Arena.json",JsonUtility.ToJson(report,true));
                if(mesh!=null) Object.DestroyImmediate(mesh);
                if(report.errors.Count>0) EditorApplication.Exit(1); else SplatPlayModeSmoke.Begin();
                return;
            }
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (phase==0)
            {
                session=Object.FindAnyObjectByType<GameSession>(); modes=Object.FindAnyObjectByType<TargetModeController>();
                if(session==null || modes==null) return;
                preview=Object.FindAnyObjectByType<AvatarPreviewUI>(FindObjectsInactive.Include);
                Check(preview!=null,"Offline Avatar Creator is wired into the existing menu");
                preview.Open(); Check(preview.IsOpen,"Included avatar opens in a real 3D preview");
                phase=50;next=EditorApplication.timeSinceStartup+.4;
            }
            if (session.IsPlaying && Time.fixedTimeAsDouble>lastFixed)
            {
                double dt=Time.fixedTimeAsDouble-lastFixed;
                float speed=(body.position-previousPosition).magnitude/(float)dt;
                report.maximumSpeed=Mathf.Max(report.maximumSpeed,speed); report.physicsSamples++;
                previousPosition=body.position; lastFixed=Time.fixedTimeAsDouble;
                report.minimumX=Mathf.Min(report.minimumX,body.position.x); report.maximumX=Mathf.Max(report.maximumX,body.position.x);
                report.minimumZ=Mathf.Min(report.minimumZ,body.position.z); report.maximumZ=Mathf.Max(report.maximumZ,body.position.z);
                if (speed>3.05f) throw new InvalidOperationException("Arena speed cap: "+speed);
                if(body.position.z<5.99f || body.position.z>10.51f || Mathf.Abs(body.position.x)>3.01f || Mathf.Abs(body.position.y-1.23f)>.005f)
                    throw new InvalidOperationException("Arena position left its floor/camera corridor: "+body.position);
                var renderer=Object.FindAnyObjectByType<AvatarTarget>().GetComponentInChildren<SkinnedMeshRenderer>();
                renderer.BakeMesh(mesh);
                foreach(Vector3 vertex in mesh.vertices) report.lowestMesh=Mathf.Min(report.lowestMesh,renderer.transform.TransformPoint(vertex).y);
                if(report.lowestMesh<-.015f) throw new InvalidOperationException("Animated avatar penetrates floor: "+report.lowestMesh);
                if(obstacle!=null)
                    foreach(Collider part in body.GetComponentsInChildren<Collider>())
                        if(Physics.ComputePenetration(part,part.transform.position,part.transform.rotation,obstacle.GetComponent<Collider>(),obstacle.transform.position,obstacle.transform.rotation,out _,out float depth) && depth>.005f)
                            throw new InvalidOperationException("Avatar penetrates a solid obstacle: "+depth);
                Vector3 view=Camera.main.WorldToViewportPoint(body.position);
                if(view.x<.04f || view.x>.96f || view.y<.04f || view.y>.88f) throw new InvalidOperationException("Avatar leaves visible arena");
            }
            if(EditorApplication.timeSinceStartup<next) return;
            switch(phase)
            {
                case 50:
                    Check(GameObject.Find("AvatarPreviewModel").GetComponentsInChildren<Collider>().Length==0,"Preview has no gameplay collision geometry");
                    var image=preview.GetComponentInChildren<RawImage>();
                    var rt=(RenderTexture)image.texture;var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);var old=RenderTexture.active;
                    try {RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pixels.Apply();File.WriteAllBytes("Builds/Validation/AvatarPreview.png",pixels.EncodeToPNG());}
                    finally{RenderTexture.active=old;Object.Destroy(pixels);}
                    preview.GetComponentsInChildren<Button>().Single(b=>b.name=="Face").onClick.Invoke();
                    preview.SendMessage("LateUpdate");GameObject.Find("AvatarPreviewCamera").GetComponent<Camera>().Render();
                    var face=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    try{RenderTexture.active=rt;face.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);face.Apply();File.WriteAllBytes("Builds/Validation/AvatarPreviewFace.png",face.EncodeToPNG());}
                    finally{RenderTexture.active=old;Object.Destroy(face);}
                    Check((float)typeof(AvatarPreviewUI).GetField("lookHeight",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(preview)>2,"Face preview focuses on the actual 3D head");
                    var distanceField=typeof(AvatarPreviewUI).GetField("distance",BindingFlags.Instance|BindingFlags.NonPublic);
                    float before=(float)distanceField.GetValue(preview);
                    preview.OnScroll(new PointerEventData(EventSystem.current){scrollDelta=Vector2.up});
                    Check((float)distanceField.GetValue(preview)<before,"Preview zoom responds through the real input handler");
                    preview.OnDrag(new PointerEventData(EventSystem.current){pressPosition=RectTransformUtility.WorldToScreenPoint(null,image.transform.position),delta=new Vector2(80,0)});
                    Check(Math.Abs((float)typeof(AvatarPreviewUI).GetField("yaw",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(preview))>1,"Preview drag rotates its orbit");
                    preview.GetComponentsInChildren<Button>().Single(b=>b.name=="Use avatar").onClick.Invoke();
                    Check(modes.CurrentMode==TargetMode.Avatar && !preview.IsOpen,"Accepting the included avatar selects it and closes the creator");
                    phase=51;next=EditorApplication.timeSinceStartup+.2;break;
                case 51:
                    Check(GameObject.Find("AvatarPreviewCamera")==null && GameObject.Find("AvatarPreviewModel")==null,"Preview closes without camera/model leaks");
                    mover=modes.ActiveTarget;body=mover.GetComponent<Rigidbody>();mesh=new Mesh();session.StartRound();
                    Check(mover.UsesArena,"Avatar uses the grounded X/Z policy");
                    Check(GameObject.Find("Environment/ArcadeDecor").GetComponentsInChildren<Collider>().Length==0,"Arcade decoration never blocks shots or movement");
                    preview.Open();Check(!preview.IsOpen,"Avatar Creator cannot open during a round");
                    next=EditorApplication.timeSinceStartup+16;previousPosition=body.position;lastFixed=Time.fixedTimeAsDouble;phase=1;break;
                case 1:
                    Check(report.maximumX-report.minimumX>.5f && report.maximumZ-report.minimumZ>.5f,"Real FixedUpdate produces horizontal and depth traversal");
                    Check(mover.Difficulty>=1,"Difficulty reaches Medium in a live round");
                    Check(report.physicsSamples>100 && report.maximumSpeed<=3.05f,"Native traversal stays below the 3 m/s cap");
                    Check(report.lowestMesh>=-.015f,"Moving/crouching mesh stays above the floor within 1.5 cm tolerance");
                    session.PauseRound(); pausedPosition=body.position; pausedTime=session.RemainingSeconds;
                    phase=2; next=EditorApplication.timeSinceStartup+.6; break;
                case 2:
                    Check(body.position==pausedPosition && Math.Abs(session.RemainingSeconds-pausedTime)<.001f,"Pause freezes X/Z movement and timer");
                    session.ResumeRound();
                    object clock=typeof(GameSession).GetField("clock",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session);
                    clock.GetType().GetField("endsAt",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(clock,Time.timeAsDouble+13.5);
                    phase=3; next=EditorApplication.timeSinceStartup+.3; break;
                case 3:
                    Check(mover.Difficulty==2,"Hard difficulty follows the existing elapsed-round thresholds");
                    CaptureArena();
                    object oldClock=typeof(GameSession).GetField("clock",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session);
                    oldClock.GetType().GetMethod("FinishIfExpired").Invoke(oldClock,new object[]{double.MaxValue});
                    session.StartRound();
                    Check((body.position-mover.StartingPosition).sqrMagnitude<.000001f,"Retry immediately resets both X and Z without a travel jump");
                    previousPosition=body.position; lastFixed=Time.fixedTimeAsDouble; phase=4; next=EditorApplication.timeSinceStartup+.2; break;
                case 4:
                    Check(mover.Difficulty==0,"Retry resets difficulty");
                    obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="QA_Obstacle";
                    Vector3 direction=mover.PlanarVelocity.sqrMagnitude>.001f ? mover.PlanarVelocity.normalized : Vector3.right;
                    obstacle.transform.position=body.position+direction*1.1f;obstacle.transform.position=new Vector3(obstacle.transform.position.x,1,obstacle.transform.position.z);
                    obstacle.transform.localScale=new Vector3(.4f,2,.4f);Physics.SyncTransforms();
                    Check(body.SweepTest(direction,out _,2,QueryTriggerInteraction.Ignore),"Native physics detects a solid obstacle in the travel corridor");
                    phase=5;next=EditorApplication.timeSinceStartup+2;break;
                case 5:
                    Check(true,"Target moves or stops safely without penetrating a solid obstacle");
                    Object.Destroy(obstacle);obstacle=null;
                    phase=99; EditorApplication.isPlaying=false; break;
            }
        }
        catch(Exception exception)
        { report.errors.Add(exception.ToString()); Time.timeScale=1; phase=99; EditorApplication.isPlaying=false; }
    }
    private static void CaptureArena()
    {
        var camera=Camera.main; var render=new RenderTexture(1280,720,24);render.Create();
        var texture=new Texture2D(1280,720,TextureFormat.RGB24,false); var previous=RenderTexture.active;
        try { camera.targetTexture=render; camera.Render();RenderTexture.active=render;texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();
            Directory.CreateDirectory("Builds/Validation");File.WriteAllBytes("Builds/Validation/Phase10Arena.png",texture.EncodeToPNG()); }
        finally { camera.targetTexture=null;RenderTexture.active=previous;render.Release();Object.Destroy(render);Object.Destroy(texture); }
    }
}
