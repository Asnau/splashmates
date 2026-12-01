using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Native UI checks use synthetic image/numeric fixtures. They do not claim native face inference.
public static class OfflineFacePrototypeChecks
{
    [Serializable] private sealed class Report { public List<string> passed = new List<string>(); public List<string> errors = new List<string>(); public string scope = "Isolated Unity Play Mode UI/lifecycle with synthetic fixtures; not Android inference"; }
    private static Report report;
    private static bool tested;
    private static bool build = true;
    [Serializable] private sealed class BuildOutcome { public string mode; }
    private static double deadline;
    public static void RunChecksOnly() { build=false; RunAndBuild(); }
    public static void RunAndBuild()
    {
        if (!Application.dataPath.Replace('\\','/').Contains("/Builds/Phase9_Remainder/NativeProject/Assets")) throw new InvalidOperationException("Disposable project only.");
        report = new Report(); deadline = EditorApplication.timeSinceStartup + 60; tested = false;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
        EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); report.passed.Add(name); }
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Offline UI QA");
            if (!tested)
            {
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
                var preview = Object.FindAnyObjectByType<AvatarPreviewUI>(FindObjectsInactive.Include);
                if (preview == null) return;
                preview.Open(); Check(preview.IsOpen, "Existing 3D Creator opens");
                preview.GetComponentsInChildren<Button>(true).Single(b => b.name == "Photo prototype").onClick.Invoke();
                var ui = Object.FindAnyObjectByType<OfflineFacePrototypeUI>(FindObjectsInactive.Include);
                Check(ui != null && ui.IsOpen, "Photo prototype extends existing Creator");
                Check(!GameObject.Find("AvatarPreviewCamera").GetComponent<Camera>().enabled, "Reuse preview resources without rendering hidden model");
                Check(!ui.GetComponentsInChildren<Button>().Single(b => b.name == "Choose photo").interactable, "Editor cannot pretend to run Android picker");
                typeof(Phase10UIChecks).GetMethod("CaptureCanvas",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{"OfflineFacePrototypeUI"});
                Field<Toggle>(ui,"authorization").isOn = true;
                var gate = Field<OfflineFaceOperation>(ui,"operation"); int id = gate.Begin();
                var fixture = new Texture2D(32,32,TextureFormat.RGB24,false);
                string image = Convert.ToBase64String(fixture.EncodeToPNG()); Object.Destroy(fixture);
                ui.Receive(JsonUtility.ToJson(new OfflineFaceEvent { operation=id,stage="preview",width=32,height=32,preview=image }));
                Check(Field<Texture2D>(ui,"preview") != null,"Synthetic local preview is owned and decoded");
                Field<Toggle>(ui,"authorization").isOn = false;
                Check(Field<Texture2D>(ui,"preview") == null && !gate.Active,"Revoking authorization clears photograph and operation");
                ui.Receive(JsonUtility.ToJson(new OfflineFaceEvent { operation=id,stage="preview",width=32,height=32,preview=image }));
                Check(Field<Texture2D>(ui,"preview") == null,"Late cancelled result cannot restore photograph");
                Field<Toggle>(ui,"authorization").isOn = true; id=gate.Begin();
                ui.Receive(JsonUtility.ToJson(new OfflineFaceEvent { operation=id,stage="measured",width=512,height=512,faces=2 }));
                Check(!gate.Active && Field<Text>(ui,"status").text.Contains("More than one"),"Multiple faces rejected without accepting result");
                preview.Close(); Check(preview.IsOpen && !ui.IsOpen,"Back returns from photo prototype to original Creator");
                Check(GameObject.Find("AvatarPreviewCamera").GetComponent<Camera>().enabled,"Original 3D preview resumes");
                preview.Close(); Check(!preview.IsOpen,"Next Back closes original Creator");
                tested=true; EditorApplication.isPlaying=false; return;
            }
            if (EditorApplication.isPlaying) return;
            EditorApplication.update -= Tick;
            Directory.CreateDirectory("Builds/Validation");
            File.WriteAllText("Builds/Validation/OfflineFaceNativeUI.json",JsonUtility.ToJson(report,true));
            if(!build) {Phase10ArenaChecks.PrepareAndRun();return;}
            SplatProjectTools.BuildDevelopmentApk();
            var outcome=JsonUtility.FromJson<BuildOutcome>(File.ReadAllText("Builds/Validation/AndroidBuild.json"));
            if(outcome==null || outcome.mode!="Unity Android development build: Succeeded") throw new InvalidOperationException("Android build failed; inspect retained build log.");
            // Reuse existing native arena and real-projectile suites after packaging.
            Phase10ArenaChecks.PrepareAndRun();
        }
        catch (Exception error)
        {
            EditorApplication.update -= Tick; report.errors.Add(error.Message);
            Directory.CreateDirectory("Builds/Validation");File.WriteAllText("Builds/Validation/OfflineFaceNativeUI.json",JsonUtility.ToJson(report,true));
            Debug.LogException(error);EditorApplication.Exit(1);
        }
    }
}
