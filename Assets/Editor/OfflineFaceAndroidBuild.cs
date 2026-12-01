using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Security.Cryptography;
#if UNITY_EDITOR && UNITY_ANDROID
using UnityEditor.Android;

public sealed class OfflineFaceAndroidBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        OfflineFaceAndroidManifest.Apply(Path.Combine(path, "src/main/AndroidManifest.xml"));
        OfflineFaceAndroidManifest.EnsureUncompressedModel(Path.GetFullPath(Path.Combine(path, "..", "launcher", "build.gradle")));
        const string model = "Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/src/main/assets/face_landmarker.task";
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(model))
        {
            string digest = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (digest != "64184E229B263107BC2B804C6625DB1341FF2BB731874B0BCC2FE6544E0BC9FF")
                throw new InvalidDataException("The approved offline FaceLandmarker model failed integrity verification.");
        }
    }
}
#endif

internal static class OfflineFaceAndroidManifest
{
    internal static void EnsureUncompressedModel(string gradlePath)
    {
        const string marker = "// SplashMates offline model mapping";
        if (!File.ReadAllText(gradlePath).Contains(marker))
            File.AppendAllText(gradlePath, "\n" + marker + "\nandroid { androidResources { noCompress += ['task'] } }\n");
    }
    internal static void Apply(string path)
    {
        XNamespace android = "http://schemas.android.com/apk/res/android", tools = "http://schemas.android.com/tools";
        XDocument document = XDocument.Load(path, LoadOptions.PreserveWhitespace);
        XElement root = document.Root;
        if (root == null || root.Name.LocalName != "manifest") throw new InvalidDataException("Invalid generated Android manifest.");
        root.SetAttributeValue(XNamespace.Xmlns + "tools", tools.NamespaceName);
        foreach (string name in new[] { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE", "android.permission.READ_EXTERNAL_STORAGE", "android.permission.READ_MEDIA_IMAGES", "android.permission.READ_MEDIA_VISUAL_USER_SELECTED" })
        {
            foreach (XElement permission in root.Elements().Where(e => (e.Name.LocalName == "uses-permission" || e.Name.LocalName == "uses-permission-sdk-23") && (string)e.Attribute(android + "name") == name).ToArray()) permission.Remove();
            root.AddFirst(new XElement("uses-permission", new XAttribute(android + "name", name), new XAttribute(tools + "node", "remove")));
        }
        XElement application = root.Element("application");
        if (application != null)
        {
            application.SetAttributeValue(android + "allowBackup", "false");
            string existing = (string)application.Attribute(tools + "replace");
            application.SetAttributeValue(tools + "replace", string.IsNullOrWhiteSpace(existing) ? "android:allowBackup" : existing.Contains("android:allowBackup") ? existing : existing + ",android:allowBackup");
        }
        document.Save(path);
    }
}
