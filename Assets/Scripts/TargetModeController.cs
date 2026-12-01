using UnityEngine;

[DisallowMultipleComponent]
public sealed class TargetModeController : MonoBehaviour
{
    [SerializeField] private GameSession session;
    [SerializeField] private GameScore gameScore;
    [SerializeField] private GameSettings settings;
    [SerializeField] private MovingTarget photoTarget;
    [SerializeField] private BoxCollider floor;
    [SerializeField] private AvatarTargetDefinition avatarDefinition;
    [SerializeField] private bool avatarArenaMovement = true;
    public AvatarTargetDefinition AvatarDefinition => avatarDefinition;
    private AvatarTarget avatarInstance;
    private bool libraryLoaded, personalized;
    private OfflineAvatarData savedAvatar;
    public OfflineAvatarData SavedAvatar { get { if(!libraryLoaded){savedAvatar=OfflineAvatarStore.Load();libraryLoaded=true;}return savedAvatar;} }
    public bool PersonalizedSelected => personalized;
    public bool SelectAvatar(bool useSaved)
    {
        if(!CanSwitch || (useSaved && (SavedAvatar==null || OfflineHeadTemplate.Load(SavedAvatar.template)==null)))return false;
        if(personalized!=useSaved)DiscardAvatar();
        personalized=useSaved;return SelectMode(TargetMode.Avatar);
    }
    public bool SaveAndSelectAvatar(OfflineAvatarData data,out string error)
    {
        error=null;if(!CanSwitch){error="Finish the current round before selecting an avatar.";return false;}
        if(!OfflineAvatarStore.Save(data,out error))return false;
        savedAvatar=JsonUtility.FromJson<OfflineAvatarData>(JsonUtility.ToJson(data));libraryLoaded=true;
        DiscardAvatar();personalized=true;if(SelectMode(TargetMode.Avatar))return true;error="The face was saved but could not be displayed. The included avatar is selected.";return false;
    }
    public bool DeleteSavedAvatar()
    {
        if(!CanSwitch || !OfflineAvatarStore.Delete())return false;
        savedAvatar=null;libraryLoaded=true;personalized=false;DiscardAvatar();
        if(CurrentMode==TargetMode.Avatar)SelectMode(TargetMode.Avatar);return true;
    }
    private void DiscardAvatar()
    {
        if(avatarInstance==null)return;
        avatarInstance.gameObject.SetActive(false);Destroy(avatarInstance.gameObject);avatarInstance=null;
    }
    public TargetMode CurrentMode { get; private set; } = TargetMode.MovingPhoto;
    public MovingTarget ActiveTarget => CurrentMode == TargetMode.Avatar && avatarInstance != null
        ? avatarInstance.GetComponent<MovingTarget>() : photoTarget;
    public bool CanSwitch => session != null && TargetModeRules.CanSwitch(session.State);
    public bool AvatarReady => avatarDefinition != null && avatarDefinition.IsReady;

    public void CycleMode()
    {
        if (CanSwitch) SelectMode(TargetModeRules.Next(CurrentMode, AvatarReady));
    }

    public bool SelectMode(TargetMode mode)
    {
        if (!CanSwitch || photoTarget == null || (mode == TargetMode.Avatar && !AvatarReady)) return false;
        if (mode == TargetMode.Avatar && avatarInstance == null)
        {
            // Avatar setup tool saves an inactive root, so references are injected before Awake/OnEnable.
            if (avatarDefinition.targetPrefab.activeSelf)
            {
                Debug.LogWarning("Avatar target prefab must have an inactive root; rebuild it with Tools > Splat > Avatar setup.", this);
                return false;
            }
            Vector3 position = photoTarget.StartingPosition;
            if (floor != null) position.y = floor.bounds.max.y + AvatarTarget.PreparedHeight * .5f + .03f;
            GameObject instance = Instantiate(avatarDefinition.targetPrefab, position, Quaternion.identity);
            instance.name = "AvatarTarget";
            avatarInstance = instance.GetComponent<AvatarTarget>();
            if(personalized && SavedAvatar!=null)
            {
                if(!OfflineAvatarVisual.Apply(avatarInstance.VisualAnimator.gameObject,SavedAvatar,out string error))
                {Destroy(instance);avatarInstance=null;personalized=false;SelectMode(mode);return false;}
            }
            avatarInstance.GetComponent<MovingTarget>().ConfigureFrom(photoTarget, session);
            avatarInstance.GetComponent<MovingTarget>().ConfigureArena(floor, avatarArenaMovement);
            avatarInstance.Configure(session, gameScore, settings);
        }
        TomatoSplatterEffect.Clear();
        CurrentMode = mode;
        photoTarget.gameObject.SetActive(mode != TargetMode.Avatar);
        photoTarget.SetMovementEnabled(mode == TargetMode.MovingPhoto);
        if (avatarInstance != null) avatarInstance.gameObject.SetActive(mode == TargetMode.Avatar);
        return true;
    }

    private void OnDestroy()
    {
        if (avatarInstance == null) return;
        if (Application.isPlaying) Destroy(avatarInstance.gameObject);
        else DestroyImmediate(avatarInstance.gameObject);
    }
}
