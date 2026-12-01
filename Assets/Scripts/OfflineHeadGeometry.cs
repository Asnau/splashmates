using System;
using System.Threading;
using UnityEngine;

public static class OfflineHeadGeometry
{
    public const int Points = 468;
    public static readonly string[] FeatureNames = { "Nose size", "Nose width", "Eye size", "Eye spacing", "Cheeks", "Forehead", "Jaw width", "Chin length", "Mouth width", "Smile" };
    public static Vector3[] Normalize(OfflineFaceEvent face)
    {
        string error = OfflineFaceMeasurements.Validate(face);
        if (error != null) throw new InvalidOperationException(error);
        var raw = new Vector3[Points];
        for (int i=0;i<Points;i++) raw[i]=new Vector3(face.landmarks[i*3]*face.width,-face.landmarks[i*3+1]*face.height,-face.landmarks[i*3+2]*face.width);
        Vector3 center=(raw[33]+raw[263])*.5f, right=(raw[263]-raw[33]).normalized;
        Vector3 up=Vector3.ProjectOnPlane(raw[10]-raw[152],right).normalized, front=Vector3.Cross(right,up).normalized;
        float scale=Vector3.Distance(raw[33],raw[263]);
        if(scale<32 || Math.Abs(right.z)>.45 || Math.Abs(up.z)>.45 || up.y<.65 || front.z<.65)
            throw new InvalidOperationException("Use a front-facing, level photograph.");
        if(Vector3.Distance(raw[13],raw[14])/scale>.22) throw new InvalidOperationException("Use a neutral photograph with the mouth closed.");
        for(int i=0;i<Points;i++){Vector3 p=raw[i]-center; raw[i]=new Vector3(Vector3.Dot(p,right),Vector3.Dot(p,up),Vector3.Dot(p,front))/scale;}
        return raw;
    }
    public static float[] Flatten(Vector3[] points)
    { var values=new float[Points*3];for(int i=0;i<Points;i++){values[i*3]=points[i].x;values[i*3+1]=points[i].y;values[i*3+2]=points[i].z;}return values; }
    public static Vector3[] Shape(OfflineAvatarData data)
    { var points=new Vector3[Points];for(int i=0;i<Points;i++)points[i]=new Vector3(data.shape[i*3],data.shape[i*3+1],data.shape[i*3+2]);return points; }
    public static Vector3[] Deform(OfflineHeadTemplate template, OfflineAvatarData data)
    {
        var target=Shape(data); var canonical=template.canonical;
        var measuredDelta=new Vector3[Points];
        for(int i=0;i<Points;i++)measuredDelta[i]=Vector3.ClampMagnitude(target[i]-canonical[i],.32f);
        // Transfer a small local neighborhood, so individual measured features are not lost
        // when the licensed mesh has no vertex exactly on that landmark. Also reduces detector noise.
        for(int i=0;i<Points;i++)
        {
            Vector3 delta=Vector3.zero;float total=0;
            for(int j=0;j<Points;j++)
            {
                float distance=(canonical[i]-canonical[j]).sqrMagnitude;if(distance>=.0625f)continue;
                float weight=1-distance/.0625f;weight*=weight;delta+=measuredDelta[j]*weight;total+=weight;
            }
            target[i]=canonical[i]+delta/total;
        }
        Customize(target, data.customization);
        var vertices=template.mesh.vertices;
        for(int i=0;i<vertices.Length;i++)
        {
            float influence=template.influence[i];if(influence<=0)continue;
            int start=i*3;Vector3 w=template.barycentric[i];
            Vector3 delta=(target[template.anchors[start]]-canonical[template.anchors[start]])*w.x+
                (target[template.anchors[start+1]]-canonical[template.anchors[start+1]])*w.y+
                (target[template.anchors[start+2]]-canonical[template.anchors[start+2]])*w.z;
            delta=Vector3.ClampMagnitude(delta,.38f)*influence*template.eyeScale;
            vertices[i]+=template.right*delta.x+template.up*delta.y+template.forward*delta.z;
        }
        KeepTrianglesFacingOut(template,vertices);
        return vertices;
    }
    private static void KeepTrianglesFacingOut(OfflineHeadTemplate template,Vector3[] vertices)
    {
        template.EnsureTopology();Vector3[] original=template.mesh.vertices;int[] indices=template.topology,weld=template.weld;
        var reduce=new bool[vertices.Length];
        // Locally attenuate only unsafe displacements. Position-welded UV seams receive the
        // same factor. A narrow eyelid triangle must not limit the whole face's likeness.
        for(int pass=0;pass<48;pass++)
        {
            Array.Clear(reduce,0,reduce.Length);bool unsafeTriangle=false;
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                Vector3 before=Vector3.Cross(original[b]-original[a],original[c]-original[a]);
                if(before.sqrMagnitude<=1e-16f)continue;
                Vector3 after=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
                if(Vector3.Dot(before,after)>=.05f*before.sqrMagnitude)continue;
                unsafeTriangle=true;reduce[weld[a]]=reduce[weld[b]]=reduce[weld[c]]=true;
            }
            if(!unsafeTriangle)return;
            for(int i=0;i<vertices.Length;i++)if(reduce[weld[i]])vertices[i]=pass<40?Vector3.Lerp(original[i],vertices[i],.5f):original[i];
        }
        throw new InvalidOperationException("The face could not be fitted safely. Try a neutral, level front photo.");
    }
    private static float Weight(Vector3 p,Vector3 center,float radius) => (float)Math.Exp(-(p-center).sqrMagnitude/(radius*radius));
    public static void Customize(Vector3[] points,float[] controls)
    {
        var original=(Vector3[])points.Clone();Vector3 nose=original[1],mouth=(original[61]+original[291])*.5f;
        Vector3 left=(original[33]+original[133])*.5f,right=(original[263]+original[362])*.5f;
        for(int i=0;i<points.Length;i++)
        {
            Vector3 p=original[i],delta=Vector3.zero;float n=Weight(p,nose,.32f);
            delta.z+=controls[0]*.3f*n;delta.x+=(p.x-nose.x)*controls[1]*.9f*n;
            for(int eyeIndex=0;eyeIndex<2;eyeIndex++)
            {Vector3 eye=eyeIndex==0?left:right;float e=Weight(p,eye,.28f);delta+=(p-eye)*(controls[2]*.6f*e);delta.x+=Math.Sign(eye.x)*controls[3]*.18f*e;}
            float cheek=Weight(p,original[205],.4f)+Weight(p,original[425],.4f);
            delta.x+=Math.Sign(p.x)*controls[4]*.16f*cheek;
            delta.y+=controls[5]*.3f*Weight(p,original[10],.6f);
            delta.x+=Math.Sign(p.x)*controls[6]*.23f*(Weight(p,original[172],.45f)+Weight(p,original[397],.45f));
            delta.y-=controls[7]*.3f*Weight(p,original[152],.4f);
            delta.x+=(p.x-mouth.x)*controls[8]*.8f*Weight(p,mouth,.4f);
            delta.y+=controls[9]*.22f*(Weight(p,original[61],.2f)+Weight(p,original[291],.2f));
            points[i]+=Vector3.ClampMagnitude(delta,.2f);
        }
    }
    public static Vector2[] PhotoUV(OfflineHeadTemplate template,OfflineAvatarData data)
    {
        if(!template.IsLegacy)
        {
            for(int k=0;k<template.photoTriangles.Length;k+=3)
            {
                int a=template.photoTriangles[k]*2,b=template.photoTriangles[k+1]*2,c=template.photoTriangles[k+2]*2;
                float area=(data.faceUV[b]-data.faceUV[a])*(data.faceUV[c+1]-data.faceUV[a+1])-(data.faceUV[b+1]-data.faceUV[a+1])*(data.faceUV[c]-data.faceUV[a]);
                if(area<=1e-8f)throw new InvalidOperationException("Facial mapping is folded. Use a level, neutral photo with eyes open.");
            }
        }
        var uv=template.mesh.uv;
        for(int i=0;i<uv.Length;i++)if(template.influence[i]>0)
        {
            int start=i*3;Vector3 w=template.barycentric[i];Vector2 point=Vector2.zero;
            for(int k=0;k<3;k++){int index=template.anchors[start+k]*2;float weight=k==0?w.x:k==1?w.y:w.z;point+=new Vector2(data.faceUV[index],data.faceUV[index+1])*weight;}
            uv[i]=point;
        }
        return uv;
    }
    private static readonly int[] Oval={10,338,297,332,284,251,389,356,454,323,361,288,397,365,379,378,400,377,152,148,176,149,150,136,172,58,132,93,234,127,162,21,54,103,67,109};
    // A derived face-only atlas. Everything outside the detected oval is replaced by neutral skin.
    public static Color32[] FaceAtlas(OfflineFaceEvent face,Color32[] source,int width,int height,CancellationToken cancel,out Color skin)
    {
        var polygon=new Vector2[Oval.Length];for(int i=0;i<Oval.Length;i++)polygon[i]=new Vector2(face.landmarks[Oval[i]*3],1-face.landmarks[Oval[i]*3+1]);
        Color sum=Color.black;int samples=0;
        foreach(int point in new[]{50,280,101,330})
        {
            float u=face.landmarks[point*3],v=1-face.landmarks[point*3+1];
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){Color value=Bilinear(source,width,height,u+x/(float)width,v+y/(float)height);sum+=new Color(ToLinear(value.r),ToLinear(value.g),ToLinear(value.b),1);samples++;}
        }
        sum/=samples;skin=new Color(ToSrgb(sum.r),ToSrgb(sum.g),ToSrgb(sum.b),1);
        float minX=1,maxX=0,minY=1,maxY=0;foreach(Vector2 point in polygon){minX=Math.Min(minX,point.x);maxX=Math.Max(maxX,point.x);minY=Math.Min(minY,point.y);maxY=Math.Max(maxY,point.y);}
        float feather=Math.Max(1f/512,Math.Min(maxX-minX,maxY-minY)*.04f);
        var result=new Color32[512*512];
        for(int y=0;y<512;y++)
        {
            cancel.ThrowIfCancellationRequested();
            for(int x=0;x<512;x++)
            {
                Vector2 p=new Vector2((x+.5f)/512,(y+.5f)/512);bool inside=false;float edge=99;
                for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++)
                {
                    Vector2 a=polygon[i],b=polygon[j],line=b-a;float t=Math.Max(0,Math.Min(1,Vector2.Dot(p-a,line)/Math.Max(.000001f,line.sqrMagnitude)));
                    edge=Math.Min(edge,(p-a-line*t).magnitude);
                    if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                }
                float blend=inside?Math.Min(1,edge/feather):0;
                // Straight RGB plus coverage alpha. Apply coverage exactly once in the shader.
                Color pixel=inside?Bilinear(source,width,height,p.x,p.y):skin;pixel.a=blend;result[y*512+x]=pixel;
            }
        }
        return result;
    }
    public static Color Bilinear(Color32[] source,int width,int height,float u,float v)
    {
        float px=Math.Max(0,Math.Min(width-1,u*width-.5f)),py=Math.Max(0,Math.Min(height-1,v*height-.5f));int x=(int)px,y=(int)py,nx=Math.Min(x+1,width-1),ny=Math.Min(y+1,height-1);
        // Interpolate light values, not gamma-encoded bytes; return sRGB for the sRGB atlas.
        Color a=Linear(source[y*width+x]),b=Linear(source[y*width+nx]),c=Linear(source[ny*width+x]),d=Linear(source[ny*width+nx]);
        Color value=Color.Lerp(Color.Lerp(a,b,px-x),Color.Lerp(c,d,px-x),py-y);return new Color(ToSrgb(value.r),ToSrgb(value.g),ToSrgb(value.b),value.a);
    }
    private static Color Linear(Color32 value)=>new Color(ToLinear(value.r/255f),ToLinear(value.g/255f),ToLinear(value.b/255f),value.a/255f);
    private static float ToLinear(float x)=>x<=.04045f?x/12.92f:(float)Math.Pow((x+.055f)/1.055f,2.4);
    private static float ToSrgb(float x)=>x<=.0031308f?12.92f*x:1.055f*(float)Math.Pow(x,1/2.4)-.055f;
}
