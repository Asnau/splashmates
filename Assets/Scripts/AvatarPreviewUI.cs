using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Offline creator entry: preview the included licensed avatar, rotate/zoom and select it for play.
// Photo uploads remain unavailable; no network requests or source photographs are handled here.
public sealed class AvatarPreviewUI : MonoBehaviour, IDragHandler, IScrollHandler
{
    private TargetModeController modes;
    private Action closed;
    private RawImage viewport;
    private GameObject anchor, cameraObject, fill;
    private Camera camera;
    private RenderTexture texture;
    private Animator animator;
    private OfflineFacePrototypeUI photoPrototype;
    private GameObject visualRoot;
    private bool showSaved;
    private Text subtitle, deleteLabel;
    private int deleteConfirmation;
    public RenderTexture DisplayTexture => texture;
    private Transform hips, head, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
    private float yaw, distance=4.6f, lookHeight=1.25f;
    private readonly Vector3 origin = new Vector3(0,-1000,0);
    public bool IsOpen => gameObject.activeSelf && anchor != null;

    public static AvatarPreviewUI Create(RectTransform parent, TargetModeController targetModes, Action onClose)
    {
        RectTransform panel = Rect("AvatarCreator",parent,new Vector2(0,0),new Vector2(1,1));
        panel.gameObject.SetActive(false);
        var preview = panel.gameObject.AddComponent<AvatarPreviewUI>(); preview.modes=targetModes; preview.closed=onClose;
        panel.gameObject.AddComponent<Image>().color=new Color(.035f,.075f,.09f,1);
        Label(panel,"Avatar Creator",new Vector2(.04f,.88f),new Vector2(.8f,.99f),56);
        preview.subtitle=LabelText(panel,"Included avatar - drag to rotate",new Vector2(.08f,.8f),new Vector2(.92f,.87f),32);
        RectTransform imageContainer=Rect("PreviewArea",panel,new Vector2(.24f,.25f),new Vector2(.76f,.79f));
        RectTransform imageRect=Rect("Preview",imageContainer,Vector2.zero,Vector2.one);
        preview.viewport=imageRect.gameObject.AddComponent<RawImage>(); preview.viewport.color=Color.white;
        var aspect=imageRect.gameObject.AddComponent<AspectRatioFitter>(); aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio=1;
        Button(panel,"Back",new Vector2(.83f,.88f),new Vector2(.98f,.98f),preview.Close);
        Button(panel,"Full body",new Vector2(.03f,.54f),new Vector2(.21f,.66f),()=> {preview.distance=4.6f;preview.lookHeight=1.25f;});
        Button(panel,"Face",new Vector2(.03f,.38f),new Vector2(.21f,.50f),()=> {preview.distance=1.2f;preview.lookHeight=2.1f;});
        Button(panel,"Zoom +",new Vector2(.79f,.54f),new Vector2(.97f,.66f),()=>preview.Zoom(-.35f));
        Button(panel,"Zoom −",new Vector2(.79f,.38f),new Vector2(.97f,.50f),()=>preview.Zoom(.35f));
        Label(panel,"Photo likeness is approximate; inspect from several angles.",new Vector2(.24f,.19f),new Vector2(.76f,.25f),22);
        preview.photoPrototype=OfflineFacePrototypeUI.Create(panel,()=> {if(preview.camera!=null)preview.camera.enabled=true;});
        preview.photoPrototype.Configure(preview,targetModes);
        Button(panel,"Photo prototype",new Vector2(.02f,.05f),new Vector2(.27f,.17f),()=> {preview.photoPrototype.Open();if(preview.camera!=null)preview.camera.enabled=false;});
        panel.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Photo prototype").GetComponentInChildren<Text>().text="Create face";
        Button(panel,"Included",new Vector2(.03f,.25f),new Vector2(.21f,.34f),()=> {preview.showSaved=false;preview.RestoreSelection();});
        Button(panel,"Saved",new Vector2(.79f,.25f),new Vector2(.97f,.34f),()=> {if(targetModes.SavedAvatar!=null){preview.showSaved=true;preview.RestoreSelection();}});
        Button(panel,"Edit saved",new Vector2(.03f,.17f),new Vector2(.21f,.24f),()=> {if(targetModes.SavedAvatar!=null)preview.photoPrototype.EditSaved();});
        Button(panel,"Delete saved",new Vector2(.79f,.17f),new Vector2(.97f,.24f),()=> {
            if(preview.deleteConfirmation++==0){preview.deleteLabel.text="Tap again to delete";return;}
            if(targetModes.DeleteSavedAvatar()){preview.showSaved=false;preview.RestoreSelection();}preview.deleteConfirmation=0;preview.deleteLabel.text="Delete saved";
        });
        preview.deleteLabel=panel.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Delete saved").GetComponentInChildren<Text>();
        Button(panel,"Use avatar",new Vector2(.30f,.05f),new Vector2(.70f,.17f),()=> {if(targetModes.SelectAvatar(preview.showSaved))preview.Close();});
        return preview;
    }
    public void Open()
    {
        if (modes==null || !modes.CanSwitch || !modes.AvatarReady) return;
        Release(); gameObject.SetActive(true); transform.SetAsLastSibling(); yaw=0;distance=4.6f;lookHeight=1.25f;
        deleteConfirmation=0;deleteLabel.text="Delete saved";
        try
        {
            anchor=new GameObject("AvatarPreviewModel"); anchor.transform.position=origin+Vector3.up*1.23f;
            AvatarTarget template=modes.AvatarDefinition.targetPrefab.GetComponent<AvatarTarget>();
            GameObject visual=Instantiate(template.VisualAnimator.gameObject,anchor.transform,false);visualRoot=visual;
            showSaved=modes.PersonalizedSelected && modes.SavedAvatar!=null;
            if(showSaved && !OfflineAvatarVisual.Apply(visual,modes.SavedAvatar,out string error))showSaved=false;
            subtitle.text=showSaved?(modes.SavedAvatar.template==OfflineHeadTemplate.LegacyRevision?"Legacy fit - choose Create face to update":"Saved face - drag to rotate"):"Included avatar - drag to rotate";
            foreach(Transform node in visual.GetComponentsInChildren<Transform>(true)) node.gameObject.layer=2;
            foreach(Renderer renderer in visual.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            animator=visual.GetComponent<Animator>(); animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.speed=1;animator.SetInteger("MotionState",-1);animator.Play("Idle",0,.4f);animator.Update(0);
            hips=Bone(HumanBodyBones.Hips);head=Bone(HumanBodyBones.Head);
            leftArm=Bone(HumanBodyBones.LeftUpperArm);leftForearm=Bone(HumanBodyBones.LeftLowerArm);leftHand=Bone(HumanBodyBones.LeftHand);
            rightArm=Bone(HumanBodyBones.RightUpperArm);rightForearm=Bone(HumanBodyBones.RightLowerArm);rightHand=Bone(HumanBodyBones.RightHand);
            texture=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32){name="AvatarPreviewTexture"};texture.Create();viewport.texture=texture;
            cameraObject=new GameObject("AvatarPreviewCamera");camera=cameraObject.AddComponent<Camera>();camera.targetTexture=texture;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.13f,.16f);camera.cullingMask=1<<2;
            camera.fieldOfView=35;camera.nearClipPlane=.05f;camera.farClipPlane=10;
            fill=new GameObject("AvatarPreviewFill");var light=fill.AddComponent<Light>();light.type=LightType.Point;
            light.range=7;light.intensity=3;light.shadows=LightShadows.None;light.cullingMask=1<<2;
            fill.transform.position=origin+new Vector3(0,2,-2);
            LateUpdate();
        }
        catch { Release();gameObject.SetActive(false);throw; }
    }
    private void ReplaceVisual(OfflineAvatarData data)
    {
        if(anchor==null)throw new InvalidOperationException("Open the avatar preview first.");
        var candidate=Instantiate(modes.AvatarDefinition.targetPrefab.GetComponent<AvatarTarget>().VisualAnimator.gameObject,anchor.transform,false);
        if(data!=null && !OfflineAvatarVisual.Apply(candidate,data,out string error)){candidate.SetActive(false);Dispose(candidate);throw new InvalidOperationException(error);}
        if(visualRoot!=null){visualRoot.SetActive(false);Dispose(visualRoot);}
        visualRoot=candidate;
        foreach(Transform node in visualRoot.GetComponentsInChildren<Transform>(true))node.gameObject.layer=2;
        foreach(Renderer renderer in visualRoot.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        animator=visualRoot.GetComponent<Animator>();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.speed=1;animator.SetInteger("MotionState",-1);animator.Play("Idle",0,.4f);animator.Update(0);
        hips=Bone(HumanBodyBones.Hips);head=Bone(HumanBodyBones.Head);leftArm=Bone(HumanBodyBones.LeftUpperArm);leftForearm=Bone(HumanBodyBones.LeftLowerArm);leftHand=Bone(HumanBodyBones.LeftHand);
        rightArm=Bone(HumanBodyBones.RightUpperArm);rightForearm=Bone(HumanBodyBones.RightLowerArm);rightHand=Bone(HumanBodyBones.RightHand);
    }
    public void ShowDraft(OfflineAvatarData data){ReplaceVisual(data);if(camera!=null)camera.enabled=true;FaceView();subtitle.text="Photo-fitted 3D head - likeness varies";}
    public void UpdateDraft(OfflineAvatarData data){if(visualRoot!=null)visualRoot.GetComponent<OfflineAvatarVisual>()?.UpdateGeometry(data);}
    public void DebugFace(int value){if(visualRoot!=null)visualRoot.GetComponent<OfflineAvatarVisual>()?.SetDebugView(value);}
    public void RestoreSelection()
    {
        if(anchor==null)return;
        try{ReplaceVisual(showSaved?modes.SavedAvatar:null);subtitle.text=showSaved?(modes.SavedAvatar.template==OfflineHeadTemplate.LegacyRevision?"Legacy fit - choose Create face to update":"Saved face - drag to rotate"):"Included avatar - drag to rotate";}
        catch{showSaved=false;ReplaceVisual(null);subtitle.text="Saved face unavailable - included avatar selected";}
    }
    public void MarkSaved(){showSaved=true;}
    public void FaceView(){distance=1.2f;lookHeight=2.1f;}
    public void FullView(){distance=4.6f;lookHeight=1.25f;}
    public void Orbit(float delta){yaw+=delta*.35f;}
    public void ChangeZoom(float delta)=>Zoom(delta);
    private Transform Bone(HumanBodyBones bone)
    {
        HumanBone mapping=animator.avatar.humanDescription.human.FirstOrDefault(h=>h.humanName==bone.ToString());
        Transform found=animator.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==mapping.boneName);
        return found!=null ? found : animator.GetBoneTransform(bone);
    }
    private void LateUpdate()
    {
        if(camera==null) return;
        Vector3 focus=origin+Vector3.up*lookHeight;
        camera.transform.position=focus+Quaternion.Euler(0,yaw,0)*Vector3.back*distance;camera.transform.LookAt(focus);
        if(hips!=null && head!=null && leftArm!=null && rightArm!=null)
        {
            Vector3 up=(head.position-hips.position).normalized,right=(rightArm.position-leftArm.position).normalized;
            AvatarTarget.PoseArmInBasis(leftArm,leftForearm,leftHand,-1,0,0,up,right);
            AvatarTarget.PoseArmInBasis(rightArm,rightForearm,rightHand,1,0,0,up,right);
        }
    }
    public void OnDrag(PointerEventData data)
    { if(IsOpen && RectTransformUtility.RectangleContainsScreenPoint(viewport.rectTransform,data.pressPosition,data.pressEventCamera)) yaw+=data.delta.x*.35f; }
    public void OnScroll(PointerEventData data) { if(IsOpen) Zoom(-data.scrollDelta.y*.2f); }
    private void Zoom(float delta) => distance=Mathf.Clamp(distance+delta,.8f,5.5f);
    public void Close() { if(photoPrototype!=null && photoPrototype.IsOpen){photoPrototype.Close();return;}Release();gameObject.SetActive(false);closed?.Invoke(); }
    private void OnDisable() => Release();
    private void OnDestroy() => Release();
    private void Release()
    {
        if(photoPrototype!=null && photoPrototype.IsOpen)photoPrototype.Close();
        if(viewport!=null) viewport.texture=null;
        if(camera!=null) camera.targetTexture=null;
        if(texture!=null){texture.Release();Dispose(texture);texture=null;}
        if(anchor!=null)Dispose(anchor);if(cameraObject!=null)Dispose(cameraObject);if(fill!=null)Dispose(fill);
        anchor=cameraObject=fill=visualRoot=null;camera=null;animator=null;
    }
    private static void Dispose(UnityEngine.Object obj) {if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    private static RectTransform Rect(string name,Transform parent,Vector2 minimum,Vector2 maximum)
    {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=minimum;rect.anchorMax=maximum;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
    private static void Label(Transform parent,string text,Vector2 minimum,Vector2 maximum,int size)
    {var label=Rect("Label",parent,minimum,maximum).gameObject.AddComponent<Text>();label.text=text;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;}
    private static Text LabelText(Transform parent,string text,Vector2 minimum,Vector2 maximum,int size)
    {var label=Rect("Label",parent,minimum,maximum).gameObject.AddComponent<Text>();label.text=text;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;}
    private static void Button(Transform parent,string text,Vector2 minimum,Vector2 maximum,Action action)
    {var rect=Rect(text,parent,minimum,maximum);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.16f,.36f,.4f);var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>action());Label(rect,text,Vector2.zero,Vector2.one,42);}
}
