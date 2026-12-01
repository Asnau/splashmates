using System;
using System.IO;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class Phase10UIChecks
{
    private static int phase;
    private static double next, deadline;
    private static AvatarPreviewUI preview;
    private static bool buildAfterCapture;
    public static void CaptureAndBuild() {buildAfterCapture=true;Capture();}
    public static void Capture()
    {
        if(!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets")) throw new InvalidOperationException("Disposable copy only.");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
        phase=0;deadline=EditorApplication.timeSinceStartup+30;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
    }
    private static void Tick()
    {
        if(EditorApplication.timeSinceStartup>deadline) {EditorApplication.update-=Tick;EditorApplication.Exit(1);return;}
        if(phase==99)
        {
            if(EditorApplication.isPlaying)return;
            EditorApplication.update-=Tick;
            try {if(buildAfterCapture)SplatProjectTools.BuildDevelopmentApk();EditorApplication.Exit(0);}
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}return;
        }
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup<next)return;
        switch(phase)
        {
            case 0:
                var ui=Object.FindAnyObjectByType<RoundUI>();if(ui==null)return;
                typeof(RoundUI).GetField("showingTutorial",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(ui,false);
                typeof(RoundUI).GetMethod("RefreshOverlay",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,new object[]{GameRoundState.Ready});
                preview=Object.FindAnyObjectByType<AvatarPreviewUI>(FindObjectsInactive.Include);
                phase=1;next=EditorApplication.timeSinceStartup+.5;break;
            case 1:
                CaptureCanvas("Phase10MenuUI");phase=2;next=EditorApplication.timeSinceStartup+.5;break;
            case 2:
                preview.Open();phase=3;next=EditorApplication.timeSinceStartup+.5;break;
            case 3:
                CaptureCanvas("Phase10CreatorUI");phase=4;next=EditorApplication.timeSinceStartup+.5;break;
            case 4:
                preview.GetComponentsInChildren<Button>().Single(b=>b.name=="Face").onClick.Invoke();phase=5;next=EditorApplication.timeSinceStartup+.5;break;
            case 5:
                CaptureCanvas("Phase10FaceUI");phase=6;next=EditorApplication.timeSinceStartup+.5;break;
            case 6:
                preview.Close();phase=99;EditorApplication.isPlaying=false;break;
        }
    }
    private static void CaptureCanvas(string name)
    {
        // Batch mode has no presented Game View for ScreenCapture. Render the actual canvas through
        // its gameplay camera at the same screen dimensions, then restore its overlay configuration.
        var canvas=Object.FindAnyObjectByType<Canvas>();var camera=Camera.main;
        var previousMode=canvas.renderMode;var previousCamera=canvas.worldCamera;float previousPlane=canvas.planeDistance;
        var render=new RenderTexture(Screen.width,Screen.height,24);render.Create();
        var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        try
        {
            camera.targetTexture=render;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=render;
            image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);image.Apply();
            File.WriteAllBytes("Builds/Validation/"+name+".png",image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture=null;canvas.renderMode=previousMode;canvas.worldCamera=previousCamera;canvas.planeDistance=previousPlane;
            Canvas.ForceUpdateCanvases();RenderTexture.active=previous;render.Release();Object.Destroy(render);Object.Destroy(image);
        }
    }
}
