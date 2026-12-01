using System;using System.Collections.Generic;using System.IO;using System.Linq;using UnityEditor;using UnityEngine;using Object=UnityEngine.Object;

// Versioned 2D anatomical correspondence. Legacy template/mesh remain immutable for old saves.
public static class OfflineHeadPreparationV2
{
    private const string Path="Assets/Resources/OfflineHeadTemplateV2.asset",MeshPath="Assets/Resources/OfflineHeadV2.mesh";
    private static readonly int[] Cage={10,338,297,332,284,251,389,356,454,323,361,288,397,365,379,378,400,377,152,148,176,149,150,136,172,58,132,93,234,127,162,21,54,103,67,109,33,133,159,145,263,362,386,374,1,98,327,61,291,0,17,105,334};
    // Authored on SourceHead.png's orthographic licensed model render, not a personal image.
    // Pixel origin is top left. Projection covers 3.2 legacy eye spans; center=(512,512).
    private static readonly int[] Authored={33,133,159,145,263,362,386,374,1,98,327,61,291,0,17,152,10,234,454};
    private static readonly Vector2[] Pixels={new Vector2(380,602),new Vector2(450,602),new Vector2(416,589),new Vector2(416,615),new Vector2(657,602),new Vector2(583,603),new Vector2(622,588),new Vector2(622,615),new Vector2(515,706),new Vector2(478,727),new Vector2(551,728),new Vector2(440,801),new Vector2(588,801),new Vector2(515,787),new Vector2(515,816),new Vector2(512,963),new Vector2(515,432),new Vector2(289,675),new Vector2(738,675)};
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Leave Play Mode first.");
        var legacy=OfflineHeadTemplate.Load(OfflineHeadTemplate.LegacyRevision);if(legacy==null)throw new InvalidOperationException("Original licensed head template is required.");
        var t=Object.Instantiate(legacy);t.revision=OfflineHeadTemplate.Revision;t.right=-legacy.right;t.canonical=(Vector3[])legacy.canonical.Clone();
        Vector3 r=(t.canonical[263]-t.canonical[33]).normalized,u=Vector3.ProjectOnPlane(t.canonical[10]-t.canonical[152],r).normalized,f=Vector3.Cross(r,u).normalized;
        for(int i=0;i<t.canonical.Length;i++){Vector3 p=t.canonical[i];t.canonical[i]=new Vector3(Vector3.Dot(p,r),Vector3.Dot(p,u),Vector3.Dot(p,f));}
        var input=Authored.Select(i=>(Vector2)t.canonical[i]).ToArray();var output=Pixels.Select(p=>new Vector2((p.x-512)/320,(512-p.y)/320)).ToArray();var warp=new ThinPlate(input,output);
        t.sourceFace=t.canonical.Select(p=>warp.Map((Vector2)p)).ToArray();
        t.photoTriangles=Triangulate(Cage.Select(i=>t.sourceFace[i]).ToArray()).Select(i=>Cage[i]).ToArray();
        Vector3[] positions=legacy.mesh.vertices,normals=legacy.mesh.normals;t.anchors=new int[positions.Length*3];t.barycentric=new Vector3[positions.Length];t.photoCoverage=new float[positions.Length];t.influence=(float[])legacy.influence.Clone();
        var headParts=new HashSet<int>();for(int s=0;s<legacy.mesh.subMeshCount;s++)if(s==legacy.headMaterial||s==legacy.faceMaterial||s==2)foreach(int vertex in legacy.mesh.GetTriangles(s))headParts.Add(vertex);
        Vector2[] oval=Enumerable.Range(0,36).Select(i=>t.sourceFace[Cage[i]]).ToArray();
        for(int i=0;i<positions.Length;i++)
        {
            if(!headParts.Contains(i))continue;Vector3 offset=(positions[i]-t.center)/t.eyeScale;Vector2 p=new Vector2(Vector3.Dot(offset,t.right),Vector3.Dot(offset,t.up));
            float best=float.MaxValue;int selected=0;Vector3 chosen=Vector3.zero;
            for(int k=0;k<t.photoTriangles.Length;k+=3)
            {
                Vector3 w=Bary(p,t.sourceFace[t.photoTriangles[k]],t.sourceFace[t.photoTriangles[k+1]],t.sourceFace[t.photoTriangles[k+2]]);
                float outside=Mathf.Max(0,-w.x)+Mathf.Max(0,-w.y)+Mathf.Max(0,-w.z);
                if(outside<best){best=outside;selected=k;chosen=w;if(outside==0)break;}
            }
            // Extrapolate outside the cage instead of collapsing UVs onto its boundary; coverage fades to zero.
            for(int k=0;k<3;k++)t.anchors[i*3+k]=t.photoTriangles[selected+k];t.barycentric[i]=chosen;
            float edge;bool inside=Inside(p,oval,out edge);float coverage=inside?Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/.12f)):0;
            t.photoCoverage[i]=coverage*Mathf.InverseLerp(-.65f,-.25f,Vector3.Dot(offset,t.forward));
            t.influence[i]=Mathf.Max(t.influence[i],coverage*.8f)*Mathf.Clamp01(1-best)*Mathf.InverseLerp(-.8f,-.35f,Vector3.Dot(offset,t.forward));
        }
        t.originalHeadTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Rocketbox/Textures/m002_head_color.tga");
        t.originalOpacityTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Rocketbox/Textures/m002_opacity_color.tga");
        t.referenceSkinLinear=ReferenceSkin();
        var mesh=Object.Instantiate(legacy.mesh);mesh.name="Rocketbox photo correspondence v2";var old=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if(old==null){AssetDatabase.CreateAsset(mesh,MeshPath);t.mesh=mesh;}else{EditorUtility.CopySerialized(mesh,old);t.mesh=old;Object.DestroyImmediate(mesh);}
        var existing=AssetDatabase.LoadAssetAtPath<OfflineHeadTemplate>(Path);if(existing==null)AssetDatabase.CreateAsset(t,Path);else{EditorUtility.CopySerialized(t,existing);Object.DestroyImmediate(t);t=existing;}
        AssetDatabase.SaveAssets();Directory.CreateDirectory("Builds/Validation");File.WriteAllText("Builds/Validation/OfflineHeadV2Preparation.json",JsonUtility.ToJson(new Report{vertices=t.mesh.vertexCount,cagePoints=Cage.Length,triangles=t.photoTriangles.Length/3,covered=t.photoCoverage.Count(x=>x>.5f)},true));
    }
    [Serializable]class Report{public int vertices,cagePoints,triangles,covered;}
    private static Color ReferenceSkin()
    {
        byte[] bytes=File.ReadAllBytes("Assets/ThirdParty/Rocketbox/Textures/m002_head_color.tga");int width=BitConverter.ToUInt16(bytes,12),height=BitConverter.ToUInt16(bytes,14),stride=bytes[16]/8,start=18+bytes[0];
        if(bytes[2]!=2 || stride<3)throw new InvalidOperationException("Unexpected licensed head texture format.");Color sum=Color.black;int count=0;
        foreach(Vector2 point in new[]{new Vector2(.37f,.64f),new Vector2(.63f,.64f)})for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++)
        {int px=(int)(point.x*width)+x,py=(int)(point.y*height)+y;if((bytes[17]&32)!=0)py=height-1-py;int at=start+(py*width+px)*stride;sum+=new Color(bytes[at+2]/255f,bytes[at+1]/255f,bytes[at]/255f,1).linear;count++;}
        Color result=sum/count;result.a=1;return result;
    }
    internal static Vector3 Bary(Vector2 p,Vector2 a,Vector2 b,Vector2 c){float d=Cross(b-a,c-a);if(Mathf.Abs(d)<1e-9f)throw new InvalidOperationException("Degenerate facial cage.");float y=Cross(p-a,c-a)/d,z=Cross(b-a,p-a)/d;return new Vector3(1-y-z,y,z);}
    private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    private static bool Inside(Vector2 p,Vector2[] points,out float distance){bool inside=false;distance=float.MaxValue;for(int i=0,j=points.Length-1;i<points.Length;j=i++){Vector2 a=points[i],b=points[j],d=b-a;float w=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(d.sqrMagnitude,1e-8f));distance=Mathf.Min(distance,(p-a-d*w).magnitude);if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;}return inside;}
    private struct Triangle{public int a,b,c;public Triangle(int x,int y,int z){a=x;b=y;c=z;}}
    private static int[] Triangulate(Vector2[] input)
    {
        var p=input.ToList();p.Add(new Vector2(-20,-20));p.Add(new Vector2(20,-20));p.Add(new Vector2(0,20));int n=input.Length;var tris=new List<Triangle>{new Triangle(n,n+1,n+2)};
        for(int i=0;i<n;i++)
        {
            var edges=new Dictionary<(int,int),int>();
            for(int k=tris.Count-1;k>=0;k--){var t=tris[k];Vector2 a=p[t.a]-p[i],b=p[t.b]-p[i],c=p[t.c]-p[i];double determinant=a.sqrMagnitude*Cross(b,c)-b.sqrMagnitude*Cross(a,c)+c.sqrMagnitude*Cross(a,b);if(determinant<=1e-10)continue;tris.RemoveAt(k);foreach(var edge in new[]{(t.a,t.b),(t.b,t.c),(t.c,t.a)}){var e=edge.Item1<edge.Item2?edge:(edge.Item2,edge.Item1);edges[e]=edges.TryGetValue(e,out int count)?count+1:1;}}
            foreach(var entry in edges)if(entry.Value==1){int a=entry.Key.Item1,b=entry.Key.Item2;if(Cross(p[b]-p[a],p[i]-p[a])<0){int tmp=a;a=b;b=tmp;}if(Mathf.Abs(Cross(p[b]-p[a],p[i]-p[a]))>1e-8)tris.Add(new Triangle(a,b,i));}
        }
        return tris.Where(t=>t.a<n&&t.b<n&&t.c<n).SelectMany(t=>new[]{t.a,t.b,t.c}).ToArray();
    }
    private sealed class ThinPlate
    {
        readonly Vector2[] points;readonly double[,] coeff;
        static double Kernel(double d)=>d<1e-14?0:d*Math.Log(d);
        public ThinPlate(Vector2[] source,Vector2[] target)
        {
            points=source;int n=source.Length,size=n+3;var a=new double[size,size+2];
            for(int i=0;i<n;i++){for(int j=0;j<n;j++)a[i,j]=Kernel((source[i]-source[j]).sqrMagnitude)+(i==j?1e-6:0);a[i,n]=a[n,i]=1;a[i,n+1]=a[n+1,i]=source[i].x;a[i,n+2]=a[n+2,i]=source[i].y;a[i,size]=target[i].x;a[i,size+1]=target[i].y;}
            for(int k=0;k<size;k++){int pivot=k;for(int i=k+1;i<size;i++)if(Math.Abs(a[i,k])>Math.Abs(a[pivot,k]))pivot=i;if(Math.Abs(a[pivot,k])<1e-12)throw new InvalidOperationException("Invalid anatomical landmarks.");for(int j=k;j<size+2;j++){double temp=a[k,j];a[k,j]=a[pivot,j];a[pivot,j]=temp;}double d=a[k,k];for(int j=k;j<size+2;j++)a[k,j]/=d;for(int i=0;i<size;i++)if(i!=k){double w=a[i,k];for(int j=k;j<size+2;j++)a[i,j]-=w*a[k,j];}}
            coeff=new double[size,2];for(int i=0;i<size;i++){coeff[i,0]=a[i,size];coeff[i,1]=a[i,size+1];}
        }
        public Vector2 Map(Vector2 p){int n=points.Length;double x=coeff[n,0]+coeff[n+1,0]*p.x+coeff[n+2,0]*p.y,y=coeff[n,1]+coeff[n+1,1]*p.x+coeff[n+2,1]*p.y;for(int i=0;i<n;i++){double w=Kernel((p-points[i]).sqrMagnitude);x+=w*coeff[i,0];y+=w*coeff[i,1];}return new Vector2((float)x,(float)y);}
    }
}
