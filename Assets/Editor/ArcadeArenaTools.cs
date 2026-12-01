using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ArcadeArenaTools
{
    private const string Folder = "Assets/_Project/Art/ArcadeArena";
    [MenuItem("Tools/Splat/Apply arcade arena artwork")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode first.");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save or discard your current scene changes before applying arena artwork.");
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/GameScene.unity");
        EnsureFolder(Folder);
        Material teal = Palette("Teal", new Color(.12f,.48f,.52f)), cream = Palette("Cream", new Color(.78f,.85f,.76f));
        Material coral = Palette("Coral", new Color(.95f,.35f,.23f)), gold = Palette("Gold", new Color(.98f,.73f,.22f));
        Material floor = Palette("Floor", new Color(.18f,.37f,.43f)), blue = Palette("Blue", new Color(.23f,.48f,.67f));
        Material pale = Palette("Ceiling", new Color(.68f,.82f,.84f));
        GameObject.Find("Environment/Floor").GetComponent<Renderer>().sharedMaterial = floor;
        GameObject.Find("Environment/BackWall").GetComponent<Renderer>().sharedMaterial = teal;
        GameObject.Find("LeftWall").GetComponent<Renderer>().sharedMaterial = cream;
        GameObject.Find("RightWall").GetComponent<Renderer>().sharedMaterial = cream;
        var ceilings = GameObject.Find("Environment").GetComponentsInChildren<Transform>(true);
        foreach (var item in ceilings) if (item.name == "Ceiling" && item.TryGetComponent<Renderer>(out var ceiling)) ceiling.sharedMaterial = pale;
        Transform environment = GameObject.Find("Environment").transform;
        // An indoor shell blocks the exterior directional light. Treat it as a studio backdrop:
        // keep avatar/floor shadows while allowing the single key light to illuminate the room.
        foreach (var renderer in environment.GetComponentsInChildren<Renderer>())
            if (renderer.gameObject.name != "Floor") renderer.shadowCastingMode = ShadowCastingMode.Off;
        Transform existing = environment.Find("ArcadeDecor");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        Transform decor = new GameObject("ArcadeDecor").transform; decor.SetParent(environment, false);
        Box(decor, "GallerySign", new Vector3(0,3.9f,19.72f), new Vector3(5.8f,1.1f,.1f), cream);
        Box(decor, "SignTrimTop", new Vector3(0,4.5f,19.62f), new Vector3(6,.12f,.12f), gold);
        Box(decor, "SignTrimBottom", new Vector3(0,3.3f,19.62f), new Vector3(6,.12f,.12f), coral);
        var sign = new GameObject("SplatSign"); sign.transform.SetParent(decor, false); sign.transform.position = new Vector3(0,3.9f,19.6f);
        var text = sign.AddComponent<TextMesh>(); text.text = "SPLAT!"; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.fontSize = 72; text.characterSize = .12f;
        text.color = new Color(.1f,.3f,.35f); sign.GetComponent<Renderer>().sharedMaterial = text.font.material;
        sign.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
            {
                Box(decor, "WallPanel", new Vector3(side*5.87f,1.7f,6+i*3.5f), new Vector3(.05f,2.3f,2.4f), i%2==0 ? teal : blue);
                Box(decor, "PanelTrim", new Vector3(side*5.82f,2.95f,6+i*3.5f), new Vector3(.06f,.12f,2.5f), i%2==0 ? gold : coral);
            }
            for (int i = 0; i < 3; i++)
            {
                var balloon = Primitive(decor, "Balloon", PrimitiveType.Sphere, new Vector3(side*(4.8f+.12f*i),2.7f+.48f*i,11.5f+.5f*i), new Vector3(.5f,.65f,.5f), i==0 ? coral : i==1 ? gold : blue);
                Box(decor, "BalloonString", balloon.transform.position-Vector3.up*.7f, new Vector3(.015f,.9f,.015f), cream);
            }
        }
        for (int i = 0; i < 11; i++)
        {
            float x = -4.5f+i*.9f;
            var pennant = new GameObject("Pennant"); pennant.transform.SetParent(decor, false); pennant.transform.position = new Vector3(x,4.05f+.2f*Mathf.Abs(x)/4.5f,13);
            var filter = pennant.AddComponent<MeshFilter>(); string path = Folder+"/Pennant.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Pennant" }; mesh.vertices = new[] { new Vector3(-.35f,0,0), new Vector3(.35f,0,0), new Vector3(0,-.6f,0) };
                mesh.triangles = new[] {0,1,2,2,1,0}; mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path);
            }
            filter.sharedMesh = mesh;
            var renderer = pennant.AddComponent<MeshRenderer>(); renderer.sharedMaterial = i%3==0 ? coral : i%3==1 ? gold : cream;
            renderer.shadowCastingMode = ShadowCastingMode.Off; pennant.isStatic = true;
        }
        for (int z = 5; z <= 17; z += 2)
            for (int side = -1; side <= 1; side += 2)
                Box(decor, "DepthMarker", new Vector3(side*3.8f,.006f,z), new Vector3(.3f,.01f,.6f), z%4==1 ? gold : cream);
        var light = UnityEngine.Object.FindAnyObjectByType<Light>();
        if (light != null) { light.color = new Color(1,.98f,.94f); light.intensity = 1.25f; }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.58f,.67f,.73f);
        RenderSettings.ambientEquatorColor = new Color(.44f,.5f,.52f);
        RenderSettings.ambientGroundColor = new Color(.26f,.29f,.31f);
        var modes = UnityEngine.Object.FindAnyObjectByType<TargetModeController>();
        var serialized = new SerializedObject(modes); serialized.FindProperty("avatarArenaMovement").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var definition=AssetDatabase.LoadAssetAtPath<AvatarTargetDefinition>(AvatarSetupTools.BundledDefinition);
        string prefabPath=AssetDatabase.GetAssetPath(definition.targetPrefab);
        var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
        try {PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);} finally {PrefabUtility.UnloadPrefabContents(prefab);}
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("Arcade artwork applied: original collision room/camera preserved; decoration has no colliders.");
    }
    private static Material Palette(string name, Color color)
    {
        string path = Folder+"/"+name+".mat"; var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material,path); }
        material.SetColor("_BaseColor",color); material.SetFloat("_Smoothness",.12f); material.SetFloat("_Metallic",0);
        EditorUtility.SetDirty(material); return material;
    }
    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
        Primitive(parent,name,PrimitiveType.Cube,position,size,material);
    private static GameObject Primitive(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(shape); go.name = name; go.transform.SetParent(parent,false);
        go.transform.position = position; go.transform.localScale = size;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        var renderer = go.GetComponent<Renderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off;
        go.isStatic = true; return go;
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\','/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
}
