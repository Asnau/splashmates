using System;

public enum TargetMovementState { Traverse, TelegraphDodge, Dodge, Recover, HitReact }

[Serializable]
public sealed class TargetMovementTuning
{
    public int seed = 1337;
    public float directionIntervalMin = 2f, directionIntervalMax = 4f;
    public float dodgeIntervalMin = 4f, dodgeIntervalMax = 7f;
    public float telegraphDuration = 0.25f, dodgeDistance = 0.7f, dodgeDuration = 0.35f;
    public float recoveryDuration = 0.35f, dodgeCooldown = 3f;
    public float hitReactDuration = 0.14f, hitReactCooldown = 0.8f;
    public float mediumStartsAt = 15f, hardStartsAt = 30f;
    public float mediumSpeedMultiplier = 1.35f, hardSpeedMultiplier = 1.7f, maximumSpeed = 3f;
}

// No projectile input: dodges follow a schedule, never react to a throw or change score eligibility.
internal sealed class ArcadeTargetMotion
{
    private readonly HorizontalTargetMotion traverse = new HorizontalTargetMotion();
    private uint random;
    private float directionTimer, dodgeTimer, stateTimer, cooldown, reactionCooldown;
    private float dodgeStart, dodgeEnd, dodgeElapsed, dodgeTime;
    public TargetMovementState State { get; private set; }
    public float Position => traverse.Position;
    public int Direction => traverse.Direction;
    public int DodgeDirection { get; private set; }
    public int RoundId => traverse.RoundId;
    public int Difficulty { get; private set; }
    public float ActiveSeconds { get; private set; }

    public void Reset(int roundId, float start, float minimum, float maximum, TargetMovementTuning tuning)
    {
        traverse.Reset(roundId, start, minimum, maximum);
        random = unchecked((uint)tuning.seed ^ ((uint)roundId * 747796405u));
        if (random == 0) random = 1;
        State = TargetMovementState.Traverse;
        ActiveSeconds = 0; Difficulty = 0; DodgeDirection = 0;
        cooldown = reactionCooldown = stateTimer = dodgeElapsed = 0;
        directionTimer = Interval(tuning.directionIntervalMin, tuning.directionIntervalMax, 2f);
        dodgeTimer = Interval(tuning.dodgeIntervalMin, tuning.dodgeIntervalMax, 4f);
    }

    public float Tick(int roundId, bool playing, bool enabled, float deltaTime, float baseSpeed,
        float minimum, float maximum, float start, float elapsedRound, TargetMovementTuning tuning, bool arenaDifficulty = false)
    {
        if (RoundId != roundId) { Reset(roundId, start, minimum, maximum, tuning); return Position; }
        if (!playing || !enabled || deltaTime <= 0f) return Position;
        Difficulty = Stage(elapsedRound, tuning);
        // FixedUpdate normally supplies 0.02 s; subdividing also preserves tells/bounds for larger test steps.
        float remaining = deltaTime;
        while (remaining > 0f)
        {
            float step = Math.Min(remaining, 0.02f);
            Step(step, baseSpeed, minimum, maximum, tuning, arenaDifficulty);
            remaining -= step;
        }
        return Position;
    }

    public bool ReactToHit(TargetMovementTuning tuning)
    {
        if (State != TargetMovementState.Traverse || reactionCooldown > 0f) return false;
        State = TargetMovementState.HitReact;
        stateTimer = Math.Max(0.05f, tuning.hitReactDuration);
        reactionCooldown = Math.Max(0.5f, tuning.hitReactCooldown);
        return true;
    }

    public static int Stage(float elapsed, TargetMovementTuning tuning) =>
        elapsed >= Math.Max(tuning.mediumStartsAt + 1f, tuning.hardStartsAt) ? 2 :
        elapsed >= Math.Max(1f, tuning.mediumStartsAt) ? 1 : 0;

    public void AlignTraversal(float position, float minimum, float maximum)
    {
        if (State != TargetMovementState.Traverse) return;
        int direction = Direction; traverse.Reset(RoundId, position, minimum, maximum); traverse.SetDirection(direction);
    }

    private void Step(float dt, float baseSpeed, float minimum, float maximum, TargetMovementTuning tuning, bool arenaDifficulty)
    {
        ActiveSeconds += dt;
        cooldown = Math.Max(0f, cooldown - dt);
        reactionCooldown = Math.Max(0f, reactionCooldown - dt);
        directionTimer -= dt; dodgeTimer -= dt;
        float cap = Math.Max(0.1f, Math.Min(3f, tuning.maximumSpeed));
        float cadence = arenaDifficulty ? (Difficulty == 2 ? .8f : Difficulty == 1 ? .9f : 1f) : 1f;
        switch (State)
        {
            case TargetMovementState.Traverse:
                if (dodgeTimer <= 0f && cooldown <= 0f)
                {
                    float left = Position - minimum, right = maximum - Position;
                    int desired = Next() < 0.5f ? -1 : 1;
                    if ((desired < 0 ? left : right) < 0.2f) desired = -desired;
                    float distance = Math.Min(Math.Max(0f, tuning.dodgeDistance) * (arenaDifficulty ? 1f + .05f * Difficulty : 1f), desired < 0 ? left : right);
                    if (distance >= 0.2f)
                    {
                        DodgeDirection = desired;
                        dodgeStart = Position; dodgeEnd = Position + desired * distance;
                        dodgeTime = Math.Max(Math.Max(0.1f, tuning.dodgeDuration), distance / cap);
                        dodgeElapsed = 0f;
                        State = TargetMovementState.TelegraphDodge;
                        stateTimer = Math.Max(0.2f, tuning.telegraphDuration);
                        return;
                    }
                    dodgeTimer = Interval(tuning.dodgeIntervalMin, tuning.dodgeIntervalMax, 4f);
                }
                if (directionTimer <= 0f)
                {
                    traverse.SetDirection(-Direction);
                    directionTimer = Interval(tuning.directionIntervalMin, tuning.directionIntervalMax, 2f) * cadence;
                }
                float multiplier = Difficulty == 2 ? tuning.hardSpeedMultiplier : Difficulty == 1 ? tuning.mediumSpeedMultiplier : 1f;
                traverse.Tick(RoundId, true, true, dt, Math.Min(cap, Math.Max(0f, baseSpeed * multiplier)), minimum, maximum, Position);
                break;
            case TargetMovementState.TelegraphDodge:
                stateTimer -= dt;
                if (stateTimer <= 0.00001f) State = TargetMovementState.Dodge;
                break;
            case TargetMovementState.Dodge:
                dodgeElapsed = Math.Min(dodgeTime, dodgeElapsed + dt);
                // Constant speed keeps every sidestep at or below the configured speed cap.
                float x = dodgeStart + (dodgeEnd - dodgeStart) * (dodgeElapsed / dodgeTime);
                traverse.Reset(RoundId, x, minimum, maximum); traverse.SetDirection(DodgeDirection);
                if (dodgeElapsed >= dodgeTime - 0.00001f)
                {
                    State = TargetMovementState.Recover;
                    stateTimer = Math.Max(0.1f, tuning.recoveryDuration);
                    cooldown = Math.Max(3f, tuning.dodgeCooldown);
                    dodgeTimer = Interval(tuning.dodgeIntervalMin, tuning.dodgeIntervalMax, 4f) * cadence;
                    directionTimer = Interval(tuning.directionIntervalMin, tuning.directionIntervalMax, 2f) * cadence;
                }
                break;
            default:
                stateTimer -= dt;
                if (stateTimer <= 0.00001f) State = TargetMovementState.Traverse;
                break;
        }
    }

    private float Interval(float minimum, float maximum, float floor)
    {
        float low = Math.Max(floor, minimum), high = Math.Max(low, maximum);
        return low + (high - low) * Next();
    }
    private float Next()
    {
        random ^= random << 13; random ^= random >> 17; random ^= random << 5;
        return (random & 0xFFFFFFu) / 16777216f;
    }
}
