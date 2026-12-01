package com.asnaugames.splashmates.offlineface;

// Platform-independent geometry shared with the native crop and desktop regression tests.
public final class OfflineFaceCropRules {
    public static final float[][] SEARCH={{.2f,.2f,.8f,.8f},{0,0,.6f,.6f},{.4f,0,1,.6f},{0,.4f,.6f,1},{.4f,.4f,1,1}};
    public static float[] toFull(float[] tile,float x,float y){return new float[]{tile[0]+x*(tile[2]-tile[0]),tile[1]+y*(tile[3]-tile[1])};}
    public static float[] rawPoint(int orientation,float x,float y){
        switch(orientation){case 2:return new float[]{1-x,y};case 3:return new float[]{1-x,1-y};case 4:return new float[]{x,1-y};case 5:return new float[]{y,x};case 6:return new float[]{y,1-x};case 7:return new float[]{1-y,1-x};case 8:return new float[]{1-y,x};default:return new float[]{x,y};}
    }
    public static float[] rawRect(int orientation,float[] face){
        float l=1,t=1,r=0,b=0;
        for(float x:new float[]{face[0],face[2]})for(float y:new float[]{face[1],face[3]}){float[] p=rawPoint(orientation,x,y);l=Math.min(l,p[0]);t=Math.min(t,p[1]);r=Math.max(r,p[0]);b=Math.max(b,p[1]);}
        return new float[]{l,t,r,b};
    }
    public static float[] padded(float[] box){float size=Math.max(box[2]-box[0],box[3]-box[1])*1.5f,cx=(box[0]+box[2])*.5f,cy=(box[1]+box[3])*.5f;return new float[]{Math.max(0,cx-size*.5f),Math.max(0,cy-size*.5f),Math.min(1,cx+size*.5f),Math.min(1,cy+size*.5f)};}
    public static boolean sameFace(float[] a,float[] b){
        float overlap=Math.max(0,Math.min(a[2],b[2])-Math.max(a[0],b[0]))*Math.max(0,Math.min(a[3],b[3])-Math.max(a[1],b[1]));
        float areaA=(a[2]-a[0])*(a[3]-a[1]),areaB=(b[2]-b[0])*(b[3]-b[1]);
        float dx=(a[0]+a[2]-b[0]-b[2])*.5f,dy=(a[1]+a[3]-b[1]-b[3])*.5f;
        float span=Math.min(Math.min(a[2]-a[0],a[3]-a[1]),Math.min(b[2]-b[0],b[3]-b[1]));
        return overlap/Math.max(.000001f,areaA+areaB-overlap)>.3f && dx*dx+dy*dy<span*span*.0625f;
    }
}
