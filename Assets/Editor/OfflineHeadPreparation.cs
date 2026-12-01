using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class OfflineHeadPreparation
{
    private const string AssetPath="Assets/Resources/OfflineHeadTemplate.asset", MeshPath="Assets/Resources/OfflineHead.mesh";
    private struct Vertex {public Vector3 p,n;public Vector4 tangent;public Vector2 uv;public BoneWeight bone;public float influence;public bool photo;}
    [MenuItem("Tools/Splat/Prepare offline head template")]
    public static void Prepare() => OfflineHeadPreparationV2.Prepare();
    private static void PrepareLegacyReference()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Leave Play Mode first.");
        var definition=AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>("Assets/_Project/Avatars/GenericAvatarDefinition.asset");
        if(definition==null || !definition.IsReady)throw new InvalidOperationException("Prepared generic avatar is required.");
        GameObject root=Object.Instantiate(definition.targetPrefab);
        try
        {
            var animator=root.GetComponent<AvatarTarget>().VisualAnimator;
            var renderer=animator.GetComponentsInChildren<SkinnedMeshRenderer>(true).First();
            Mesh original=renderer.sharedMesh;Vector3[] positions=original.vertices,normals=original.normals;Vector4[] tangents=original.tangents;
            Vector2[] uv=original.uv;BoneWeight[] bones=original.boneWeights;
            Transform[] hierarchy=animator.GetComponentsInChildren<Transform>(true);
            Transform head=hierarchy.Single(t=>t.name=="Bip01 Head"),left=hierarchy.Single(t=>t.name=="Bip01 L UpperArm"),right=hierarchy.Single(t=>t.name=="Bip01 R UpperArm");
            int headIndex=Array.IndexOf(renderer.bones,head);if(headIndex<0)throw new InvalidOperationException("Head skin bone missing.");
            var template=ScriptableObject.CreateInstance<OfflineHeadTemplate>();
            ReadCanonical(out template.canonical,out template.canonicalTriangles);
            Vector3 axisR=renderer.transform.InverseTransformDirection((right.position-left.position).normalized).normalized;
            Vector3 axisU=renderer.transform.InverseTransformDirection(root.transform.up).normalized;
            Vector3 axisF=Vector3.Cross(axisR,axisU).normalized;
            float minX=float.MaxValue,maxX=float.MinValue,minY=minX,maxY=maxX,maxZ=maxX;int headVertices=0;
            var weight=new float[positions.Length];
            for(int i=0;i<positions.Length;i++)
            {
                weight[i]=HeadWeight(bones[i],headIndex);
                if(weight[i]<.5f)continue;headVertices++;
                float x=Vector3.Dot(positions[i],axisR),y=Vector3.Dot(positions[i],axisU),z=Vector3.Dot(positions[i],axisF);
                minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);maxZ=Math.Max(maxZ,z);
            }
            if(headVertices<50)throw new InvalidOperationException("Insufficient head geometry.");
            template.eyeScale=(maxX-minX)*.54f;
            template.center=axisR*((minX+maxX)*.5f)+axisU*(minY+(maxY-minY)*.62f)+axisF*(maxZ-template.canonical[1].z*template.eyeScale);
            template.right=axisR;template.up=axisU;template.forward=axisF;template.rendererName=renderer.name;
            template.headMaterial=Array.FindIndex(renderer.sharedMaterials,m=>m!=null&&m.name.ToLowerInvariant().Contains("head"));
            if(template.headMaterial<0)throw new InvalidOperationException("Head material not identified.");
            template.faceMaterial=original.subMeshCount;
            var vertices=new List<Vertex>();
            for(int i=0;i<positions.Length;i++)vertices.Add(new Vertex {p=positions[i],n=normals[i],tangent=tangents.Length==positions.Length?tangents[i]:new Vector4(1,0,0,1),uv=uv[i],bone=bones[i],influence=weight[i]});
            var shared=new Dictionary<Vertex,int>();for(int i=0;i<vertices.Count;i++)if(!shared.ContainsKey(vertices[i]))shared[vertices[i]]=i;
            var submeshes=new List<int[]>();var painted=new List<int>();
            for(int sub=0;sub<original.subMeshCount;sub++)
            {
                if(sub!=template.headMaterial){submeshes.Add(original.GetTriangles(sub));continue;}
                var kept=new List<int>();int[] triangles=original.GetTriangles(sub);
                for(int i=0;i<triangles.Length;i+=3)
                {
                    Vertex a=vertices[triangles[i]],b=vertices[triangles[i+1]],c=vertices[triangles[i+2]];
                    // Subdivide the licensed head once, retaining its bind weights and original silhouette.
                    Vertex ab=Middle(a,b),bc=Middle(b,c),ca=Middle(c,a);
                    AddTriangle(a,ab,ca);AddTriangle(ab,b,bc);AddTriangle(ca,bc,c);AddTriangle(ab,bc,ca);
                }
                submeshes.Add(kept.ToArray());
                void AddTriangle(Vertex a,Vertex b,Vertex c)
                {
                    bool photo=a.influence>.6f&&b.influence>.6f&&c.influence>.6f&&
                        Vector3.Dot((a.n+b.n+c.n).normalized,axisF)>.22f;
                    if(photo)
                    {
                        foreach(Vertex v in new[]{a,b,c})
                        {Vector3 q=Local(template,v.p);if(q.y<template.canonical[152].y+.04f || q.y>template.canonical[10].y+.04f || q.z<-.48f)photo=false;}
                    }
                    var list=photo?painted:kept;
                    foreach(Vertex v in new[]{a,b,c}){Vertex copy=v;copy.photo=photo;if(!shared.TryGetValue(copy,out int index)){index=vertices.Count;shared[copy]=index;vertices.Add(copy);}list.Add(index);}
                }
            }
            if(painted.Count<100)throw new InvalidOperationException("Face patch was not identified; inspect the prepared head basis.");
            submeshes.Add(painted.ToArray());
            var mesh=new Mesh {name="Rocketbox personalized head derivative"};
            if(vertices.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices=vertices.Select(v=>v.p).ToArray();mesh.normals=vertices.Select(v=>v.n).ToArray();mesh.tangents=vertices.Select(v=>v.tangent).ToArray();mesh.uv=vertices.Select(v=>v.uv).ToArray();
            mesh.boneWeights=vertices.Select(v=>v.bone).ToArray();mesh.bindposes=original.bindposes;mesh.subMeshCount=submeshes.Count;
            for(int i=0;i<submeshes.Count;i++)mesh.SetTriangles(submeshes[i],i);mesh.RecalculateBounds();
            template.anchors=new int[vertices.Count*3];template.barycentric=new Vector3[vertices.Count];template.influence=new float[vertices.Count];template.photoPatch=vertices.Select(v=>v.photo).ToArray();
            template.normalGroup=new int[vertices.Count];var normalGroups=new Dictionary<Tuple<Vector3,Vector3>,int>();
            for(int i=0;i<vertices.Count;i++){var key=Tuple.Create(vertices[i].p,vertices[i].n);if(!normalGroups.TryGetValue(key,out int group)){group=i;normalGroups[key]=i;}template.normalGroup[i]=group;}
            for(int i=0;i<vertices.Count;i++)
            {
                if(vertices[i].influence<=0)continue;Vector3 p=Local(template,vertices[i].p);float best=float.MaxValue;int chosen=0;Vector3 w=Vector3.right;
                for(int k=0;k<template.canonicalTriangles.Length;k+=3)
                {
                    Vector3 bary;Vector3 nearest=Closest(p,template.canonical[template.canonicalTriangles[k]],template.canonical[template.canonicalTriangles[k+1]],template.canonical[template.canonicalTriangles[k+2]],out bary);
                    float distance=(nearest-p).sqrMagnitude;if(distance<best){best=distance;chosen=k;w=bary;}
                }
                template.barycentric[i]=w;
                for(int k=0;k<3;k++)template.anchors[i*3+k]=template.canonicalTriangles[chosen+k];
                float neck=Mathf.InverseLerp(template.canonical[152].y-.45f,template.canonical[152].y+.15f,p.y);
                template.influence[i]=vertices[i].influence*neck*Mathf.Clamp01(1-Mathf.Sqrt(best)/1.2f);
            }
            if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
            var existingMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if(existingMesh==null){AssetDatabase.CreateAsset(mesh,MeshPath);template.mesh=mesh;}else{EditorUtility.CopySerialized(mesh,existingMesh);template.mesh=existingMesh;Object.DestroyImmediate(mesh);}
            var preparationReport=new PreparationReport{sourceVertices=original.vertexCount,vertices=vertices.Count,headVertices=headVertices,paintedTriangles=painted.Count/3,headMaterial=template.headMaterial,eyeScale=template.eyeScale,center=template.center,right=axisR,up=axisU,forward=axisF};
            var existing=AssetDatabase.LoadAssetAtPath<OfflineHeadTemplate>(AssetPath);
            if(existing==null)AssetDatabase.CreateAsset(template,AssetPath);else{EditorUtility.CopySerialized(template,existing);Object.DestroyImmediate(template);}
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds/Validation");
            File.WriteAllText("Builds/Validation/OfflineHeadPreparation.json",JsonUtility.ToJson(preparationReport,true));
        }
        finally{Object.DestroyImmediate(root);}
    }
    [Serializable] private sealed class PreparationReport{public int sourceVertices,vertices,headVertices,paintedTriangles,headMaterial;public float eyeScale;public Vector3 center,right,up,forward;}
    private static Vector3 Local(OfflineHeadTemplate t,Vector3 v){v-=t.center;return new Vector3(Vector3.Dot(v,t.right),Vector3.Dot(v,t.up),Vector3.Dot(v,t.forward))/t.eyeScale;}
    private static float HeadWeight(BoneWeight w,int head) => (w.boneIndex0==head?w.weight0:0)+(w.boneIndex1==head?w.weight1:0)+(w.boneIndex2==head?w.weight2:0)+(w.boneIndex3==head?w.weight3:0);
    private static Vertex Middle(Vertex a,Vertex b)
    {
        var weights=new Dictionary<int,float>();
        foreach(BoneWeight w in new[]{a.bone,b.bone})foreach(var pair in new[]{new KeyValuePair<int,float>(w.boneIndex0,w.weight0),new KeyValuePair<int,float>(w.boneIndex1,w.weight1),new KeyValuePair<int,float>(w.boneIndex2,w.weight2),new KeyValuePair<int,float>(w.boneIndex3,w.weight3)})
        {if(!weights.ContainsKey(pair.Key))weights[pair.Key]=0;weights[pair.Key]+=pair.Value*.5f;}
        var sorted=weights.OrderByDescending(p=>p.Value).Take(4).ToArray();var bone=new BoneWeight();float total=sorted.Sum(p=>p.Value);
        if(sorted.Length>0){bone.boneIndex0=sorted[0].Key;bone.weight0=sorted[0].Value/total;}if(sorted.Length>1){bone.boneIndex1=sorted[1].Key;bone.weight1=sorted[1].Value/total;}
        if(sorted.Length>2){bone.boneIndex2=sorted[2].Key;bone.weight2=sorted[2].Value/total;}if(sorted.Length>3){bone.boneIndex3=sorted[3].Key;bone.weight3=sorted[3].Value/total;}
        return new Vertex{p=(a.p+b.p)*.5f,n=(a.n+b.n).normalized,tangent=(a.tangent+b.tangent)*.5f,uv=(a.uv+b.uv)*.5f,bone=bone,influence=(a.influence+b.influence)*.5f};
    }
    private static Vector3 Closest(Vector3 p,Vector3 a,Vector3 b,Vector3 c,out Vector3 w)
    {
        Vector3 ab=b-a,ac=c-a,ap=p-a;float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);
        if(d1<=0&&d2<=0){w=new Vector3(1,0,0);return a;}Vector3 bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);
        if(d3>=0&&d4<=d3){w=new Vector3(0,1,0);return b;}float vc=d1*d4-d3*d2;
        if(vc<=0&&d1>=0&&d3<=0){float v=d1/(d1-d3);w=new Vector3(1-v,v,0);return a+v*ab;}
        Vector3 cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);if(d6>=0&&d5<=d6){w=new Vector3(0,0,1);return c;}
        float vb=d5*d2-d1*d6;if(vb<=0&&d2>=0&&d6<=0){float v=d2/(d2-d6);w=new Vector3(1-v,0,v);return a+v*ac;}
        float va=d3*d6-d5*d4;if(va<=0&&(d4-d3)>=0&&(d5-d6)>=0){float v=(d4-d3)/((d4-d3)+(d5-d6));w=new Vector3(0,1-v,v);return b+v*(c-b);}
        float denominator=1/(va+vb+vc);float u=vb*denominator,vv=vc*denominator;w=new Vector3(1-u-vv,u,vv);return a+ab*u+ac*vv;
    }
    private static void ReadCanonical(out Vector3[] points,out int[] triangles)
    {
        using(var zip=ZipFile.OpenRead("Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/src/main/assets/face_landmarker.task"))
        using(var stream=zip.GetEntry("geometry_pipeline_metadata_landmarks.binarypb").Open())
        using(var memory=new MemoryStream())
        {
            stream.CopyTo(memory);var proto=new Proto(memory.ToArray());byte[] mesh=null;
            while(proto.More){int key=proto.Varint();if(key==10)mesh=proto.Bytes();else proto.Skip(key&7);}
            if(mesh==null)throw new InvalidDataException("Canonical mesh missing.");
            proto=new Proto(mesh);var floats=new List<float>();var indices=new List<int>();
            while(proto.More){int key=proto.Varint();if(key==29)floats.Add(proto.Float());else if(key==32)indices.Add(proto.Varint());else proto.Skip(key&7);}
            if(floats.Count!=468*5 || indices.Count%3!=0)throw new InvalidDataException("Unexpected canonical topology.");
            points=new Vector3[468];for(int i=0;i<468;i++)points[i]=new Vector3(floats[i*5],floats[i*5+1],floats[i*5+2]);
            Vector3 center=(points[33]+points[263])*.5f;float scale=Vector3.Distance(points[33],points[263]);
            for(int i=0;i<468;i++)points[i]=(points[i]-center)/scale;triangles=indices.ToArray();
        }
    }
    private sealed class Proto
    {
        readonly byte[] data;int at;public Proto(byte[] data){this.data=data;}public bool More=>at<data.Length;
        public int Varint(){int value=0;for(int shift=0;shift<35;shift+=7){if(at>=data.Length)throw new InvalidDataException();byte b=data[at++];value|=(b&127)<<shift;if((b&128)==0)return value;}throw new InvalidDataException();}
        public byte[] Bytes(){int size=Varint();if(size<0||size>data.Length-at)throw new InvalidDataException();var result=new byte[size];Array.Copy(data,at,result,0,size);at+=size;return result;}
        public float Float(){if(at+4>data.Length)throw new InvalidDataException();float value=BitConverter.ToSingle(data,at);at+=4;return value;}
        public void Skip(int type){if(type==0)Varint();else if(type==2)Bytes();else if(type==5)at+=4;else if(type==1)at+=8;else throw new InvalidDataException();if(at>data.Length)throw new InvalidDataException();}
    }
}
