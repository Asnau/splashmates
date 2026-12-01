using System;
using System.Linq;
using UnityEngine;

// Owns only derived meshes/materials/atlas; the existing skeleton, Animator and body remain intact.
[DefaultExecutionOrder(100)]
public sealed class OfflineAvatarVisual : MonoBehaviour
{
    private OfflineHeadTemplate template;
    private Mesh ownedMesh;
    private Texture2D atlas;
    private Material faceMaterial,opacityMaterial;
    private SkinnedMeshRenderer skin;
    private int[] triangles;
    private Vector3[] baselineNormals;
    private Mesh originalMesh;
    private Material[] originalMaterials;
    private Bounds originalLocalBounds;
    private Transform photoHead;
    private Matrix4x4 photoBind;
    public static bool Apply(GameObject visual,OfflineAvatarData data,out string error)
    {
        error=OfflineAvatarStore.Validate(data);if(error!=null)return false;
        var template=OfflineHeadTemplate.Load(data.template);if(template==null){error="Prepared offline head is unavailable.";return false;}
        if(visual.GetComponent<OfflineAvatarVisual>()!=null){error="Personalized visual already attached.";return false;}
        var component=visual.AddComponent<OfflineAvatarVisual>();
        try {component.Initialize(template,data);return true;}
        catch {if(component.skin!=null){component.skin.sharedMesh=component.originalMesh;component.skin.sharedMaterials=component.originalMaterials;}component.Release();Destroy(component);error="The saved face could not be displayed. The included avatar is available.";return false;}
    }
    private void Initialize(OfflineHeadTemplate value,OfflineAvatarData data)
    {
        template=value;skin=GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name==template.rendererName);
        Material[] old=skin.sharedMaterials;originalMaterials=old;originalMesh=skin.sharedMesh;originalLocalBounds=skin.localBounds;
        Transform[] sourceBones=skin.bones;int photoBone=Array.FindIndex(sourceBones,b=>b.name=="Bip01 Head");if(photoBone>=0){photoHead=sourceBones[photoBone];photoBind=originalMesh.bindposes[photoBone];}
        atlas=new Texture2D(2,2,TextureFormat.RGBA32,!template.IsLegacy){name="PrivateFaceAtlas",wrapMode=TextureWrapMode.Clamp,filterMode=template.IsLegacy?FilterMode.Bilinear:FilterMode.Trilinear};
        if(!ImageConversion.LoadImage(atlas,Convert.FromBase64String(data.atlasPng),true))throw new InvalidOperationException();
        Shader shader=Resources.Load<Shader>(template.IsLegacy?"OfflineFaceBlendLegacy":"OfflineFaceBlend");if(shader==null || !shader.isSupported)throw new InvalidOperationException("Face shader unavailable");
        faceMaterial=new Material(shader){name="PrivateFaceMaterial"};
        faceMaterial.SetTexture("_BaseMap",old[template.headMaterial].GetTexture("_BaseMap"));faceMaterial.SetTexture("_FaceMap",atlas);
        var tint=new Color(Mathf.Clamp(data.skinR/.62f,.45f,1.6f),Mathf.Clamp(data.skinG/.45f,.45f,1.6f),Mathf.Clamp(data.skinB/.36f,.45f,1.6f),1);
        faceMaterial.SetColor("_BaseColor",tint);
        var materials=new Material[old.Length+1];Array.Copy(old,materials,old.Length);materials[template.headMaterial]=faceMaterial;materials[template.faceMaterial]=faceMaterial;
        if(!template.IsLegacy)
        {
            faceMaterial.SetColor("_BaseColor",Color.white);faceMaterial.SetTexture("_BaseMap",template.originalHeadTexture);
            Color target=new Color(data.skinR,data.skinG,data.skinB,1).linear,reference=template.referenceSkinLinear;
            faceMaterial.SetVector("_SkinTint",new Vector4(Mathf.Clamp(target.r/Mathf.Max(.01f,reference.r),.5f,2),Mathf.Clamp(target.g/Mathf.Max(.01f,reference.g),.5f,2),Mathf.Clamp(target.b/Mathf.Max(.01f,reference.b),.5f,2),1));
            int opacity=Array.FindIndex(old,m=>m!=null&&m.name.ToLowerInvariant().Contains("opacity"));
            if(opacity>=0){opacityMaterial=new Material(shader){name="PrivateEyeHairFaceBlend"};opacityMaterial.SetTexture("_BaseMap",template.originalOpacityTexture);opacityMaterial.SetTexture("_FaceMap",atlas);opacityMaterial.SetFloat("_Cutoff",.4f);opacityMaterial.SetFloat("_Cull",0);opacityMaterial.EnableKeyword("_ALPHATEST_ON");opacityMaterial.renderQueue=2450;materials[opacity]=opacityMaterial;}
        }
        ownedMesh=Instantiate(template.mesh);ownedMesh.name="Private personalized avatar mesh";
        triangles=ownedMesh.triangles;baselineNormals=template.mesh.normals;
        ownedMesh.uv2=OfflineHeadGeometry.PhotoUV(template,data);
        var colors=new Color[ownedMesh.vertexCount];Vector3[] positions=template.mesh.vertices,normals=template.mesh.normals;
        for(int i=0;i<colors.Length;i++)
        {
            Vector3 q=positions[i]-template.center;float height=Vector3.Dot(q,template.up)/template.eyeScale,depth=Vector3.Dot(q,template.forward)/template.eyeScale;
            float front=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.1f,.35f,Vector3.Dot(normals[i],template.forward)));
            float forehead=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(template.canonical[10].y-.08f,template.canonical[10].y+.15f,height));
            float chin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(template.canonical[152].y-.12f,template.canonical[152].y+.08f,height));
            colors[i]=new Color(template.IsLegacy?front*forehead*chin*Mathf.InverseLerp(-.65f,-.3f,depth)*(template.influence[i]>0?1:0):template.photoCoverage[i],0,0,1);
        }
        ownedMesh.colors=colors;skin.sharedMesh=ownedMesh;skin.sharedMaterials=materials;
        UpdateGeometry(data);
        LateUpdate();
    }
    public void UpdateGeometry(OfflineAvatarData data)
    {
        if(ownedMesh==null)return;
        Vector3[] vertices=OfflineHeadGeometry.Deform(template,data);ownedMesh.vertices=vertices;
        var normals=new Vector3[vertices.Length];
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];Vector3 normal=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
            normals[a]+=normal;normals[b]+=normal;normals[c]+=normal;
        }
        var tangents=template.mesh.tangents;
        var groupNormals=new Vector3[normals.Length];for(int i=0;i<normals.Length;i++)groupNormals[template.normalGroup[i]]+=normals[i];
        for(int i=0;i<normals.Length;i++)
        {
            normals[i]=groupNormals[template.normalGroup[i]];
            if(template.influence[i]<=0 || normals[i].sqrMagnitude<1e-12f)normals[i]=baselineNormals[i];else normals[i].Normalize();
            Vector3 tangent=new Vector3(tangents[i].x,tangents[i].y,tangents[i].z);tangent=Vector3.ProjectOnPlane(tangent,normals[i]).normalized;
            tangents[i]=new Vector4(tangent.x,tangent.y,tangent.z,tangents[i].w);
        }
        ownedMesh.normals=normals;ownedMesh.tangents=tangents;ownedMesh.RecalculateBounds();
        if(!template.IsLegacy){var colors=new Color[normals.Length];for(int i=0;i<colors.Length;i++)colors[i]=new Color(template.photoCoverage[i]*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.5f,.1f,Vector3.Dot(normals[i],template.forward))),0,0,1);ownedMesh.colors=colors;}
        // Skinned bounds use the root-bone frame, not the mesh's bind-pose vertex frame.
        // Mixing those spaces inflates the movement footprint and suspends arena traversal.
        Bounds bounds=originalLocalBounds;Transform root=skin.rootBone!=null?skin.rootBone:skin.transform;
        Matrix4x4 toRoot=root.worldToLocalMatrix;Transform[] bones=skin.bones;Matrix4x4[] bind=ownedMesh.bindposes;
        var matrices=new Matrix4x4[bones.Length];for(int i=0;i<bones.Length;i++)matrices[i]=toRoot*bones[i].localToWorldMatrix*bind[i];
        BoneWeight[] weights=ownedMesh.boneWeights;
        for(int i=0;i<vertices.Length;i++)if(template.influence[i]>0)
        {
            BoneWeight w=weights[i];Vector3 v=vertices[i];
            Vector3 point=matrices[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1+
                matrices[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3;
            bounds.Encapsulate(point);
        }
        skin.localBounds=bounds;
    }
    private void Release()
    {
        if(ownedMesh!=null)Destroy(ownedMesh);if(atlas!=null)Destroy(atlas);if(faceMaterial!=null)Destroy(faceMaterial);
        if(opacityMaterial!=null)Destroy(opacityMaterial);ownedMesh=null;atlas=null;faceMaterial=opacityMaterial=null;
    }
    public void SetDebugView(int value){if(template.IsLegacy)return;faceMaterial.SetFloat("_DebugView",value);if(opacityMaterial!=null)opacityMaterial.SetFloat("_DebugView",value);}
    private void LateUpdate(){if(template==null||template.IsLegacy||photoHead==null||faceMaterial==null)return;Vector3 forward=(photoHead.localToWorldMatrix*photoBind).MultiplyVector(template.forward).normalized;faceMaterial.SetVector("_PhotoForwardWS",forward);if(opacityMaterial!=null)opacityMaterial.SetVector("_PhotoForwardWS",forward);}
    private void OnDestroy()=>Release();
}
