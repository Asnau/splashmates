using System.IO;
using System.Linq;
using System.Xml.Linq;
#if UNITY_EDITOR && UNITY_ANDROID
using UnityEditor.Android;

public sealed class AndroidHapticsBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        AndroidHapticsManifest.EnsurePermission(Path.Combine(path, "src", "main", "AndroidManifest.xml"));
    }
}
#endif

// Edits only Unity's generated manifest; never replaces activity/launcher settings.
internal static class AndroidHapticsManifest
{
    internal static bool EnsurePermission(string path)
    {
        XNamespace android = "http://schemas.android.com/apk/res/android";
        XDocument document = XDocument.Load(path, LoadOptions.PreserveWhitespace);
        XElement root = document.Root;
        if (root == null || root.Name.LocalName != "manifest")
            throw new InvalidDataException("Generated Android manifest is invalid: " + path);
        if (root.Elements("uses-permission").Any(permission =>
            (string)permission.Attribute(android + "name") == "android.permission.VIBRATE"))
            return false;
        root.AddFirst(new XElement("uses-permission",
            new XAttribute(android + "name", "android.permission.VIBRATE")));
        document.Save(path);
        return true;
    }
}
