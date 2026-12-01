using System;

// Deterministic traversal policy; later movement states can supply different speeds/directions.
internal sealed class HorizontalTargetMotion
{
    public float Position { get; private set; }
    public int Direction { get; private set; } = 1;
    public int RoundId { get; private set; } = -1;
    public void SetDirection(int direction) => Direction = direction < 0 ? -1 : 1;

    public void Reset(int roundId, float start, float minimum, float maximum)
    {
        RoundId = roundId;
        Position = Clamp(start, minimum, maximum);
        Direction = 1;
    }

    public float Tick(int roundId, bool playing, bool movementEnabled, float deltaTime,
        float speed, float minimum, float maximum, float start)
    {
        if (RoundId != roundId)
        {
            Reset(roundId, start, minimum, maximum);
            return Position;
        }
        if (!playing || !movementEnabled || deltaTime <= 0f || speed <= 0f) return Position;
        double span = Math.Max(0, (double)maximum - minimum);
        if (span <= 0.00001) { Position = minimum; return Position; }
        double offset = Clamp(Position, minimum, maximum) - minimum;
        double phase = Direction > 0 ? offset : 2 * span - offset;
        phase = (phase + (double)speed * deltaTime) % (2 * span);
        Position = (float)(phase <= span ? minimum + phase : maximum - (phase - span));
        Direction = phase < span ? 1 : -1;
        return Position;
    }

    private static float Clamp(float value, float minimum, float maximum) =>
        Math.Max(minimum, Math.Min(Math.Max(minimum, maximum), value));
}
