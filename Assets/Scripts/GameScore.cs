using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameScore : MonoBehaviour
{
    [SerializeField, Min(0)] private int currentScore;
    [SerializeField] private GameSession session;
    [Header("Combo Rules")]
    [SerializeField, Min(0.1f)] private float comboWindow = 3f;
    [SerializeField, Min(1)] private int hitsPerMultiplier = 3;
    [SerializeField, Min(1)] private int maximumMultiplier = 3;
    [SerializeField] private ComboTracker combo = new ComboTracker();

    public int CurrentScore => currentScore;
    public int CurrentRoundId => session != null ? session.RoundId : 0;
    public bool CanAcceptHits => isActiveAndEnabled && (session == null || session.IsPlaying);
    public bool AcceptsRound(int roundId) => CanAcceptHits &&
        (session == null || session.AcceptsRound(roundId));
    public bool IsRoundCurrent(int roundId) => isActiveAndEnabled &&
        (session == null || session.IsRoundCurrent(roundId));
    public int CurrentStreak => combo.Streak;
    public int CurrentMultiplier => combo.Multiplier;
    public event Action<int> ScoreChanged;
    public event Action<int, int> ComboChanged;
    public event Action<int, int, Vector3> HitScored;

    private void Awake()
    {
        ResetScore();
    }

    private void Update()
    {
        if (combo.Expire(Time.timeAsDouble, comboWindow))
            ComboChanged?.Invoke(combo.Streak, combo.Multiplier);
    }

    public void RegisterTargetHit(int basePoints, Vector3 hitPosition = default)
    {
        if (!CanAcceptHits || basePoints <= 0)
            return;

        int multiplier = combo.RegisterHit(Time.timeAsDouble, comboWindow,
            hitsPerMultiplier, maximumMultiplier);
        int awardedPoints = basePoints * multiplier;
        AddPoints(awardedPoints);
        ComboChanged?.Invoke(combo.Streak, combo.Multiplier);
        HitScored?.Invoke(awardedPoints, multiplier, hitPosition);
    }

    public void AddPoints(int points)
    {
        if (!CanAcceptHits || points <= 0)
            return;

        currentScore += points;
        ScoreChanged?.Invoke(currentScore);
#if UNITY_EDITOR
        Debug.Log($"Score: {currentScore} (+{points}); streak={combo.Streak}, multiplier=x{combo.Multiplier}", this);
#endif
    }

    [ContextMenu("Reset Score")]
    public void ResetScore()
    {
        currentScore = 0;
        combo.Reset();
        ScoreChanged?.Invoke(currentScore);
        ComboChanged?.Invoke(combo.Streak, combo.Multiplier);
    }

    [ContextMenu("Reset Combo")]
    public void ResetCombo()
    {
        if (combo.Reset())
            ComboChanged?.Invoke(combo.Streak, combo.Multiplier);
    }
}
