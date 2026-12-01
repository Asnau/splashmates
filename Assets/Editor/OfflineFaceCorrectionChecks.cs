using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using Object=UnityEngine.Object;

public static class OfflineFaceCorrectionChecks
{
    [Serializable]class Report{public List<string> passed=new List<string>(),errors=new List<string>();public int visibleTriangles,collapsed,folded,excludedEdgeOnTriangles;public string scope="Native synthetic geometry/storage/render checks; no personal photo or physical Android inference";}
    static Report report;
    static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);report.passed.Add(label);}
    public static void GeometryOnly()=>Run(false);
    public static void RunAll(){Run(true);if(report.errors.Count==0)OfflineAvatarChecks.Run();}
    static void Run(bool graphics)
    {
        if(!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))throw new InvalidOperationException("Disposable project only");
        report=new Report();
        try
        {
            var t=OfflineHeadTemplate.Load();Check(t!=null&&!t.IsLegacy,"V2 template loads independently");Check(OfflineHeadTemplate.Load(OfflineHeadTemplate.LegacyRevision)!=null,"Legacy resource retained");
            var data=Fixture(t);Vector2[] uv=OfflineHeadGeometry.PhotoUV(t,data);Vector3[] vertices=t.mesh.vertices,normals=t.mesh.normals;int[] tris=t.mesh.triangles;
            Color[] colors=new Color[vertices.Length];
            for(int i=0;i<vertices.Length;i++)colors[i]=new Color(t.photoCoverage[i]*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.5f,.1f,Vector3.Dot(normals[i],t.forward))),0,0,1);
            for(int i=0;i<tris.Length;i+=3)
            {
                int a=tris[i],b=tris[i+1],c=tris[i+2];if(Mathf.Min(colors[a].r,Mathf.Min(colors[b].r,colors[c].r))<.5f)continue;
                Vector3 deltaB=vertices[b]-vertices[a],deltaC=vertices[c]-vertices[a];if(Mathf.Abs(Vector3.Dot(Vector3.Cross(deltaB,deltaC).normalized,t.forward))<=.05f){report.excludedEdgeOnTriangles++;continue;}float source=Vector3.Dot(deltaB,t.right)*Vector3.Dot(deltaC,t.up)-Vector3.Dot(deltaB,t.up)*Vector3.Dot(deltaC,t.right);if(Mathf.Abs(source)<1e-12f)continue;
                float target=Cross(uv[b]-uv[a],uv[c]-uv[a]);report.visibleTriangles++;if(Mathf.Abs(target)<1e-10)report.collapsed++;else if(source*target<0)report.folded++;
            }
            Check(report.visibleTriangles>500,"Textured face has substantive validated coverage");Check(report.collapsed==0,"No collapsed UV triangles in covered canonical fixture");Check(report.folded==0,"No UV orientation reversals in covered canonical fixture");
            var shifted=(float[])data.faceUV.Clone();data.faceUV[33*2]=data.faceUV[263*2];data.faceUV[33*2+1]=data.faceUV[263*2+1];bool rejected=false;try{OfflineHeadGeometry.PhotoUV(t,data);}catch(InvalidOperationException){rejected=true;}Check(rejected,"Malformed subject cage rejected before rendering");data.faceUV=shifted;
            var missing=new OfflineFaceEvent();JsonUtility.FromJsonOverwrite("{\"width\":512,\"height\":512,\"stage\":\"measured\"}",missing);Check(OfflineFaceMeasurements.Validate(missing)=="InvalidResult","Missing face count is not interpreted as no face");
            var sample=OfflineHeadGeometry.Bilinear(new Color32[]{Color.black,Color.white,Color.black,Color.white},2,2,.5f,.5f);Check(Mathf.Abs(sample.r-.735357f)<.001f,"Bilinear interpolation operates in linear light at pixel centers");
            data.template=OfflineHeadTemplate.LegacyRevision;Check(OfflineAvatarStore.Validate(data)==null,"Legacy save remains schema compatible");string legacyRoot="Builds/Validation/LegacySaveFixture";Check(OfflineAvatarStore.SaveAt(legacyRoot,data,out string saveError)&&OfflineAvatarStore.LoadAt(legacyRoot)?.template==OfflineHeadTemplate.LegacyRevision,"Legacy revision survives atomic save/load");OfflineAvatarStore.DeleteAt(legacyRoot);data.template=OfflineHeadTemplate.Revision;
            var face=Face(t);var pixels=new Color32[512*512];for(int y=0;y<512;y++)for(int x=0;x<512;x++)pixels[y*512+x]=new Color(x/511f,y/511f,.2f,1);
            Color skin;Color32[] atlas=OfflineHeadGeometry.FaceAtlas(face,pixels,512,512,System.Threading.CancellationToken.None,out skin);int boundary=Array.FindIndex(atlas,p=>p.a>64&&p.a<192);Check(boundary>=0,"Face relative feather produces fractional coverage");Color rgb=OfflineHeadGeometry.Bilinear(pixels,512,512,(boundary%512+.5f)/512,(boundary/512+.5f)/512);Check(Mathf.Abs(atlas[boundary].r/255f-rgb.r)<.005f&&Mathf.Abs(atlas[boundary].g/255f-rgb.g)<.005f,"Feathered atlas retains straight photo RGB without a skin premix");Check(atlas[0].a==0&&Mathf.Abs(atlas[0].r/255f-skin.r)<.005f,"Outside oval pixels contain neutral fill and no original background");
            if(graphics){RenderCoverage();VerifyVisuals(t,data);}
        }
        catch(Exception e){report.errors.Add(e.ToString());Debug.LogException(e);}
        Directory.CreateDirectory("Builds/Validation");File.WriteAllText("Builds/Validation/OfflineFaceCorrections.json",JsonUtility.ToJson(report,true));if(report.errors.Count>0)EditorApplication.Exit(1);
    }
    public static OfflineFaceEvent Face(OfflineHeadTemplate t){var f=new OfflineFaceEvent{faces=1,width=512,height=512,landmarks=new float[478*3]};for(int i=0;i<478;i++){var p=t.canonical[Math.Min(i,467)];f.landmarks[i*3]=.5f+p.x*.32f;f.landmarks[i*3+1]=.36f-p.y*.32f;f.landmarks[i*3+2]=-p.z*.32f;}return f;}
    public static OfflineAvatarData Fixture(OfflineHeadTemplate t){var f=Face(t);var data=new OfflineAvatarData{shape=OfflineHeadGeometry.Flatten(OfflineHeadGeometry.Normalize(f)),faceUV=new float[936]};for(int i=0;i<468;i++){data.faceUV[i*2]=f.landmarks[i*3];data.faceUV[i*2+1]=1-f.landmarks[i*3+1];}var tex=new Texture2D(512,512,TextureFormat.RGBA32,false);var p=new Color32[512*512];for(int i=0;i<p.Length;i++)p[i]=new Color(.62f,.45f,.36f,1);tex.SetPixels32(p);tex.Apply();byte[] png=tex.EncodeToPNG();Object.DestroyImmediate(tex);data.atlasPng=Convert.ToBase64String(png);data.atlasSha256=OfflineAvatarStore.Digest(png);return data;}
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    static void VerifyVisuals(OfflineHeadTemplate t,OfflineAvatarData data)
    {
        var d=AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>("Assets/_Project/Avatars/GenericAvatarDefinition.asset");var go=Object.Instantiate(d.targetPrefab.GetComponent<AvatarTarget>().VisualAnimator.gameObject);
        try{var animator=go.GetComponent<Animator>();animator.Rebind();animator.Update(0);var r=go.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x=>x.name==t.rendererName);File.WriteAllLines("Builds/Validation/GenericMaterialBindings.txt",r.sharedMaterials.Select(m=>m.name+" -> "+(m.GetTexture("_BaseMap")!=null?m.GetTexture("_BaseMap").name:"none")));Check(r.sharedMaterials[t.headMaterial].GetTexture("_BaseMap")==t.originalHeadTexture,"Generic import binds head material to the licensed head texture");Check(OfflineAvatarVisual.Apply(go,data,out string error),"V2 visual applies to original skeleton: "+error);Check(r.sharedMaterials[t.headMaterial].GetTexture("_BaseMap")==t.originalHeadTexture,"Head base texture is explicitly the licensed head, not clothing");int head=Array.FindIndex(r.bones,b=>b.name=="Bip01 Head");Matrix4x4 m=r.bones[head].localToWorldMatrix*r.sharedMesh.bindposes[head];Check(m.MultiplyVector(t.right).x>0,"Corrected canonical right projects to neutral screen right");CaptureViews(go,r,t,m);}
        finally{Object.DestroyImmediate(go);}
    }
    static void CaptureViews(GameObject go,SkinnedMeshRenderer renderer,OfflineHeadTemplate t,Matrix4x4 matrix)
    {
        foreach(var node in go.GetComponentsInChildren<Transform>(true))node.gameObject.layer=30;
        var atlas=new Texture2D(512,512,TextureFormat.RGBA32,false);var pixels=new Color32[512*512];for(int y=0;y<512;y++)for(int x=0;x<512;x++)pixels[y*512+x]=x<256?new Color(.85f,.1f,.05f,1):new Color(.05f,.1f,.85f,1);atlas.SetPixels32(pixels);atlas.Apply();File.WriteAllBytes("Builds/Validation/PhotoFixes_SyntheticInput.png",atlas.EncodeToPNG());
        foreach(Material mat in renderer.sharedMaterials)if(mat.HasProperty("_FaceMap"))mat.SetTexture("_FaceMap",atlas);
        var cameraObject=new GameObject("AsymmetricMappingCamera");var camera=cameraObject.AddComponent<Camera>();Vector3 center=matrix.MultiplyPoint3x4(t.center),front=matrix.MultiplyVector(t.forward).normalized;
        camera.transform.position=center+front*2;camera.transform.LookAt(center,matrix.MultiplyVector(t.up));camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.gray;camera.orthographic=true;camera.orthographicSize=t.eyeScale*1.6f*go.transform.lossyScale.x;
        var rt=new RenderTexture(1024,1024,24);rt.Create();camera.targetTexture=rt;var image=new Texture2D(1024,1024,TextureFormat.RGB24,false);var old=RenderTexture.active;
        try
        {
            foreach(int mode in new[]{0,1,2,3,4,5})
            {
                go.GetComponent<OfflineAvatarVisual>().SetDebugView(mode);camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1024,1024),0,0);image.Apply();File.WriteAllBytes("Builds/Validation/PhotoFixes_View"+mode+".png",image.EncodeToPNG());
                if(mode==1){Color left=image.GetPixel(415,1023-745),right=image.GetPixel(615,1023-745);Check(left.r>left.b+.1f&&right.b>right.r+.1f,"Asymmetric photo colors render on the correct left and right cheeks");}
            }
        }
        finally{RenderTexture.active=old;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(atlas);}
    }
    static void RenderCoverage()
    {
        var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=30;var mesh=Object.Instantiate(quad.GetComponent<MeshFilter>().sharedMesh);mesh.colors=Enumerable.Repeat(Color.white,mesh.vertexCount).ToArray();mesh.uv2=mesh.uv;quad.GetComponent<MeshFilter>().sharedMesh=mesh;
        var material=new Material(Resources.Load<Shader>("OfflineFaceBlend"));var photo=new Texture2D(1,1,TextureFormat.RGBA32,false,true);photo.SetPixel(0,0,new Color(.8f,.4f,.2f,.5f));photo.Apply();material.SetTexture("_FaceMap",photo);material.SetTexture("_BaseMap",Texture2D.whiteTexture);material.SetFloat("_DebugView",1);quad.GetComponent<Renderer>().sharedMaterial=material;
        var cameraObject=new GameObject("ColorCheckCamera");var camera=cameraObject.AddComponent<Camera>();camera.transform.position=Vector3.back*2;camera.orthographic=true;camera.orthographicSize=1;camera.cullingMask=1<<30;var rt=new RenderTexture(16,16,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);rt.Create();camera.targetTexture=rt;var output=new Texture2D(16,16,TextureFormat.RGBAFloat,false,true);var previous=RenderTexture.active;
        try{camera.Render();RenderTexture.active=rt;output.ReadPixels(new Rect(0,0,16,16),0,0);output.Apply();Color color=output.GetPixel(8,8);Check(Mathf.Abs(color.r-.49f)<.005f&&Mathf.Abs(color.g-.29f)<.005f&&Mathf.Abs(color.b-.19f)<.005f,"GPU shader applies straight photo alpha once in linear light");}
        finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(output);Object.DestroyImmediate(rt);Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(quad);Object.DestroyImmediate(mesh);Object.DestroyImmediate(material);Object.DestroyImmediate(photo);}
    }
}
