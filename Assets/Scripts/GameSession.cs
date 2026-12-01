using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameSession : MonoBehaviour
{
    [SerializeField] private GameScore gameScore;
    [SerializeField, Min(1f)] private float roundDuration = 45f;
    [SerializeField] private Material splatterTemplate;
    private readonly GameRoundClock clock = new GameRoundClock();
    private bool ownsPause;
    private float previousTimeScale;

    public GameRoundState State => clock.State;
    public int RoundId => clock.RoundId;
    public float RoundDuration => Mathf.Max(1f, roundDuration);
    public bool IsPlaying => isActiveAndEnabled && clock.IsPlaying(Time.timeAsDouble);
    public float RemainingSeconds => (float)clock.Remaining(Time.timeAsDouble);
    public int FinalScore { get; private set; }
    public event System.Action<int> RoundStarted;

    public bool AcceptsRound(int roundId) => isActiveAndEnabled && clock.AcceptsRound(roundId, Time.timeAsDouble);
    public bool IsRoundCurrent(int roundId) => isActiveAndEnabled && clock.IsRoundCurrent(roundId);

    private void Start()
    {
        // Bounded one-time work happens in Ready, not on the first scored impact.
        TomatoSplatterEffect.Prepare(splatterTemplate);
    }

    public void PauseRound()
    {
        if (!isActiveAndEnabled || !clock.TryPause(Time.timeAsDouble))
            return;
        previousTimeScale = Time.timeScale;
        ownsPause = true;
        Time.timeScale = 0f;
    }

    public void ResumeRound()
    {
        if (isActiveAndEnabled && clock.TryResume(Time.timeAsDouble))
            RestoreTimeScale();
    }

    private void RestoreTimeScale()
    {
        if (!ownsPause)
            return;
        Time.timeScale = previousTimeScale;
        ownsPause = false;
    }

    private void OnDisable() => RestoreTimeScale();
    private void OnApplicationPause(bool paused) { if (paused) PauseRound(); }

    private void Update()
    {
        if (clock.FinishIfExpired(Time.timeAsDouble))
        {
            FinalScore = gameScore != null ? gameScore.CurrentScore : 0;
            if (gameScore != null)
                gameScore.ResetCombo();
        }
    }

    [ContextMenu("Start Round / Retry")]
    public void StartRound()
    {
        if (!isActiveAndEnabled || gameScore == null ||
            !clock.TryStart(Time.timeAsDouble, RoundDuration))
            return;

        FinalScore = 0;
        gameScore.ResetScore();
        TomatoSplatterEffect.Clear();
        RoundStarted?.Invoke(clock.RoundId);
    }
}
