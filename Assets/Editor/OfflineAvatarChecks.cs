using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Synthetic fixtures only: these checks do not measure portrait likeness or Android inference.
public static class OfflineAvatarChecks
{
    [Serializable] private sealed class Report {public List<string> passed=new List<string>();public List<string> errors=new List<string>();public string scope="Native Unity mesh/storage/UI using synthetic fixtures; device and likeness review required";}
    private static Report report;private static int phase;private static double deadline,next;
    private static AvatarPreviewUI creator;private static OfflineFacePrototypeUI ui;
    private static OfflineAvatarData fixture;
    private static TargetModeController modes;private static GameSession session;private static GameObject projectile;private static Vector3 targetPosition;
    private static T Field<T>(object value,string name)=>(T)value.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(value);
    private static void Call(object value,string name,params object[] args)=>value.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(value,args);
    private static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);report.passed.Add(name);}
    public static void Run()
    {
        if(!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))throw new InvalidOperationException("Disposable project only");
        report=new Report();
        try{GeometryAndStorage();EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");phase=0;deadline=EditorApplication.timeSinceStartup+120;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
        catch(Exception e){Fail(e);}
    }
    public static void GeometryOnly()
    {
        if(!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))throw new InvalidOperationException("Disposable project only");
        report=new Report();try{GeometryAndStorage();Write();}catch(Exception e){Fail(e);}
    }
    private static OfflineFaceEvent Face()
    {
        var template=OfflineHeadTemplate.Load();var face=new OfflineFaceEvent{stage="measured",width=512,height=512,faces=1,landmarks=new float[478*3]};
        for(int i=0;i<478;i++){Vector3 p=template.canonical[Math.Min(i,467)];face.landmarks[i*3]=.5f+p.x*.32f;face.landmarks[i*3+1]=.36f-p.y*.32f;face.landmarks[i*3+2]=-p.z*.32f;}
        return face;
    }
    private static void GeometryAndStorage()
    {
        var template=OfflineHeadTemplate.Load();Check(template!=null && template.mesh.isReadable,"Prepared template loads with readable mesh");
        Check(template.mesh.vertexCount<20000 && template.canonical.Length==468,"Mobile mesh budget and canonical landmark count");
        var face=Face();Check(OfflineFaceMeasurements.Validate(face)==null,"Synthetic face passes real landmark validation");
        Vector3[] normalized=OfflineHeadGeometry.Normalize(face);
        fixture=new OfflineAvatarData{shape=OfflineHeadGeometry.Flatten(normalized),faceUV=new float[936]};
        for(int i=0;i<468;i++){fixture.faceUV[i*2]=face.landmarks[i*3];fixture.faceUV[i*2+1]=1-face.landmarks[i*3+1];}
        var image=new Texture2D(512,512,TextureFormat.RGB24,false);var colors=new Color32[512*512];for(int i=0;i<colors.Length;i++)colors[i]=new Color(.62f,.45f,.36f);
        // A non-personal grid makes any UV discontinuities visible in the rendering artifact.
        for(int y=0;y<512;y++)for(int x=0;x<512;x++)if(x%32<2||y%32<2)colors[y*512+x]=new Color(.42f,.28f,.22f);
        image.SetPixels32(colors);image.Apply();byte[] png=image.EncodeToPNG();Object.DestroyImmediate(image);
        fixture.atlasPng=Convert.ToBase64String(png);fixture.atlasSha256=OfflineAvatarStore.Digest(png);
        Check(OfflineAvatarStore.Validate(fixture)==null,"Valid derived face atlas and schema accepted");
        Vector3[] basis=OfflineHeadGeometry.Deform(template,fixture),source=template.mesh.vertices;
        int body=0;for(int i=0;i<basis.Length;i++)if(template.influence[i]==0){CheckVertex(basis[i]==source[i]);body++;}
        Check(body>1000,"Body vertices remain exactly unchanged");
        for(int control=0;control<10;control++)
        {fixture.customization[control]=.25f;var changed=OfflineHeadGeometry.Deform(template,fixture);Check(changed.Where((v,i)=>(v-basis[i]).sqrMagnitude>1e-12f).Any(),"Control "+OfflineHeadGeometry.FeatureNames[control]+" deforms actual geometry");fixture.customization[control]=0;}
        Check(OfflineHeadGeometry.Deform(template,fixture).SequenceEqual(basis),"Zero customization restores exact photo-fit baseline");
        for(int sign=-1;sign<=1;sign+=2)
        {
            for(int i=0;i<10;i++)fixture.customization[i]=sign*.25f;
            Vector3[] extreme=OfflineHeadGeometry.Deform(template,fixture);
            foreach(var v in extreme)CheckVertex(OfflineFaceMeasurements.Finite(v.x)&&OfflineFaceMeasurements.Finite(v.y)&&OfflineFaceMeasurements.Finite(v.z));
            int[] triangles=template.mesh.triangles;int flipped=0;
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                Vector3 before=Vector3.Cross(source[b]-source[a],source[c]-source[a]),after=Vector3.Cross(extreme[b]-extreme[a],extreme[c]-extreme[a]);
                if(before.sqrMagnitude>1e-16f && Vector3.Dot(before,after)<=0)flipped++;
            }
            Check(flipped==0,"No inverted triangles at combined control extreme "+sign+" (found "+flipped+")");
        }
        Array.Clear(fixture.customization,0,10);Check(true,"Combined customization extremes remain finite");
        var changedShape=(float[])fixture.shape.Clone();fixture.shape[1*3+2]+=.15f;Check(!OfflineHeadGeometry.Deform(template,fixture).SequenceEqual(basis),"Measured nose depth changes head geometry");fixture.shape=changedShape;
        string root=Path.GetFullPath("Builds/Validation/OfflineAvatarStoreFixture");OfflineAvatarStore.DeleteAt(root);
        Check(OfflineAvatarStore.SaveAt(root,fixture,out string error),"Atomic local save succeeds");
        Check(OfflineAvatarStore.LoadAt(root)?.atlasSha256==fixture.atlasSha256,"Local save/load round trip");
        Check(OfflineAvatarStore.SaveAt(root,fixture,out error),"Replacing previous save succeeds");
        string path=Path.Combine(root,"avatar.json");File.Copy(path,path+".bak",true);File.WriteAllText(path,"{broken");
        Check(OfflineAvatarStore.LoadAt(root)!=null,"Corrupt primary recovers valid backup");
        File.Delete(path+".bak");Check(OfflineAvatarStore.LoadAt(root)==null,"Corrupt save safely rejected");
        fixture.customization[0]=float.NaN;Check(!OfflineAvatarStore.SaveAt(root,fixture,out error),"Non-finite data rejected before save");fixture.customization[0]=0;
        Check(OfflineAvatarStore.DeleteAt(root)&&!Directory.GetFiles(root).Any(),"Delete removes avatar and temporary/backup files");
        Color skin;var atlas=OfflineHeadGeometry.FaceAtlas(face,colors,512,512,System.Threading.CancellationToken.None,out skin);
        Check(atlas.Length==512*512 && ((Color)atlas[0]-skin).maxColorComponent<.02f,"Face atlas replaces pixels outside face oval");
        try{OfflineHeadGeometry.FaceAtlas(face,colors,512,512,new System.Threading.CancellationToken(true),out skin);throw new Exception("Cancellation ignored");}catch(OperationCanceledException){Check(true,"Atlas generation respects cancellation");}
    }
    private static void CheckVertex(bool ok){if(!ok)throw new InvalidOperationException("Invalid or changed body vertex");}
    private static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Offline avatar native checks");
            if(EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            switch(phase)
            {
                case 0:
                    if(!EditorApplication.isPlaying)return;creator=Object.FindAnyObjectByType<AvatarPreviewUI>(FindObjectsInactive.Include);if(creator==null)return;
                    creator.Open();creator.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Photo prototype").onClick.Invoke();
                    ui=Object.FindAnyObjectByType<OfflineFacePrototypeUI>(FindObjectsInactive.Include);Field<Toggle>(ui,"authorization").isOn=true;
                    var gate=Field<OfflineFaceOperation>(ui,"operation");int id=gate.Begin();
                    ui.Receive(JsonUtility.ToJson(new OfflineFaceEvent{operation=id,stage="preview",width=512,height=512,preview=fixture.atlasPng}));
                    var face=Face();face.operation=id;ui.Receive(JsonUtility.ToJson(face));phase=1;break;
                case 1:
                    if(Field<OfflineAvatarData>(ui,"draft")==null)return;
                    Check(Field<Text>(ui,"status").text.Contains("Approximate photo fit generated"),"Real worker completion reaches generated 3D preview");
                    Check(Object.FindObjectsByType<OfflineAvatarVisual>().Length==1,"Personalized skinned visual exists in preview");
                    Check(Object.FindObjectsByType<Camera>().Count(c=>c.name=="AvatarPreviewCamera")==1,"Creation reuses one preview camera");
                    Field<Slider[]>(ui,"sliders")[0].value=.2f;Call(ui,"Undo");Check(Field<OfflineAvatarData>(ui,"draft").customization[0]==0,"Undo restores previous control");
                    Field<Slider[]>(ui,"sliders")[7].value=.2f;Call(ui,"ResetFeatures");Check(Field<OfflineAvatarData>(ui,"draft").customization.All(v=>v==0),"Reset restores photo-fit controls");
                    phase=2;next=EditorApplication.timeSinceStartup+.6;break;
                case 2:
                    GameObject.Find("AvatarPreviewCamera").GetComponent<Camera>().Render();
                    typeof(Phase10UIChecks).GetMethod("CaptureCanvas",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{"OfflineAvatarGenerated"});
                    Check(Field<Texture2D>(ui,"preview")==null,"Source photo released after baking derived face atlas");
                    ui.Clear();Check(Field<OfflineAvatarData>(ui,"draft")==null&&!Field<OfflineFaceOperation>(ui,"operation").Active,"Clear discards unsaved face and invalidates callbacks");
                    creator.Close();creator.Close();Check(!creator.IsOpen,"Both creation and main preview close cleanly");
                    modes=Object.FindAnyObjectByType<TargetModeController>();
                    // Inject only the disposable in-memory library: do not touch real user saves.
                    typeof(TargetModeController).GetField("savedAvatar",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(modes,fixture);
                    typeof(TargetModeController).GetField("libraryLoaded",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(modes,true);
                    Check(modes.SelectAvatar(true),"Saved personalized avatar activates through existing target controller");
                    Check(modes.ActiveTarget.GetComponent<AvatarTarget>()!=null && modes.ActiveTarget.GetComponentInChildren<OfflineAvatarVisual>()!=null,"Generated head retains existing animated physics target");
                    Check(modes.ActiveTarget.GetComponentsInChildren<AvatarHitRegion>().Length==3,"Head/body/leg scoring regions preserved");
                    session=Object.FindAnyObjectByType<GameSession>();session.StartRound();modes.ActiveTarget.SetMovementEnabled(false);Physics.SyncTransforms();
                    var launcher=Object.FindAnyObjectByType<ProjectileLauncher>();
                    var prefab=(GameObject)new SerializedObject(launcher).FindProperty("projectilePrefab").objectReferenceValue;
                    Vector3 head=modes.ActiveTarget.GetComponentInChildren<SphereCollider>().bounds.center;
                    projectile=Object.Instantiate(prefab,head-Vector3.forward*.7f,Quaternion.identity);
                    Call(projectile.GetComponent<TomatoImpact>(),"SetScoreManager",Object.FindAnyObjectByType<GameScore>());
                    var body=projectile.GetComponent<Rigidbody>();body.useGravity=false;body.linearVelocity=Vector3.forward*8;
                    phase=3;next=EditorApplication.timeSinceStartup+.5;break;
                case 3:
                    Check(projectile==null&&Object.FindAnyObjectByType<GameScore>().CurrentScore==10,"Real tomato scores exactly once on personalized head");
                    Check(modes.ActiveTarget.GetComponentInChildren<ParticleSystem>()!=null,"Personalized hit retains existing reaction burst");
                    modes.ActiveTarget.SetMovementEnabled(true);targetPosition=modes.ActiveTarget.transform.position;phase=4;next=EditorApplication.timeSinceStartup+.4;break;
                case 4:
                    Check(Vector3.Distance(targetPosition,modes.ActiveTarget.transform.position)>.001f,"Personalized target moves through existing arena system");
                    session.PauseRound();targetPosition=modes.ActiveTarget.transform.position;phase=5;next=EditorApplication.timeSinceStartup+.3;break;
                case 5:
                    Check(Vector3.Distance(targetPosition,modes.ActiveTarget.transform.position)<.001f,"Pause freezes personalized target");
                    session.ResumeRound();FinishRound();session.StartRound();phase=6;next=EditorApplication.timeSinceStartup+.06;break;
                case 6:
                    Check(modes.PersonalizedSelected && modes.ActiveTarget.GetComponentInChildren<OfflineAvatarVisual>()!=null && Vector3.Distance(modes.ActiveTarget.transform.position,modes.ActiveTarget.StartingPosition)<.2f,"Retry retains personalized head and resets target position");
                    FinishRound();Check(modes.SelectAvatar(false),"Included avatar remains available");EditorApplication.isPlaying=false;phase=7;break;
                case 7: if(EditorApplication.isPlaying)return;EditorApplication.update-=Tick;Write();OfflineFacePrototypeChecks.RunChecksOnly();break;
            }
        }
        catch(Exception e){Fail(e);}
    }
    private static void FinishRound(){object clock=Field<object>(session,"clock");clock.GetType().GetMethod("FinishIfExpired").Invoke(clock,new object[]{double.MaxValue});}
    private static void Write(){Directory.CreateDirectory("Builds/Validation");File.WriteAllText("Builds/Validation/OfflineAvatarNativeChecks.json",JsonUtility.ToJson(report,true));}
    private static void Fail(Exception e){EditorApplication.update-=Tick;report.errors.Add(e.ToString());Write();Debug.LogException(e);EditorApplication.Exit(1);}
}
