using System;

public enum GameRoundState { Ready, Playing, Results, Paused }

// Explicit timestamps make deadlines and retry isolation independently testable.
internal sealed class GameRoundClock
{
    private double endsAt;
    private double pausedRemaining;
    public GameRoundState State { get; private set; } = GameRoundState.Ready;
    public int RoundId { get; private set; }

    public bool TryStart(double now, float duration)
    {
        if (State == GameRoundState.Playing || State == GameRoundState.Paused)
            return false;
        RoundId++;
        endsAt = now + Math.Max(1f, duration);
        State = GameRoundState.Playing;
        return true;
    }

    public bool IsPlaying(double now) => State == GameRoundState.Playing && now < endsAt;
    public bool IsRoundCurrent(int roundId) => RoundId == roundId &&
        (State == GameRoundState.Playing || State == GameRoundState.Paused);
    public bool AcceptsRound(int roundId, double now) => RoundId == roundId && IsPlaying(now);
    public double Remaining(double now) => State == GameRoundState.Paused ? pausedRemaining :
        State == GameRoundState.Playing ? Math.Max(0.0, endsAt - now) : 0.0;

    public bool TryPause(double now)
    {
        if (!IsPlaying(now))
            return false;
        pausedRemaining = endsAt - now;
        State = GameRoundState.Paused;
        return true;
    }

    public bool TryResume(double now)
    {
        if (State != GameRoundState.Paused)
            return false;
        endsAt = now + pausedRemaining;
        State = GameRoundState.Playing;
        return true;
    }

    public bool FinishIfExpired(double now)
    {
        if (State != GameRoundState.Playing || now < endsAt)
            return false;
        State = GameRoundState.Results;
        return true;
    }
}
