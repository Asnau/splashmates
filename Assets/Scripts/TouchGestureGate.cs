// One throw attempt per gesture. Extra fingers and held contacts cannot repeat.
internal sealed class TouchGestureGate
{
    private bool active;
    public bool TryBegin(int touchCount, bool firstContactBegan)
    {
        if (touchCount <= 0) { active = false; return false; }
        if (active) return false;
        active = true;
        return firstContactBegan;
    }
    public void Reset() => active = false;
}
