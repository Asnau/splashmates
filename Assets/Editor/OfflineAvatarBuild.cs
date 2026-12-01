using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class OfflineAvatarBuild
{
    public static void Build()
    { BuildTo("SplashMates-OfflineAvatar.apk"); }
    public static void BuildPhotoFixes()
    { BuildTo("SplashMates-PhotoFixes.apk"); }
    public static void BuildInferenceFix()
    { BuildTo("SplashMates-InferenceFix.apk"); }
    private static void BuildTo(string name)
    {
        if(!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets"))throw new InvalidOperationException("Disposable project only");
        if(PlayerSettings.Android.useCustomKeystore)throw new InvalidOperationException("Use the owner's signing workflow.");
        SplatProjectTools.ValidateProject();if(OfflineHeadTemplate.Load()==null)throw new InvalidOperationException("Prepare offline head first.");
        bool bundle=EditorUserBuildSettings.buildAppBundle;
        try
        {
            EditorUserBuildSettings.buildAppBundle=false;Directory.CreateDirectory("Builds/Android");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/_Project/Scenes/GameScene.unity"},target=BuildTarget.Android,locationPathName="Builds/Android/"+name,options=BuildOptions.DetailedBuildReport});
            Directory.CreateDirectory("Builds/Validation");File.WriteAllText("Builds/Validation/OfflineAvatarBuild.txt",report.summary.result+"\n"+report.summary.totalSize+" bytes\n"+report.summary.totalErrors+" errors");
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Offline avatar APK build failed.");
        }
        finally{EditorUserBuildSettings.buildAppBundle=bundle;}
    }
}
