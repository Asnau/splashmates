using UnityEngine;

// Prepared derivative of the licensed Rocketbox mesh and bundled MediaPipe canonical geometry.
public sealed class OfflineHeadTemplate : ScriptableObject
{
    public const string LegacyRevision = "rocketbox-mediapipe-head-1";
    public const string Revision = "rocketbox-photo-head-2";
    public string revision = Revision, rendererName;
    public Mesh mesh;
    public int headMaterial, faceMaterial;
    public Vector3 center, right, up, forward;
    public float eyeScale;
    public Vector3[] canonical;
    public int[] canonicalTriangles, anchors, normalGroup;
    public Vector3[] barycentric;
    public float[] influence;
    public bool[] photoPatch;
    public Vector2[] sourceFace;
    public int[] photoTriangles;
    public float[] photoCoverage;
    public Texture2D originalHeadTexture, originalOpacityTexture;
    public Color referenceSkinLinear=Color.white;
    public bool IsLegacy => revision==LegacyRevision;
    [System.NonSerialized] internal int[] topology, weld;
    internal void EnsureTopology()
    {
        if(topology!=null && weld!=null && weld.Length==mesh.vertexCount)return;
        topology=mesh.triangles;Vector3[] positions=mesh.vertices;weld=new int[positions.Length];
        var groups=new System.Collections.Generic.Dictionary<Vector3,int>();
        for(int i=0;i<positions.Length;i++){if(!groups.TryGetValue(positions[i],out int group)){group=i;groups[positions[i]]=group;}weld[i]=group;}
    }
    public static bool Supports(string value) => value==Revision || value==LegacyRevision;
    public static OfflineHeadTemplate Load() => Load(Revision);
    public static OfflineHeadTemplate Load(string value) => Supports(value)?Resources.Load<OfflineHeadTemplate>(value==LegacyRevision?"OfflineHeadTemplate":"OfflineHeadTemplateV2"):null;
}

[System.Serializable]
public sealed class OfflineAvatarData
{
    public int version = 1;
    public string template = OfflineHeadTemplate.Revision;
    public float[] shape, faceUV, customization = new float[10];
    public string atlasPng, atlasSha256;
    public float skinR = .6f, skinG = .45f, skinB = .35f;
}
