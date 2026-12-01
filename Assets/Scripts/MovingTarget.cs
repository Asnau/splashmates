using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
public sealed class MovingTarget : MonoBehaviour
{
    [SerializeField] private GameSession session;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private BoxCollider leftWall;
    [SerializeField] private BoxCollider rightWall;
    [SerializeField] private bool movementEnabled = true;
    [SerializeField, Min(0f)] private float travelDistance = 3f;
    [SerializeField, Min(0f)] private float speed = 1.5f;
    [SerializeField, Min(0f)] private float edgePadding = 0.15f;
    [SerializeField, Range(0f, 0.2f)] private float viewportPadding = 0.04f;
    [SerializeField] private bool dynamicMovementEnabled = true;
    [SerializeField] private TargetMovementTuning dynamicMovement = new TargetMovementTuning();
    [Header("Grounded avatar arena")]
    [SerializeField] private ArenaMovementTuning arenaMovement = new ArenaMovementTuning();
    private BoxCollider arenaFloor;
    private bool groundedArena;
    private readonly ArenaTargetMotion arena = new ArenaTargetMotion();
    private float bottomExtent, topExtent, radius;
    private Vector2 arenaMinimum, arenaMaximum;
    private readonly RaycastHit[] obstacleHits = new RaycastHit[8];
    public Vector3 PlanarVelocity { get; private set; }
    public bool UsesArena => groundedArena;

    private Rigidbody body;
    private Vector3 startPosition;
    private float leftExtent, rightExtent, frontZ, minimum, maximum;
    private bool validLimits;
    private Transform splatterParent;
    private readonly HorizontalTargetMotion motion = new HorizontalTargetMotion();
    private readonly ArcadeTargetMotion arcade = new ArcadeTargetMotion();
    public TargetMovementState MovementState => dynamicMovementEnabled ? arcade.State : TargetMovementState.Traverse;
    public int DodgeDirection => arcade.DodgeDirection;
    public int TravelDirection => dynamicMovementEnabled ? arcade.Direction : motion.Direction;
    public int Difficulty => dynamicMovementEnabled ? arcade.Difficulty : 0;
    public Vector3 StartingPosition => startPosition;
    public float CueHeight { get; private set; }
    public bool IsMoving => movementEnabled;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        startPosition = body.position;
        Bounds bounds = new Bounds(startPosition, Vector3.zero);
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        foreach (Collider collider in GetComponentsInChildren<Collider>()) bounds.Encapsulate(collider.bounds);
        leftExtent = startPosition.x - bounds.min.x;
        rightExtent = bounds.max.x - startPosition.x;
        frontZ = bounds.min.z;
        CueHeight = bounds.max.y - startPosition.y + 0.25f;
        bottomExtent = startPosition.y - bounds.min.y; topExtent = bounds.max.y - startPosition.y;
        radius = Mathf.Max(arenaMovement.footprintRadius, Mathf.Max(bounds.extents.x, bounds.extents.z));
        RefreshLimits();
        motion.Reset(session != null ? session.RoundId : 0, startPosition.x, minimum, maximum);
        arcade.Reset(session != null ? session.RoundId : 0, startPosition.x, minimum, maximum, dynamicMovement);
        arena.Reset(session != null ? session.RoundId : 0, dynamicMovement.seed, new Vector2(startPosition.x, startPosition.z));
        if (!body.isKinematic || body.useGravity)
            Debug.LogWarning("MovingTarget requires a kinematic Rigidbody with Use Gravity off. Movement is suspended until configured.", this);
    }

    private void OnEnable()
    {
        if (session == null) return;
        session.RoundStarted += ResetForRound;
        if (body != null && motion.RoundId != session.RoundId) ResetForRound(session.RoundId);
    }

    private void OnDisable()
    {
        if (session != null) session.RoundStarted -= ResetForRound;
    }

    private void ResetForRound(int roundId)
    {
        RefreshLimits();
        motion.Reset(roundId, startPosition.x, minimum, maximum);
        arcade.Reset(roundId, startPosition.x, minimum, maximum, dynamicMovement);
        arena.Reset(roundId, dynamicMovement.seed, new Vector2(startPosition.x, startPosition.z));
        PlanarVelocity = Vector3.zero;
        Vector3 reset = startPosition;
        reset.x = motion.Position;
        // A round reset is a teleport, not traversal. Keep immediate pointer raycasts in sync too.
        body.position = reset;
        transform.position = reset;
        Physics.SyncTransforms();
    }

    private void FixedUpdate()
    {
        if (session == null || !body.isKinematic || body.useGravity) return;
        if (motion.RoundId != session.RoundId) ResetForRound(session.RoundId);
        if (!session.IsPlaying || !movementEnabled) return;
        if (groundedArena) { MoveInArena(); return; }
        RefreshLimits();
        if (!validLimits) return;
        float x = dynamicMovementEnabled
            ? arcade.Tick(session.RoundId, session.IsPlaying, movementEnabled, Time.fixedDeltaTime,
                Mathf.Max(0f, speed), minimum, maximum, startPosition.x,
                session.RoundDuration - session.RemainingSeconds, dynamicMovement)
            : motion.Tick(session.RoundId, session.IsPlaying, movementEnabled, Time.fixedDeltaTime,
                Mathf.Max(0f, speed), minimum, maximum, startPosition.x);
        PlanarVelocity = new Vector3((x-body.position.x)/Time.fixedDeltaTime, 0, 0);
        body.MovePosition(new Vector3(x, startPosition.y, startPosition.z));
    }

    private void MoveInArena()
    {
        PlanarVelocity = Vector3.zero;
        if (!RefreshArenaLimits()) return;
        float dt = Time.fixedDeltaTime;
        arcade.AlignTraversal(body.position.x, arenaMinimum.x, arenaMaximum.x);
        float x = arcade.Tick(session.RoundId, true, true, dt, speed, arenaMinimum.x, arenaMaximum.x,
            startPosition.x, session.RoundDuration-session.RemainingSeconds, dynamicMovement, true);
        arena.Synchronize(new Vector2(body.position.x, body.position.z));
        Vector3 desired = body.position;
        if (MovementState == TargetMovementState.Traverse)
        {
            float multiplier = Difficulty == 2 ? dynamicMovement.hardSpeedMultiplier : Difficulty == 1 ? dynamicMovement.mediumSpeedMultiplier : 1;
            Vector2 point = arena.Tick(true, dt, Mathf.Min(3, speed*multiplier), arenaMinimum, arenaMaximum, TravelDirection, Difficulty, arenaMovement);
            desired.x = point.x; desired.z = point.y;
        }
        else if (MovementState == TargetMovementState.Dodge) desired.x = x;
        float cap = Mathf.Min(3, Mathf.Max(.1f, dynamicMovement.maximumSpeed));
        desired = Vector3.MoveTowards(body.position, desired, cap*dt);
        if (!arenaFloor.Raycast(new Ray(new Vector3(desired.x, arenaFloor.bounds.max.y+1, desired.z), Vector3.down), out RaycastHit ground, 2))
        { arena.Replan(); return; }
        desired.y = ground.point.y + startPosition.y-arenaFloor.bounds.max.y;
        Vector3 delta = desired-body.position;
        if (!FitsCamera(desired) || IsBlocked(delta))
        { arena.Replan(); return; }
        PlanarVelocity = delta/dt; body.MovePosition(desired);
    }
    private bool IsBlocked(Vector3 delta)
    {
        if(delta.sqrMagnitude<.000001f) return false;
        Vector3 low=body.position+Vector3.up*(-bottomExtent+radius);
        Vector3 high=body.position+Vector3.up*(topExtent-radius);
        int count=Physics.CapsuleCastNonAlloc(low,high,radius,delta.normalized,obstacleHits,delta.magnitude+.02f,~(1<<2),QueryTriggerInteraction.Ignore);
        if(count==obstacleHits.Length) return true;
        for(int i=0;i<count;i++)
        {
            Collider collider=obstacleHits[i].collider;
            if(collider.attachedRigidbody==body) continue;
            // Incoming tomatoes remain physics hits; they never become path-planning obstacles.
            if(collider.attachedRigidbody!=null && collider.attachedRigidbody.TryGetComponent<TomatoImpact>(out _)) continue;
            return true;
        }
        return false;
    }

    private bool RefreshArenaLimits()
    {
        if (arenaFloor == null || playerCamera == null || Screen.width <= 0 || Screen.height <= 0) return false;
        Bounds floorBounds = arenaFloor.bounds;
        float near = Mathf.Max(arenaMovement.nearestDepth, playerCamera.transform.position.z+2.5f, floorBounds.min.z+radius+edgePadding);
        float far = Mathf.Min(Mathf.Max(near, arenaMovement.farthestDepth), floorBounds.max.z-radius-edgePadding);
        float left = Mathf.Max(startPosition.x-arenaMovement.halfWidth, floorBounds.min.x+radius+edgePadding);
        float right = Mathf.Min(startPosition.x+arenaMovement.halfWidth, floorBounds.max.x-radius-edgePadding);
        Rect safe = Screen.safeArea;
        Plane plane = new Plane(Vector3.forward, new Vector3(0, 0, near-radius));
        Ray l = playerCamera.ViewportPointToRay(new Vector3(safe.xMin/Screen.width+viewportPadding, .5f, 0));
        Ray r = playerCamera.ViewportPointToRay(new Vector3(safe.xMax/Screen.width-viewportPadding, .5f, 0));
        if (!plane.Raycast(l, out float ld) || !plane.Raycast(r, out float rd)) return false;
        left = Mathf.Max(left, l.GetPoint(ld).x+radius+edgePadding);
        right = Mathf.Min(right, r.GetPoint(rd).x-radius-edgePadding);
        if (leftWall != null) left = Mathf.Max(left, leftWall.bounds.max.x+radius+edgePadding);
        if (rightWall != null) right = Mathf.Min(right, rightWall.bounds.min.x-radius-edgePadding);
        arenaMinimum = new Vector2(left, near); arenaMaximum = new Vector2(right, far);
        return left <= right && near <= far;
    }
    private bool FitsCamera(Vector3 position)
    {
        Rect safe = Screen.safeArea;
        float left = safe.xMin/Screen.width+viewportPadding, right = safe.xMax/Screen.width-viewportPadding;
        float bottom = safe.yMin/Screen.height+.04f, top = safe.yMax/Screen.height-.12f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = position + new Vector3((i&1)==0 ? -radius : radius, (i&2)==0 ? -bottomExtent : topExtent, (i&4)==0 ? -radius : radius);
            Vector3 viewport = playerCamera.WorldToViewportPoint(corner);
            if (viewport.z <= playerCamera.nearClipPlane || viewport.x < left || viewport.x > right || viewport.y < bottom || viewport.y > top) return false;
        }
        return true;
    }

    private void RefreshLimits()
    {
        minimum = startPosition.x - Mathf.Max(0f, travelDistance);
        maximum = startPosition.x + Mathf.Max(0f, travelDistance);
        if (leftWall != null) minimum = Mathf.Max(minimum, leftWall.bounds.max.x + leftExtent + edgePadding);
        if (rightWall != null) maximum = Mathf.Min(maximum, rightWall.bounds.min.x - rightExtent - edgePadding);
        validLimits = playerCamera != null && Screen.width > 0 && Screen.height > 0;
        if (validLimits)
        {
            Rect safe = Screen.safeArea;
            float left = safe.xMin / Screen.width + viewportPadding;
            float right = safe.xMax / Screen.width - viewportPadding;
            Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, frontZ));
            Ray leftRay = playerCamera.ViewportPointToRay(new Vector3(left, 0.5f, 0f));
            Ray rightRay = playerCamera.ViewportPointToRay(new Vector3(right, 0.5f, 0f));
            bool hasLeft = plane.Raycast(leftRay, out float leftDistance);
            bool hasRight = plane.Raycast(rightRay, out float rightDistance);
            validLimits = left < right && hasLeft && hasRight;
            if (validLimits)
            {
                minimum = Mathf.Max(minimum, leftRay.GetPoint(leftDistance).x + leftExtent + edgePadding);
                maximum = Mathf.Min(maximum, rightRay.GetPoint(rightDistance).x - rightExtent - edgePadding);
            }
        }
        validLimits &= minimum <= maximum;
        if (!validLimits) minimum = maximum = startPosition.x; // Stationary fallback if the whole frame cannot fit.
    }

    internal Transform GetSplatterParent()
    {
        if (splatterParent == null)
        {
            splatterParent = new GameObject("AttachedSplatters").transform;
            splatterParent.SetParent(transform, false);
        }
        return splatterParent;
    }

    internal void AttachSplatter(Transform splatter) => splatter.SetParent(GetSplatterParent(), true);

    public void SetMovementEnabled(bool value) { movementEnabled = value; if (!value) PlanarVelocity = Vector3.zero; }
    public void ConfigureArena(BoxCollider floor, bool enabled) { arenaFloor = floor; groundedArena = enabled && floor != null; }
    public void NotifyHit()
    {
        if (session != null && session.IsPlaying && movementEnabled && dynamicMovementEnabled) arcade.ReactToHit(dynamicMovement);
    }

    // Called while an optional avatar prefab is inactive, before its Awake/OnEnable.
    public void ConfigureFrom(MovingTarget source, GameSession gameSession)
    {
        session = gameSession; playerCamera = source.playerCamera;
        leftWall = source.leftWall; rightWall = source.rightWall;
        travelDistance = source.travelDistance; speed = source.speed;
        edgePadding = source.edgePadding; viewportPadding = source.viewportPadding;
        dynamicMovementEnabled = source.dynamicMovementEnabled; dynamicMovement = source.dynamicMovement;
        movementEnabled = true;
    }

    internal void ToVisualContact(ref Vector3 point, ref Vector3 normal)
    {
        Rigidbody targetBody = body != null ? body : GetComponent<Rigidbody>();
        point = SplatterAttachmentPose.ToVisualPoint(point, targetBody.position, targetBody.rotation,
            transform.position, transform.rotation);
        normal = SplatterAttachmentPose.ToVisualDirection(normal, targetBody.rotation, transform.rotation);
    }

    private void OnDestroy()
    {
        if (splatterParent == null) return;
        if (Application.isPlaying) Destroy(splatterParent.gameObject);
        else DestroyImmediate(splatterParent.gameObject);
    }
}
