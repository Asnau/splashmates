using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A small runtime uGUI view; the existing room and scene objects stay intact.
[DisallowMultipleComponent]
public sealed class RoundUI : MonoBehaviour
{
    [SerializeField] private GameSession session;
    [SerializeField] private GameScore gameScore;
    [SerializeField] private GameSettings settings;
    [SerializeField] private TargetModeController targetModes;
    private Text targetModeLabel, difficultyLabel, dodgeCue;
    private GameObject targetModeButton;
    private GameObject avatarCreatorButton;
    private AvatarPreviewUI avatarPreview;
    private int shownDifficulty = -1;
    private bool shownStationary;
    private Toggle soundToggle, vibrationToggle, motionToggle;
    private Slider volumeSlider;
    private Text volumeLabel;
    [Header("Score Feedback")]
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.1f)] private float popupDuration = 0.7f;
    [SerializeField, Min(0f)] private float popupRise = 55f;
    private const int PopupCount = 6;
    private const float HudHeight = 128f;
    private readonly Text[] popups = new Text[PopupCount];
    private readonly Vector2[] popupStarts = new Vector2[PopupCount];
    private readonly double[] popupTimes = new double[PopupCount];
    private RectTransform popupRoot;
    private int nextPopup, lastComboMultiplier = 1;
    private double comboPulseStartedAt = -1.0;
    private Font font;
    private RectTransform safeRoot;
    private RectTransform menuContent;
    private GameObject hud;
    private GameObject overlay;
    private Text scoreLabel, timeLabel, comboLabel, titleLabel, messageLabel, buttonLabel, helpLabel;
    private bool showingTutorial;
    private bool confirmingExit;
#if UNITY_ANDROID && !UNITY_EDITOR
    private bool previousBackLeavesApp;
    private bool ownsBackPolicy;
#endif
    private GameRoundState shownState = (GameRoundState)(-1);
    private int shownSeconds = -1, shownScore = -1, shownStreak = -1, shownMultiplier = -1;
    private Rect previousSafeArea;
    private int previousWidth, previousHeight;

    private void Start()
    {
        if (session == null || gameScore == null)
        {
            Debug.LogError("Round UI requires a Game Session and Game Score reference.", this);
            enabled = false;
            return;
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvasObject = new GameObject("RoundCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        safeRoot = CreateRect("SafeArea", canvasObject.transform);
        Stretch(safeRoot);

        RectTransform hudRect = CreateRect("RoundHUD", safeRoot);
        hud = hudRect.gameObject;
        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = Vector2.one;
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.sizeDelta = new Vector2(0f, HudHeight);
        AddBackground(hudRect, new Color(0.05f, 0.06f, 0.08f, 0.85f));
        scoreLabel = CreateText("Score", hudRect, new Vector2(300f, 90f), Vector2.zero, 36);
        timeLabel = CreateText("Time", hudRect, new Vector2(240f, 90f), Vector2.zero, 42);
        comboLabel = CreateText("Combo", hudRect, new Vector2(300f, 90f), Vector2.zero, 34);
        SetHudRegion(scoreLabel.rectTransform, 0.015f, 0.285f, 100f);
        SetHudRegion(timeLabel.rectTransform, 0.30f, 0.48f, 100f);
        SetHudRegion(comboLabel.rectTransform, 0.50f, 0.82f, 100f);
        difficultyLabel = CreateText("Difficulty", hudRect, new Vector2(400f, 32f), new Vector2(0f, -48f), 24);
        difficultyLabel.raycastTarget = false;
        RectTransform pauseRect = CreateRect("Pause", hudRect);
        SetHudRegion(pauseRect, 0.84f, 0.99f, 120f);
        Image pauseImage = AddBackground(pauseRect, new Color(0.22f, 0.24f, 0.28f, 1f));
        Button pauseButton = pauseRect.gameObject.AddComponent<Button>();
        pauseButton.targetGraphic = pauseImage;
        pauseButton.onClick.AddListener(session.PauseRound);
        RectTransform pauseTextRect = CreateText("Label", pauseRect, Vector2.zero, Vector2.zero, 32).rectTransform;
        Stretch(pauseTextRect);
        pauseTextRect.GetComponent<Text>().text = "Pause";

        popupRoot = CreateRect("ScorePopups", safeRoot);
        Stretch(popupRoot);
        dodgeCue = CreateText("DodgeCue", popupRoot, new Vector2(420f, 72f), Vector2.zero, 34);
        dodgeCue.color = new Color(1f, .78f, .25f);
        dodgeCue.raycastTarget = false;
        dodgeCue.gameObject.SetActive(false);
        for (int i = 0; i < PopupCount; i++)
        {
            Text popup = CreateText("ScorePopup_" + (i + 1), popupRoot,
                new Vector2(300f, 80f), Vector2.zero, 40);
            Outline outline = popup.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            popup.gameObject.SetActive(false);
            popups[i] = popup;
        }

        RectTransform overlayRect = CreateRect("RoundOverlay", safeRoot);
        overlay = overlayRect.gameObject;
        Stretch(overlayRect);
        AddBackground(overlayRect, new Color(0.02f, 0.025f, 0.035f, 0.86f));
        menuContent = CreateRect("MenuContent", overlayRect);
        menuContent.sizeDelta = new Vector2(840f, 960f);
        titleLabel = CreateText("Title", menuContent, new Vector2(800f, 100f), new Vector2(0f, 170f), 60);
        messageLabel = CreateText("Message", menuContent, new Vector2(780f, 180f), new Vector2(0f, 20f), 36);
        RectTransform buttonRect = CreateRect("StartOrRetry", menuContent);
        buttonRect.sizeDelta = new Vector2(420f, 110f);
        buttonRect.anchoredPosition = new Vector2(0f, -170f);
        Image buttonImage = AddBackground(buttonRect, new Color(0.65f, 0.13f, 0.06f, 1f));
        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(StartOrRetry);
        buttonLabel = CreateText("Label", buttonRect, new Vector2(400f, 100f), Vector2.zero, 42);

        if (targetModes != null)
        {
            RectTransform modeRect = CreateRect("TargetMode", menuContent);
            modeRect.sizeDelta = new Vector2(470f, 90f); modeRect.anchoredPosition = new Vector2(-110f, 350f);
            Image modeImage = AddBackground(modeRect, new Color(.22f, .24f, .28f));
            Button modeButton = modeRect.gameObject.AddComponent<Button>(); modeButton.targetGraphic = modeImage;
            modeButton.onClick.AddListener(() => { targetModes.CycleMode(); RefreshOverlay(session.State); });
            targetModeLabel = CreateText("Label", modeRect, new Vector2(450f, 80f), Vector2.zero, 28);
            targetModeButton = modeRect.gameObject;
            avatarPreview = AvatarPreviewUI.Create(safeRoot,targetModes,()=>RefreshOverlay(session.State));
            RectTransform creator = CreateRect("AvatarCreatorButton",menuContent);
            creator.sizeDelta=new Vector2(200f,90f);creator.anchoredPosition=new Vector2(245f,350f);
            Image creatorImage=AddBackground(creator,new Color(.12f,.38f,.42f));
            Button creatorButton=creator.gameObject.AddComponent<Button>();creatorButton.targetGraphic=creatorImage;
            creatorButton.onClick.AddListener(avatarPreview.Open);
            CreateText("Label",creator,new Vector2(190f,85f),Vector2.zero,27).text="Avatar\nCreator";
            avatarCreatorButton=creator.gameObject;
        }

        RectTransform helpRect = CreateRect("Help", overlayRect);
        helpRect.anchorMin = helpRect.anchorMax = Vector2.one;
        helpRect.sizeDelta = new Vector2(180f, 120f);
        helpRect.anchoredPosition = new Vector2(-110f, -76f);
        Image helpImage = AddBackground(helpRect, new Color(0.22f, 0.24f, 0.28f, 1f));
        Button helpButton = helpRect.gameObject.AddComponent<Button>();
        helpButton.targetGraphic = helpImage;
        helpButton.onClick.AddListener(ToggleTutorial);
        helpLabel = CreateText("Label", helpRect, new Vector2(170f, 110f), Vector2.zero, 34);

        if (settings != null)
        {
            soundToggle = CreateToggle("Sound", menuContent, new Vector2(-260f, -300f), 34);
            vibrationToggle = CreateToggle("Vibration\n(Android)", menuContent, new Vector2(0f, -300f), 30);
            motionToggle = CreateToggle("Reduced\nmotion", menuContent, new Vector2(260f, -300f), 32);
            soundToggle.SetIsOnWithoutNotify(settings.SoundEnabled);
            vibrationToggle.SetIsOnWithoutNotify(settings.VibrationEnabled);
            motionToggle.SetIsOnWithoutNotify(settings.ReducedMotion);
            soundToggle.onValueChanged.AddListener(settings.SetSoundEnabled);
            vibrationToggle.onValueChanged.AddListener(settings.SetVibrationEnabled);
            motionToggle.onValueChanged.AddListener(settings.SetReducedMotion);
            CreateVolumeControl(menuContent);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Android's back policy is separate from device input polling.
        previousBackLeavesApp = UnityEngine.Input.backButtonLeavesApp;
        ownsBackPolicy = true;
        UnityEngine.Input.backButtonLeavesApp = false;
#endif

        // Existing input package supports mouse and touch UI without switching backends.
        if (EventSystem.current == null)
        {
            var eventObject = new GameObject("RoundEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(transform, false);
        }
        showingTutorial = settings != null && !settings.TutorialSeen && session.State == GameRoundState.Ready;
        ApplySafeArea();
        Refresh();
        if (playerCamera == null)
            playerCamera = Camera.main;
        lastComboMultiplier = gameScore.CurrentMultiplier;
        gameScore.HitScored += ShowScorePopup;
        gameScore.ComboChanged += OnComboChanged;
        gameScore.ScoreChanged += OnScoreChanged;
    }

    private void Update()
    {
        if (safeRoot == null)
            return;
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)) HandleBack();
        ApplySafeArea();
        Refresh();
        AnimateFeedback();
        UpdateTargetFeedback();
    }

    private void StartOrRetry()
    {
        if (confirmingExit)
        {
#if UNITY_EDITOR
            Debug.Log("Exit requested. Application.Quit is ignored in the Unity Editor.");
            confirmingExit = false;
            RefreshOverlay(session.State);
#else
            Application.Quit();
#endif
            return;
        }
        if (showingTutorial)
        {
            DismissTutorial();
            return;
        }
        if (session.State == GameRoundState.Paused)
            session.ResumeRound();
        else
            session.StartRound();
        Refresh();
    }

    private void ToggleTutorial()
    {
        if (confirmingExit)
        {
            confirmingExit = false;
            RefreshOverlay(session.State);
            return;
        }
        if (session.State == GameRoundState.Playing)
            return;
        if (showingTutorial)
            DismissTutorial();
        else
        {
            showingTutorial = true;
            RefreshOverlay(session.State);
        }
    }

    private void DismissTutorial()
    {
        showingTutorial = false;
        if (settings != null)
            settings.MarkTutorialSeen();
        RefreshOverlay(session.State);
    }

    private void RefreshOverlay(GameRoundState state)
    {
        bool ready = state == GameRoundState.Ready;
        bool paused = state == GameRoundState.Paused;
        helpLabel.text = confirmingExit ? "Cancel" : showingTutorial ? "Close" : "Help";
        titleLabel.rectTransform.anchoredPosition = new Vector2(0f, showingTutorial ? 210f : 170f);
        titleLabel.fontSize = showingTutorial ? 50 : 60;
        messageLabel.rectTransform.sizeDelta = new Vector2(780f, showingTutorial ? 240f : 180f);
        messageLabel.fontSize = showingTutorial ? 32 : 36;
        if (targetModeButton != null)
        {
            targetModeButton.SetActive(targetModes.CanSwitch && !showingTutorial && !confirmingExit);
            if(avatarCreatorButton!=null) avatarCreatorButton.SetActive(targetModes.CanSwitch && targetModes.AvatarReady && !showingTutorial && !confirmingExit);
            targetModeLabel.text = targetModes.CurrentMode == TargetMode.Avatar ? "Target: Avatar" :
                targetModes.CurrentMode == TargetMode.StaticPhoto ? "Target: Static photo" : "Target: Moving photo";
        }
        bool avatar = targetModes != null && targetModes.CurrentMode == TargetMode.Avatar;
        string targetName = avatar ? "avatar" : "photo";

        if (confirmingExit)
        {
            titleLabel.text = "Exit game?";
            messageLabel.text = "Your settings are saved.\nExit now, or choose Cancel to stay.";
            buttonLabel.text = "Exit";
        }
        else if (showingTutorial)
        {
            titleLabel.text = "How to play";
            string action = Application.isMobilePlatform ? "Tap" : "Click";
            messageLabel.text = action + " the " + targetName + " to aim and throw.\n" +
                "Target hits score; room hits don't.\n" +
                "Keep hitting; misses reset your combo.\n" +
                "Watch for a warning before each dodge.\n" +
                "Use Pause for a break or settings.\n" +
                "Round length: " + session.RoundDuration.ToString("0") + " seconds.";
            buttonLabel.text = "Got it";
        }
        else
        {
            titleLabel.text = ready ? "Splat!" : paused ? "Paused" : "Round complete";
            messageLabel.text = ready
                ? session.RoundDuration.ToString("0") + " seconds\nHit the " + targetName + " to score. Keep hitting to build combos."
                : paused ? "Score: " + gameScore.CurrentScore + "\nTime left: " + Mathf.CeilToInt(session.RemainingSeconds) + "s"
                : "Final score: " + session.FinalScore + "\nReady for another round?";
            buttonLabel.text = ready ? "Start" : paused ? "Resume" : "Retry";
        }
        if (settings != null && soundToggle != null && vibrationToggle != null)
        {
            soundToggle.SetIsOnWithoutNotify(settings.SoundEnabled);
            vibrationToggle.SetIsOnWithoutNotify(settings.VibrationEnabled);
            motionToggle.SetIsOnWithoutNotify(settings.ReducedMotion);
            volumeSlider.SetValueWithoutNotify(settings.MasterVolume);
            RefreshVolumeLabel(settings.MasterVolume);
        }
    }

    private void Refresh()
    {
        GameRoundState state = session.State;
        if (state != shownState)
        {
            shownState = state;
            HidePopups();
            bool playing = state == GameRoundState.Playing;
            hud.SetActive(playing);
            overlay.SetActive(!playing);
            if (playing)
            {
                showingTutorial = false;
                confirmingExit = false;
            }
            if (!playing)
                RefreshOverlay(state);
        }

        // Rebuild text only when values change, rather than allocating every frame.
        int seconds = Mathf.CeilToInt(session.RemainingSeconds);
        if (seconds != shownSeconds) { shownSeconds = seconds; timeLabel.text = seconds + "s"; }
        if (gameScore.CurrentScore != shownScore)
        { shownScore = gameScore.CurrentScore; scoreLabel.text = "Score: " + shownScore; }
        if (gameScore.CurrentStreak != shownStreak || gameScore.CurrentMultiplier != shownMultiplier)
        {
            shownStreak = gameScore.CurrentStreak;
            shownMultiplier = gameScore.CurrentMultiplier;
            comboLabel.text = "x" + shownMultiplier + "  Streak: " + shownStreak;
            comboLabel.color = shownMultiplier > 1 ? new Color(1f, 0.83f, 0.35f) : Color.white;
        }
    }

    private void UpdateTargetFeedback()
    {
        if (targetModes == null || dodgeCue == null) return;
        MovingTarget target = targetModes.ActiveTarget;
        bool playing = session.IsPlaying && target != null;
        bool stationary = target == null || !target.IsMoving;
        int difficulty = target != null ? target.Difficulty : 0;
        if (difficulty != shownDifficulty || stationary != shownStationary)
        {
            shownDifficulty = difficulty; shownStationary = stationary;
            difficultyLabel.text = stationary ? "Practice" : difficulty == 2 ? "Hard" : difficulty == 1 ? "Medium" : "Easy";
        }
        bool warning = playing && !stationary && target.MovementState == TargetMovementState.TelegraphDodge;
        dodgeCue.gameObject.SetActive(warning);
        if (!warning) return;
        dodgeCue.text = target.DodgeDirection < 0 ? "Dodge left" : "Dodge right";
        Vector3 screen = playerCamera.WorldToScreenPoint(target.transform.position + Vector3.up * target.CueHeight);
        if (screen.z <= 0f) { dodgeCue.gameObject.SetActive(false); return; }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(popupRoot, screen, null, out Vector2 point);
        Rect bounds = popupRoot.rect;
        point.x = Mathf.Clamp(point.x, bounds.xMin + 210f, bounds.xMax - 210f);
        point.y = Mathf.Clamp(point.y, bounds.yMin + 40f, bounds.yMax - HudHeight - 40f);
        dodgeCue.rectTransform.anchoredPosition = point;
    }

    private void ShowScorePopup(int points, int multiplier, Vector3 worldPosition)
    {
        if (!isActiveAndEnabled || !session.IsPlaying || playerCamera == null)
            return;
        Vector3 screen = playerCamera.WorldToScreenPoint(worldPosition);
        if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(popupRoot,
                new Vector2(screen.x, screen.y), null, out Vector2 local))
            return;

        int index = nextPopup;
        nextPopup = (nextPopup + 1) % PopupCount;
        local += new Vector2((index % 3 - 1) * 24f, 20f);
        local = ClampPopupPosition(local, popupRoot.rect,
            settings != null && settings.ReducedMotion ? 0f : Mathf.Max(0f, popupRise));
        popupStarts[index] = local;
        popupTimes[index] = Time.timeAsDouble;
        Text popup = popups[index];
        popup.text = "+" + points + (multiplier > 1 ? "  x" + multiplier : "");
        popup.color = multiplier > 1 ? new Color(1f, 0.83f, 0.35f) : Color.white;
        popup.rectTransform.anchoredPosition = local;
        popup.gameObject.SetActive(true);
    }

    private void OnComboChanged(int streak, int multiplier)
    {
        if (isActiveAndEnabled && session.IsPlaying && multiplier > lastComboMultiplier &&
            (settings == null || !settings.ReducedMotion))
            comboPulseStartedAt = Time.timeAsDouble;
        if (multiplier <= 1)
        {
            comboPulseStartedAt = -1.0;
            comboLabel.rectTransform.localScale = Vector3.one;
        }
        lastComboMultiplier = multiplier;
    }

    private void OnScoreChanged(int score)
    {
        if (score == 0)
            HidePopups();
    }

    private void AnimateFeedback()
    {
        double now = Time.timeAsDouble;
        float duration = Mathf.Max(0.1f, popupDuration);
        for (int i = 0; i < PopupCount; i++)
        {
            Text popup = popups[i];
            if (!popup.gameObject.activeSelf)
                continue;
            float progress = (float)(now - popupTimes[i]) / duration;
            if (!session.IsPlaying || progress >= 1f)
            {
                popup.gameObject.SetActive(false);
                continue;
            }
            popup.rectTransform.anchoredPosition = ClampPopupPosition(
                popupStarts[i] + Vector2.up * ((settings != null && settings.ReducedMotion ? 0f : popupRise) * progress), popupRoot.rect, 0f);
            Color color = popup.color;
            color.a = 1f - Mathf.Clamp01(progress);
            popup.color = color;
        }
        if (settings != null && settings.ReducedMotion)
        {
            comboPulseStartedAt = -1;
            comboLabel.rectTransform.localScale = Vector3.one;
        }
        if (comboPulseStartedAt >= 0.0)
        {
            float fade = 1f - Mathf.Clamp01((float)(now - comboPulseStartedAt) / 0.2f);
            comboLabel.rectTransform.localScale = Vector3.one * (1f + 0.12f * fade * fade);
            if (fade <= 0f)
                comboPulseStartedAt = -1.0;
        }
    }

    private static Vector2 ClampPopupPosition(Vector2 position, Rect bounds, float reserveRise)
    {
        float marginX = Mathf.Min(150f, bounds.width * 0.5f);
        position.x = Mathf.Clamp(position.x, bounds.xMin + marginX, bounds.xMax - marginX);
        // Leave room for the HUD and text height, including after a view resize.
        float marginY = Mathf.Min(40f, bounds.height * 0.5f);
        position.y = Mathf.Clamp(position.y, bounds.yMin + marginY,
            Mathf.Max(bounds.yMin + marginY, bounds.yMax - HudHeight - marginY - reserveRise));
        return position;
    }

    private void HidePopups()
    {
        foreach (Text popup in popups)
            if (popup != null)
                popup.gameObject.SetActive(false);
        nextPopup = 0;
        comboPulseStartedAt = -1.0;
        if (comboLabel != null)
            comboLabel.rectTransform.localScale = Vector3.one;
    }

    private void OnDisable() => HidePopups();

    private void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ownsBackPolicy) UnityEngine.Input.backButtonLeavesApp = previousBackLeavesApp;
#endif
        if (gameScore == null)
            return;
        gameScore.HitScored -= ShowScorePopup;
        gameScore.ComboChanged -= OnComboChanged;
        gameScore.ScoreChanged -= OnScoreChanged;
    }

    private void ApplySafeArea()
    {
        Rect safeArea = Screen.safeArea;
        if (Screen.width <= 0 || Screen.height <= 0 ||
            (safeArea == previousSafeArea && Screen.width == previousWidth && Screen.height == previousHeight))
            return;
        previousSafeArea = safeArea;
        previousWidth = Screen.width;
        previousHeight = Screen.height;
        safeRoot.anchorMin = new Vector2(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height);
        safeRoot.anchorMax = new Vector2(safeArea.xMax / Screen.width, safeArea.yMax / Screen.height);
        safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        // Rects may still reflect the previous frame during startup or rotation.
        // Force layout only on screen/safe-area changes, never on ordinary frames.
        Canvas.ForceUpdateCanvases();
        menuContent.localScale = Vector3.one * CalculateMenuScale(safeRoot.rect.size);
    }

    private static float CalculateMenuScale(Vector2 safeSize)
    {
        float widthScale = (safeSize.x - 32f) / 840f;
        float heightScale = (safeSize.y - 32f) / 960f;
        return Mathf.Max(0.01f, Mathf.Min(1f, Mathf.Min(widthScale, heightScale)));
    }

    private static void SetHudRegion(RectTransform rect, float left, float right, float height)
    {
        rect.anchorMin = new Vector2(left, 0.5f);
        rect.anchorMax = new Vector2(right, 0.5f);
        rect.sizeDelta = new Vector2(0f, height);
        rect.anchoredPosition = Vector2.zero;
    }

    private Toggle CreateToggle(string label, RectTransform parent, Vector2 position, int fontSize)
    {
        RectTransform rect = CreateRect(label.Replace("\n", " ") + "Toggle", parent);
        rect.sizeDelta = new Vector2(240f, 120f);
        rect.anchoredPosition = position;
        AddBackground(rect, new Color(0.14f, 0.16f, 0.19f, 1f));
        RectTransform box = CreateRect("Checkbox", rect);
        box.sizeDelta = new Vector2(52f, 52f);
        box.anchoredPosition = new Vector2(-82f, 0f);
        Image boxImage = AddBackground(box, new Color(0.3f, 0.32f, 0.36f, 1f));
        boxImage.raycastTarget = false;
        RectTransform mark = CreateRect("Checked", box);
        mark.sizeDelta = new Vector2(30f, 30f);
        Image checkImage = AddBackground(mark, new Color(1f, 0.68f, 0.25f, 1f));
        checkImage.raycastTarget = false;
        Toggle toggle = rect.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = boxImage;
        toggle.graphic = checkImage;
        CreateText("Label", rect, new Vector2(150f, 112f), new Vector2(30f, 0f), fontSize).text = label;
        return toggle;
    }

    private void HandleBack()
    {
        if(avatarPreview!=null && avatarPreview.IsOpen){avatarPreview.Close();return;}
        if (confirmingExit) { confirmingExit = false; RefreshOverlay(session.State); }
        else if (showingTutorial) DismissTutorial();
        else if (session.State == GameRoundState.Playing) session.PauseRound();
        else if (session.State == GameRoundState.Paused) session.ResumeRound();
        else { confirmingExit = true; RefreshOverlay(session.State); }
    }

    private void CreateVolumeControl(RectTransform parent)
    {
        RectTransform row = CreateRect("Volume", parent);
        row.sizeDelta = new Vector2(760f, 80f);
        row.anchoredPosition = new Vector2(0f, -410f);
        volumeLabel = CreateText("Label", row, new Vector2(220f, 70f), new Vector2(-270f, 0f), 32);
        RectTransform sliderRect = CreateRect("Slider", row);
        sliderRect.sizeDelta = new Vector2(500f, 80f);
        sliderRect.anchoredPosition = new Vector2(100f, 0f);
        // Full-height background provides a large drag target, not just a thin track.
        AddBackground(sliderRect, new Color(0.14f, 0.16f, 0.19f, 1f));
        RectTransform track = CreateRect("Track", sliderRect);
        track.sizeDelta = new Vector2(460f, 14f);
        AddBackground(track, new Color(0.4f, 0.42f, 0.46f, 1f)).raycastTarget = false;
        RectTransform handles = CreateRect("HandleArea", sliderRect);
        Stretch(handles);
        handles.offsetMin = new Vector2(20f, 0f);
        handles.offsetMax = new Vector2(-20f, 0f);
        RectTransform handle = CreateRect("Handle", handles);
        handle.sizeDelta = new Vector2(32f, 64f);
        Image handleImage = AddBackground(handle, new Color(1f, 0.68f, 0.25f));
        volumeSlider = sliderRect.gameObject.AddComponent<Slider>();
        volumeSlider.handleRect = handle;
        volumeSlider.targetGraphic = handleImage;
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.SetValueWithoutNotify(settings.MasterVolume);
        RefreshVolumeLabel(settings.MasterVolume);
        volumeSlider.onValueChanged.AddListener(value =>
        {
            settings.SetMasterVolume(value);
            RefreshVolumeLabel(value);
        });
    }

    private void RefreshVolumeLabel(float value) => volumeLabel.text = "Volume " + Mathf.RoundToInt(value * 100f) + "%";

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Image AddBackground(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private Text CreateText(string name, RectTransform parent, Vector2 size, Vector2 position, int fontSize)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.supportRichText = false;
        return text;
    }
}
