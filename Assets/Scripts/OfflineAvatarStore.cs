using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

// One accepted local avatar. Immutable template identity, bounded numerical data and a face-only atlas.
public static class OfflineAvatarStore
{
    public static string Root
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var files=activity.Call<AndroidJavaObject>("getFilesDir"))return Path.Combine(files.Call<string>("getAbsolutePath"),"OfflineAvatar");
#else
            return Path.Combine(Application.persistentDataPath,"OfflineAvatar");
#endif
        }
    }
    public static string Validate(OfflineAvatarData data)
    {
        if(data==null || data.version!=1 || !OfflineHeadTemplate.Supports(data.template))return "Unsupported avatar version";
        if(data.shape==null || data.shape.Length!=468*3 || data.faceUV==null || data.faceUV.Length!=468*2 || data.customization==null || data.customization.Length!=10)return "Invalid facial parameters";
        foreach(float value in data.faceUV)if(!OfflineFaceMeasurements.Finite(value)||value<0||value>1)return "Invalid face mapping";
        foreach(float value in data.shape)if(!OfflineFaceMeasurements.Finite(value)||Math.Abs(value)>4)return "Invalid face geometry";
        foreach(float value in data.customization)if(!OfflineFaceMeasurements.Finite(value)||Math.Abs(value)>.3f)return "Invalid customization";
        foreach(float value in new[]{data.skinR,data.skinG,data.skinB})if(!OfflineFaceMeasurements.Finite(value)||value<0||value>1)return "Invalid appearance";
        if(data.atlasPng==null || data.atlasPng.Length>1600000)return "Invalid face atlas";
        try
        {
            byte[] png=Convert.FromBase64String(data.atlasPng);
            if(png.Length<24 || png[0]!=137 || png[1]!=80 || png[2]!=78 || png[3]!=71 || png[16]!=0 || png[17]!=0 || png[18]!=2 || png[19]!=0 || png[20]!=0 || png[21]!=0 || png[22]!=2 || png[23]!=0)return "Invalid atlas dimensions";
            if(Digest(png)!=data.atlasSha256)return "Corrupt face atlas";
        }
        catch{return "Invalid face atlas";}
        return null;
    }
    public static string Digest(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}
    public static bool Save(OfflineAvatarData data,out string error) => SaveAt(Root,data,out error);
    public static bool SaveAt(string root,OfflineAvatarData data,out string error)
    {
        error=Validate(data);if(error!=null)return false;
        try
        {
            Directory.CreateDirectory(root);string path=Path.Combine(root,"avatar.json"),temp=path+".tmp",backup=path+".bak";
            byte[] bytes=System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
            using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
            if(File.Exists(path))File.Replace(temp,path,backup);else File.Move(temp,path);
            if(File.Exists(backup))File.Delete(backup);return true;
        }
        catch {error="Could not save the local avatar. The previous saved avatar was retained.";return false;}
    }
    public static OfflineAvatarData Load() => LoadAt(Root);
    public static OfflineAvatarData LoadAt(string root)
    {
        foreach(string name in new[]{"avatar.json","avatar.json.bak"})
        {
            try
            {
                string path=Path.Combine(root,name);if(!File.Exists(path)||new FileInfo(path).Length>3000000)continue;
                var data=JsonUtility.FromJson<OfflineAvatarData>(File.ReadAllText(path));if(Validate(data)==null)return data;
            }
            catch { /* A malformed primary must not prevent recovery of its bounded backup. */ }
        }
        return null;
    }
    public static bool Delete() => DeleteAt(Root);
    public static bool DeleteAt(string root)
    {
        try{foreach(string name in new[]{"avatar.json","avatar.json.tmp","avatar.json.bak"}){string path=Path.Combine(root,name);if(File.Exists(path))File.Delete(path);}return true;}catch{return false;}
    }
}
