using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Fully local creation/edit flow. The existing Creator owns the only 3D camera and RenderTexture.
public sealed class OfflineFacePrototypeUI : MonoBehaviour, IDragHandler, IScrollHandler
{
    private readonly OfflineFaceOperation operation = new OfflineFaceOperation();
    private Text status, heading, processLabel;
    private RawImage photo;
    private Texture2D preview;
    private Toggle authorization;
    private Button select, process, accept;
    private Action closed;
    private AvatarPreviewUI owner;
    private TargetModeController modes;
    private bool waiting, waitingForPicker, dirty;
    private float started, lastGeometryUpdate;
    private GameObject receiver, slidersRoot;
    private Slider[] sliders;
    private OfflineAvatarData draft;
    private float[] lastValidControls;
    private readonly List<float[]> history = new List<float[]>();
    private CancellationTokenSource cancellation;
    private Task<Generation> generation;
    private int generationId;
    private int debugView;
    private Text debugLabel;
    private sealed class Generation { public OfflineAvatarData data; public Color32[] pixels; public Color skin; }
    public bool IsOpen => gameObject.activeSelf;
    public void Configure(AvatarPreviewUI previewOwner,TargetModeController controller){owner=previewOwner;modes=controller;}

    public static OfflineFacePrototypeUI Create(Transform parent, Action onClose)
    {
        RectTransform root = Rect("OfflinePhotoPrototype", parent, Vector2.zero, Vector2.one);
        root.gameObject.SetActive(false);
        var ui = root.gameObject.AddComponent<OfflineFacePrototypeUI>(); ui.closed = onClose;
        root.gameObject.AddComponent<Image>().color = new Color(.035f,.075f,.09f,1);
        ui.heading=Label(root,"Create a 3D face",new Vector2(.02f,.9f),new Vector2(.8f,.99f),44);
        Label(root,"Photo fixes 2 - use a neutral front photo. Likeness remains approximate.",new Vector2(.02f,.81f),new Vector2(.98f,.89f),26);
        Button(root,"Back",new Vector2(.83f,.9f),new Vector2(.98f,.99f),ui.Close);
        RectTransform imageArea=Rect("Face viewport",root,new Vector2(.03f,.32f),new Vector2(.49f,.8f));
        RectTransform image=Rect("LocalPhoto",imageArea,Vector2.zero,Vector2.one);
        ui.photo=image.gameObject.AddComponent<RawImage>();ui.photo.raycastTarget=false;ui.photo.color=Color.clear;
        var debug=Button(root,"Render view",new Vector2(.03f,.765f),new Vector2(.31f,.815f),()=>ui.CycleView());ui.debugLabel=debug.GetComponentInChildren<Text>();ui.debugLabel.text="View: lit";
        var aspect=image.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        ui.status=Label(root,"Choose a locally stored, authorized JPEG/PNG.\nNothing is uploaded.",new Vector2(.04f,.15f),new Vector2(.5f,.24f),23);
        Button(root,"Full body",new Vector2(.03f,.25f),new Vector2(.17f,.31f),()=>ui.owner?.FullView());
        Button(root,"Face",new Vector2(.19f,.25f),new Vector2(.32f,.31f),()=>ui.owner?.FaceView());
        Button(root,"Zoom +",new Vector2(.34f,.25f),new Vector2(.43f,.31f),()=>ui.owner?.ChangeZoom(-.2f));
        Button(root,"-",new Vector2(.44f,.25f),new Vector2(.49f,.31f),()=>ui.owner?.ChangeZoom(.2f));
        ui.slidersRoot=Rect("Face adjustments",root,new Vector2(.53f,.32f),new Vector2(.97f,.8f)).gameObject;
        ui.sliders=new Slider[10];
        for(int i=0;i<10;i++)
        {
            int index=i;float top=1-i*.1f;
            RectTransform row=Rect(OfflineHeadGeometry.FeatureNames[i],ui.slidersRoot.transform,new Vector2(0,top-.095f),new Vector2(1,top));
            Label(row,OfflineHeadGeometry.FeatureNames[i],Vector2.zero,new Vector2(.44f,1),23);
            RectTransform track=Rect("Slider",row,new Vector2(.46f,.17f),new Vector2(.98f,.83f));
            var background=track.gameObject.AddComponent<Image>();background.color=new Color(.12f,.25f,.28f);
            var slider=track.gameObject.AddComponent<Slider>();slider.minValue=-.25f;slider.maxValue=.25f;slider.value=0;
            var area=Rect("Handle area",track,Vector2.zero,Vector2.one);
            var handle=Rect("Handle",area,new Vector2(0,0),new Vector2(0,1));handle.sizeDelta=new Vector2(24,0);
            var mark=handle.gameObject.AddComponent<Image>();mark.color=new Color(1,.68f,.25f);
            slider.handleRect=handle;slider.targetGraphic=mark;
            slider.onValueChanged.AddListener(value=>ui.ChangeFeature(index,value));ui.sliders[i]=slider;
        }
        Button(root,"Reset to original",new Vector2(.54f,.25f),new Vector2(.81f,.31f),ui.ResetFeatures);
        Button(root,"Undo",new Vector2(.83f,.25f),new Vector2(.97f,.31f),ui.Undo);
        RectTransform consent=Rect("LocalAuthorization",root,new Vector2(.53f,.15f),new Vector2(.97f,.23f));
        var bg=consent.gameObject.AddComponent<Image>();bg.color=new Color(.08f,.16f,.18f);
        ui.authorization=consent.gameObject.AddComponent<Toggle>();
        var box=Rect("Box",consent,new Vector2(.01f,.2f),new Vector2(.07f,.8f));
        var outline=box.gameObject.AddComponent<Image>();outline.color=new Color(.35f,.47f,.5f);ui.authorization.targetGraphic=outline;
        var markRect=Rect("Check",box,new Vector2(.16f,.16f),new Vector2(.84f,.84f));
        var check=markRect.gameObject.AddComponent<Image>();check.color=new Color(1,.68f,.25f);check.raycastTarget=false;ui.authorization.graphic=check;
        Label(consent,"I have permission to use this person's photo locally.",new Vector2(.09f,0),Vector2.one,22);
        ui.select=Button(root,"Choose photo",new Vector2(.025f,.035f),new Vector2(.25f,.13f),ui.Choose);
        ui.process=Button(root,"Generate face",new Vector2(.275f,.035f),new Vector2(.52f,.13f),ui.Process);ui.processLabel=ui.process.GetComponentInChildren<Text>();
        ui.accept=Button(root,"Save & use",new Vector2(.545f,.035f),new Vector2(.79f,.13f),ui.Accept);
        Button(root,"Clear / cancel",new Vector2(.815f,.035f),new Vector2(.975f,.13f),ui.Clear);
        ui.authorization.onValueChanged.AddListener(allowed=>{if(!allowed)ui.Clear();ui.RefreshControls();});
        return ui;
    }
    public void Open()
    {
        Clear();authorization.isOn=false;gameObject.SetActive(true);transform.SetAsLastSibling();heading.text="Create a 3D face";
#if UNITY_ANDROID && !UNITY_EDITOR
        status.text="Choose an authorized local JPEG/PNG.\nNothing is uploaded.";
#else
        status.text="Photo selection requires the Android build.\nSaved faces can still be previewed and edited.";
#endif
        RefreshControls();
    }
    public void EditSaved()
    {
        if(modes==null || modes.SavedAvatar==null || !modes.CanSwitch)return;
        Open();authorization.SetIsOnWithoutNotify(true);
        draft=JsonUtility.FromJson<OfflineAvatarData>(JsonUtility.ToJson(modes.SavedAvatar));
        try{ShowDraft();status.text=draft.template==OfflineHeadTemplate.LegacyRevision?"Legacy fit retained. Choose the photo again to use corrected mapping.":"Editing your saved 3D face.\nReset restores its photo-fitted base.";}
        catch{Fail("The saved face could not be previewed. The included avatar is available.");}
    }
    private void RefreshControls()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        select.interactable=authorization.isOn&&!waiting;
        process.interactable=authorization.isOn&&!waiting&&preview!=null&&operation.Active;
#else
        select.interactable=process.interactable=false;
#endif
        accept.interactable=draft!=null&&!waiting&&modes!=null&&modes.CanSwitch;
        slidersRoot.SetActive(draft!=null);
    }
    private void Choose()
    {
        if(!authorization.isOn||waiting)return;Clear();int id=operation.Begin();
        if(receiver==null){receiver=new GameObject("OfflineFaceReceiver_"+Guid.NewGuid().ToString("N"));receiver.transform.SetParent(transform,false);receiver.AddComponent<OfflineFaceReceiver>().Owner=this;}
        waiting=waitingForPicker=true;started=Time.realtimeSinceStartup;status.text="Opening the system photo picker...";
        try{Native("choose",id,receiver.name);}catch{Fail("The photo picker could not open. Try again.");}
        RefreshControls();
    }
    private void Process()
    {
        if(!authorization.isOn||waiting||preview==null||!operation.Active)return;
        if(OfflineHeadTemplate.Load()==null){Fail("Prepared head is missing. Refresh the project or install the latest APK.");return;}
        waiting=true;waitingForPicker=false;started=Time.realtimeSinceStartup;status.text="Detecting face locally...";
        try{Native("measure",operation.Id,null);}catch{Fail("Local face detection could not start.");}RefreshControls();
    }
    private void Update()
    {
        if(modes!=null && IsOpen && !modes.CanSwitch){Close();return;}
        if(generation!=null && generation.IsCompleted)
        {
            Task<Generation> finished=generation;generation=null;waiting=false;
            if(!operation.Accepts(generationId)){RefreshControls();return;}
            try
            {
                Generation result=finished.GetAwaiter().GetResult();
                var atlas=new Texture2D(512,512,TextureFormat.RGBA32,false);
                try{atlas.SetPixels32(result.pixels);atlas.Apply(false,false);byte[] png=atlas.EncodeToPNG();result.data.atlasPng=Convert.ToBase64String(png);result.data.atlasSha256=OfflineAvatarStore.Digest(png);}finally{Destroy(atlas);}
                result.data.skinR=result.skin.r;result.data.skinG=result.skin.g;result.data.skinB=result.skin.b;
                draft=result.data;operation.Cancel();ReleasePhoto();ShowDraft();
                status.text="Approximate photo fit generated.\nInspect the face; this is not realistic reconstruction.";
            }
            catch(OperationCanceledException){Clear();}
            catch{Fail("Face generation failed. Try a clear, neutral, front-facing photograph.");}
            RefreshControls();
        }
        if(waiting&&!waitingForPicker&&Time.realtimeSinceStartup-started>45)Fail("Processing timed out. Clear and try another local image.");
        if(dirty && draft!=null && Time.realtimeSinceStartup-lastGeometryUpdate>.05f){SyncFeatures();lastGeometryUpdate=Time.realtimeSinceStartup;}
    }
    private void OnApplicationPause(bool paused){if(paused && (preview!=null || generation!=null))Clear();}
    public void Receive(string json)
    {
        if(!IsOpen||string.IsNullOrEmpty(json)||json.Length>OfflineFaceMeasurements.MaximumMessageCharacters)return;
        OfflineFaceEvent value;try{value=new OfflineFaceEvent();JsonUtility.FromJsonOverwrite(json,value);}catch{Fail("Invalid local result.");return;}
        if(value==null||!operation.Accepts(value.operation))return;
        if(value.stage=="error"){Fail(SafeError(value.error)+OfflineFaceMeasurements.FailureDiagnostic(value));return;}
        if(value.stage=="cancelled"){Clear();status.text="Selection cancelled. Nothing was saved.";return;}
        if(value.stage=="decoding"){waitingForPicker=false;started=Time.realtimeSinceStartup;status.text="Reading and orienting the image...";return;}
        if(value.stage=="searching"){status.text="Looking for a small face in additional image regions...";return;}
        if(value.stage=="cropping"){status.text="Preparing a detailed face crop from the original image...";return;}
        if(value.stage=="preview")
        {
            Texture2D next=null;
            try
            {
                if(value.width<32||value.height<32||value.width>1024||value.height>1024||value.preview==null||value.preview.Length>400000)throw new InvalidOperationException();
                next=new Texture2D(2,2,TextureFormat.RGB24,false);
                if(!ImageConversion.LoadImage(next,Convert.FromBase64String(value.preview),false))throw new InvalidOperationException();
                ReleasePhoto();preview=next;next=null;photo.texture=preview;photo.color=Color.white;
                photo.GetComponent<AspectRatioFitter>().aspectRatio=(float)preview.width/preview.height;
                waiting=false;status.text="Photo ready. Generate face to fit geometry and create the local face texture.";
            }
            catch{if(next!=null)Destroy(next);Fail("The selected image could not be previewed.");}
        }
        if(value.stage=="measured")
        {
            string error=OfflineFaceMeasurements.Validate(value);if(error!=null){Fail(SafeError(error));return;}
            if(!string.IsNullOrEmpty(value.preview))
            {
                Texture2D crop=null;
                try{if(value.preview.Length>400000)throw new InvalidOperationException();byte[] bytes=Convert.FromBase64String(value.preview);crop=new Texture2D(2,2,TextureFormat.RGB24,false);if(!ImageConversion.LoadImage(crop,bytes,false)||crop.width>512||crop.height>512||crop.width<32||crop.height<32)throw new InvalidOperationException();ReleasePhoto();preview=crop;crop=null;photo.texture=preview;photo.color=Color.white;photo.GetComponent<AspectRatioFitter>().aspectRatio=(float)preview.width/preview.height;}
                catch{if(crop!=null)Destroy(crop);Fail("Face detected, but its image crop could not be decoded.");return;}
            }
            if(preview==null||owner==null){Fail("The photo was cleared. Choose it again.");return;}
            try
            {
                var data=new OfflineAvatarData{shape=OfflineHeadGeometry.Flatten(OfflineHeadGeometry.Normalize(value)),faceUV=new float[468*2]};
                for(int i=0;i<468;i++){if(value.landmarks[i*3]<0||value.landmarks[i*3]>1||value.landmarks[i*3+1]<0||value.landmarks[i*3+1]>1)throw new InvalidOperationException("The whole face must be visible inside the crop.");data.faceUV[i*2]=value.landmarks[i*3];data.faceUV[i*2+1]=1-value.landmarks[i*3+1];}
                Color32[] pixels=preview.GetPixels32();int width=preview.width,height=preview.height;
                cancellation?.Dispose();cancellation=new CancellationTokenSource();CancellationToken token=cancellation.Token;
                generationId=operation.Id;waiting=true;started=Time.realtimeSinceStartup;status.text="Fitting 3D geometry and baking the face texture locally...";
                generation=Task.Run(()=>{Color skin;Color32[] atlas=OfflineHeadGeometry.FaceAtlas(value,pixels,width,height,token,out skin);return new Generation{data=data,pixels=atlas,skin=skin};},token);
                CancelNative();
            }
            catch(InvalidOperationException errorMessage){Fail(errorMessage.Message);}
            catch{Fail("Could not fit this photograph. Try a neutral, front-facing face.");}
        }
        RefreshControls();
    }
    private void ShowDraft()
    {
        owner.ShowDraft(draft);photo.texture=owner.DisplayTexture;photo.color=Color.white;photo.GetComponent<AspectRatioFitter>().aspectRatio=1;
        debugView=0;debugLabel.text="View: lit";owner.DebugFace(0);
        lastValidControls=(float[])draft.customization.Clone();
        for(int i=0;i<sliders.Length;i++)sliders[i].SetValueWithoutNotify(draft.customization[i]);heading.text="Your photo-fitted 3D face";RefreshControls();
    }
    private void ChangeFeature(int index,float value)
    {
        if(draft==null)return;
        history.Add((float[])draft.customization.Clone());if(history.Count>20)history.RemoveAt(0);
        draft.customization[index]=Mathf.Clamp(value,-.25f,.25f);dirty=true;
    }
    private void ResetFeatures()
    {
        if(draft==null)return;history.Add((float[])draft.customization.Clone());if(history.Count>20)history.RemoveAt(0);
        Array.Clear(draft.customization,0,10);SyncFeatures();
    }
    private void Undo()
    {if(draft==null||history.Count==0)return;draft.customization=history[history.Count-1];history.RemoveAt(history.Count-1);SyncFeatures();}
    private void SyncFeatures()
    {
        try{owner?.UpdateDraft(draft);lastValidControls=(float[])draft.customization.Clone();}
        catch
        {
            if(lastValidControls==null){Fail("The face could not be fitted safely. Try another front photo.");return;}
            draft.customization=(float[])lastValidControls.Clone();history.Clear();
            status.text="That adjustment exceeded the safe mesh limits. Previous shape restored.";
        }
        for(int i=0;i<10;i++)sliders[i].SetValueWithoutNotify(draft.customization[i]);dirty=false;
    }
    private void Accept()
    {
        if(draft==null||modes==null||!modes.CanSwitch)return;
        if(dirty)SyncFeatures();if(draft==null)return;
        if(!modes.SaveAndSelectAvatar(draft,out string error)){status.text=error??"Could not select this face.";return;}
        owner.MarkSaved();Close();owner.Close();
    }
    public void OnDrag(PointerEventData data)
    {if(draft!=null&&RectTransformUtility.RectangleContainsScreenPoint(photo.rectTransform,data.pressPosition,data.pressEventCamera))owner?.Orbit(data.delta.x);}
    public void OnScroll(PointerEventData data){if(draft!=null)owner?.ChangeZoom(-data.scrollDelta.y*.2f);}
    private static string SafeError(string code)
    {
        switch(code)
        {
            case "NoFace":return "No face found. Choose a clear, front-facing photo.";
            case "NoFaceAfterRetry":return "No face landmarks returned after the bounded image search. Crop the photo closer to one face and retry.";
            case "RetryBudgetExceeded":return "Face search reached its time budget. Select a closer portrait or crop the photo first.";
            case "FaceCropFailed":return "A face candidate was found, but its detailed crop could not be validated. Try a clear, closer portrait.";
            case "NativeInferenceFailed":return "Local face inference failed. Clear and retry; this is not a no-face result.";
            case "MemoryLimit":return "Local processing ran out of memory. Close other apps and choose a smaller image.";
            case "InvalidResult":return "The local detector returned an incomplete result. Clear and retry.";
            case "MultipleFaces":return "More than one face found. Choose a single-person photo.";
            case "TooLarge":return "Choose JPEG/PNG below 10 MiB and 20 megapixels.";
            case "UnsupportedImage":return "Choose a valid JPEG or PNG image.";
            case "FaceTooSmall":case "FaceOutsideImage":return "Choose a closer, centered face with the whole face visible.";
            case "ModelUnavailable":return "The bundled face detector is unavailable. The included avatar still works.";
            default:return "Local processing failed. Clear and try another image.";
        }
    }
    private void Fail(string message){Clear();status.text=message;}
    private void CycleView(){if(draft==null)return;if(draft.template==OfflineHeadTemplate.LegacyRevision){status.text="Select the original photo again to upgrade this legacy fit.";return;}debugView=(debugView+1)%6;debugLabel.text="View: "+new[]{"lit","photo","shape","UV","mask","original"}[debugView];owner.DebugFace(debugView);}
    public void Clear()
    {
        CancelNative();operation.Cancel();cancellation?.Cancel();cancellation?.Dispose();cancellation=null;generation=null;waiting=waitingForPicker=dirty=false;
        bool hadDraft=draft!=null;draft=null;lastValidControls=null;history.Clear();ReleasePhoto();
        if(hadDraft)owner?.RestoreSelection();
        if(status!=null)status.text="Current photo and unsaved face cleared.";
        if(heading!=null)heading.text="Create a 3D face";
        if(select!=null)RefreshControls();
    }
    private void ReleasePhoto(){if(photo!=null){photo.texture=null;photo.color=Color.clear;}if(preview!=null)Destroy(preview);preview=null;}
    private void CancelNative(){if(operation.Active){try{Native("cancel",operation.Id,null);}catch{}}}
    private static void Native(string method,int id,string target)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using(var plugin=new AndroidJavaClass("com.asnaugames.splashmates.offlineface.OfflineFaceBridge"))
        {
            if(method=="choose"){using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))plugin.CallStatic(method,activity,id,target);}
            else plugin.CallStatic(method,id);
        }
#endif
    }
    public void Close(){Clear();gameObject.SetActive(false);closed?.Invoke();}
    private void OnDisable()=>Clear();
    private void OnDestroy()=>Clear();
    private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
    private static Text Label(Transform parent,string text,Vector2 min,Vector2 max,int size)
    {var t=Rect("Label",parent,min,max).gameObject.AddComponent<Text>();t.text=text;t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=size;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
    private static Button Button(Transform parent,string text,Vector2 min,Vector2 max,Action action)
    {var r=Rect(text,parent,min,max);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.16f,.36f,.4f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(()=>action());Label(r,text,Vector2.zero,Vector2.one,26);return b;}
}
