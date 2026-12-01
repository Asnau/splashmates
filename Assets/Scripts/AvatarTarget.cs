using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(MovingTarget))]
public sealed class AvatarTarget : MonoBehaviour
{
    public const float PreparedHeight = 2.4f;
    [SerializeField] private Animator visualAnimator;
    [SerializeField] private Material particleTemplate;
    private GameSession session;
    private GameSettings settings;
    private MovingTarget movement;
    private ParticleSystem burst;
    private Material burstMaterial;
    private Mesh dropletMesh;
    private int previousState = int.MinValue;
    private Quaternion frontFacing;
    [SerializeField, HideInInspector] private Transform chest, leftArm, rightArm, leftForearm, rightForearm, leftHand, rightHand;
    [SerializeField, HideInInspector] private Transform hips, head;
    [SerializeField, HideInInspector] private Transform leftFoot, rightFoot;
    [SerializeField, HideInInspector] private Transform leftUpperLeg, leftLowerLeg, rightUpperLeg, rightLowerLeg;
    [Header("Grounded Crouch")]
    [SerializeField, Range(.05f, .3f)] private float crouchDepth = .22f;
    [SerializeField, Range(.1f, .3f)] private float crouchBlendSeconds = .2f;
    private float crouchWeight;
    private Transform[] legPoseBones;
    private Vector3[] legPositions;
    private Quaternion[] legRotations;
    private bool legPoseApplied;
    private Vector3 standingLeftFoot, standingRightFoot;
    private Quaternion standingLeftRotation, standingRightRotation;
    private float stridePhase, gaitWeight;
    private bool standingFeetReady;
    [SerializeField, HideInInspector] private SphereCollider headCollider;
    [SerializeField, HideInInspector] private CapsuleCollider bodyCollider, legsCollider;
    private Vector3 cachedHead, cachedBody, cachedLegs;
    private float cachedBodyHeight, cachedLegsHeight;
    private bool hitPoseCached;
    public bool HitPoseReferencesReady => hips != null && chest != null && head != null && leftFoot != null &&
        rightFoot != null && headCollider != null && bodyCollider != null && legsCollider != null;
    public bool PoseReferencesReady => chest != null && hips != null && head != null && leftArm != null && rightArm != null &&
        leftForearm != null && rightForearm != null && leftHand != null && rightHand != null;
    private static readonly int MotionStateId = Animator.StringToHash("MotionState");
    private static readonly int DirectionId = Animator.StringToHash("DodgeDirection");
    private static readonly int MirrorId = Animator.StringToHash("MirrorDodge");
    public Animator VisualAnimator => visualAnimator;

    public void Configure(GameSession gameSession, GameScore score, GameSettings preferences)
    {
        session = gameSession; settings = preferences;
        foreach (AvatarHitRegion region in GetComponentsInChildren<AvatarHitRegion>(true)) region.Configure(this, score);
    }

    private void Awake()
    {
        movement = GetComponent<MovingTarget>();
        if (visualAnimator != null)
        {
            visualAnimator.applyRootMotion = false;
            frontFacing = visualAnimator.transform.localRotation;
        }
        CreateBurst();
    }
    private void OnEnable()
    {
        if (session != null) session.RoundStarted += ResetForRound;
        ResetForRound(session != null ? session.RoundId : 0);
    }
    private void OnDisable()
    {
        RestoreLegPose();
        if (session != null) session.RoundStarted -= ResetForRound;
        if (burst != null) burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (visualAnimator != null) visualAnimator.speed = 0f;
    }
    private void ResetForRound(int roundId)
    {
        RestoreLegPose(); crouchWeight = gaitWeight = stridePhase = 0;
        previousState = int.MinValue;
        if (burst != null) burst.Clear();
        if (visualAnimator != null && visualAnimator.runtimeAnimatorController != null)
        {
            visualAnimator.SetInteger(MotionStateId, -1);
            visualAnimator.Play("Idle", 0, 0f);
            visualAnimator.Update(0f);
            visualAnimator.transform.localRotation = frontFacing;
            ApplyArmPose(TargetMovementState.Recover, 0f, true);
            if (leftFoot != null && rightFoot != null)
            {
                standingLeftFoot = transform.InverseTransformPoint(leftFoot.position);
                standingRightFoot = transform.InverseTransformPoint(rightFoot.position);
                standingLeftRotation = Quaternion.Inverse(transform.rotation)*leftFoot.rotation;
                standingRightRotation = Quaternion.Inverse(transform.rotation)*rightFoot.rotation;
                standingFeetReady = true;
            }
            CacheHitPose(); ApplyHitPose();
        }
    }
    private void Update()
    {
        if (visualAnimator == null || session == null) return;
        if (session.State == GameRoundState.Paused) { visualAnimator.speed = 0f; return; }
        bool playing = session.IsPlaying;
        if (playing) RestoreLegPose(); // Restore inputs before Animator evaluation; never accumulate offsets.
        int state = playing && movement.IsMoving ? (int)movement.MovementState : -1;
        if (settings != null && settings.ReducedMotion && state == (int)TargetMovementState.HitReact) state = -1;
        visualAnimator.speed = playing ? (state == (int)TargetMovementState.Traverse
            ? Mathf.Clamp(movement.PlanarVelocity.magnitude/1.5f, .25f, 2f) : 1f) : 0f;
        if (state != previousState)
        {
            if (!playing && burst != null) burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            visualAnimator.SetInteger(MotionStateId, state);
            visualAnimator.SetFloat(DirectionId, movement.DodgeDirection);
            visualAnimator.SetBool(MirrorId, movement.DodgeDirection < 0);
            previousState = state;
        }
    }

    private void LateUpdate()
    {
        if (visualAnimator == null || session == null || !session.IsPlaying) return;
        // Walking faces its travel direction; tells/dodges/reactions face the player. Physics root stays fixed.
        float yaw = movement.IsMoving && movement.MovementState == TargetMovementState.Traverse
            ? (movement.PlanarVelocity.sqrMagnitude > .001f
                ? Mathf.Atan2(-movement.PlanarVelocity.x, -movement.PlanarVelocity.z)*Mathf.Rad2Deg : 0f) : 0f;
        Quaternion facing = Quaternion.AngleAxis(yaw, Vector3.up) * frontFacing;
        visualAnimator.transform.localRotation = Quaternion.RotateTowards(visualAnimator.transform.localRotation, facing, 540f * Time.deltaTime);
        ApplyArmPose(movement.IsMoving ? movement.MovementState : TargetMovementState.Recover, Time.time,
            settings != null && settings.ReducedMotion);
        bool duck = movement.IsMoving && (movement.MovementState == TargetMovementState.TelegraphDodge || movement.MovementState == TargetMovementState.Dodge);
        ApplyGaitPose(movement.IsMoving && movement.MovementState == TargetMovementState.Traverse ? movement.PlanarVelocity : Vector3.zero, Time.deltaTime);
        ApplyCrouchPose(duck ? 1f : 0f, Time.deltaTime);
        CacheHitPose();
    }

    internal void RestoreLegPose()
    {
        if (!legPoseApplied || legPoseBones == null) return;
        for (int i = 0; i < legPoseBones.Length; i++)
            legPoseBones[i].SetLocalPositionAndRotation(legPositions[i], legRotations[i]);
        legPoseApplied = false;
    }
    internal void ApplyCrouchPose(float desiredWeight, float deltaTime)
    {
        crouchWeight = Mathf.MoveTowards(crouchWeight, Mathf.Clamp01(desiredWeight),
            Mathf.Max(0, deltaTime) / Mathf.Max(.1f, crouchBlendSeconds));
        if (crouchWeight <= 0 || !RememberLegPose()) return;
        Vector3 leftAnchor = leftFoot.position, rightAnchor = rightFoot.position;
        Quaternion leftRotation = leftFoot.rotation, rightRotation = rightFoot.rotation;
        Vector3 forward = Vector3.ProjectOnPlane(visualAnimator.transform.forward, transform.up).normalized;
        float weight = Mathf.SmoothStep(0, 1, crouchWeight);
        hips.position += (-transform.up * crouchDepth - forward * .075f) * weight;
        SolveLeg(leftUpperLeg, leftLowerLeg, leftFoot, leftAnchor, forward); leftFoot.rotation = leftRotation;
        SolveLeg(rightUpperLeg, rightLowerLeg, rightFoot, rightAnchor, forward); rightFoot.rotation = rightRotation;
    }
    private bool RememberLegPose()
    {
        if (hips == null || leftUpperLeg == null || leftLowerLeg == null || leftFoot == null ||
            rightUpperLeg == null || rightLowerLeg == null || rightFoot == null) return false;
        if (legPoseApplied) return true;
        if (legPoseBones == null)
        {
            legPoseBones = new[] { hips, leftUpperLeg, leftLowerLeg, leftFoot, rightUpperLeg, rightLowerLeg, rightFoot };
            legPositions = new Vector3[7]; legRotations = new Quaternion[7];
        }
        for (int i = 0; i < legPoseBones.Length; i++)
        { legPositions[i] = legPoseBones[i].localPosition; legRotations[i] = legPoseBones[i].localRotation; }
        legPoseApplied = true;
        return true;
    }
    private void ApplyGaitPose(Vector3 velocity, float dt)
    {
        if (!standingFeetReady) return;
        float speed = velocity.magnitude;
        gaitWeight = Mathf.MoveTowards(gaitWeight, speed > .05f ? 1 : 0, dt/.15f);
        if (gaitWeight <= 0 || !RememberLegPose()) return;
        stridePhase = Mathf.Repeat(stridePhase + speed*dt, 1);
        Vector3 forward = Vector3.ProjectOnPlane(visualAnimator.transform.forward, transform.up).normalized;
        Quaternion turn = visualAnimator.transform.localRotation*Quaternion.Inverse(frontFacing);
        Vector3 left = StepTarget(standingLeftFoot, stridePhase, turn, forward);
        Vector3 right = StepTarget(standingRightFoot, Mathf.Repeat(stridePhase+.5f,1), turn, forward);
        left = Vector3.Lerp(leftFoot.position, left, gaitWeight); right = Vector3.Lerp(rightFoot.position, right, gaitWeight);
        Quaternion leftRotation = Quaternion.Slerp(leftFoot.rotation,transform.rotation*turn*standingLeftRotation,gaitWeight);
        Quaternion rightRotation = Quaternion.Slerp(rightFoot.rotation,transform.rotation*turn*standingRightRotation,gaitWeight);
        hips.position -= transform.up*(.06f*gaitWeight);
        KeepLegReachable(leftUpperLeg,leftLowerLeg,leftFoot,left);
        KeepLegReachable(rightUpperLeg,rightLowerLeg,rightFoot,right);
        SolveLeg(leftUpperLeg,leftLowerLeg,leftFoot,left,forward);leftFoot.rotation=leftRotation;
        SolveLeg(rightUpperLeg,rightLowerLeg,rightFoot,right,forward);rightFoot.rotation=rightRotation;
    }
    private Vector3 StepTarget(Vector3 rest, float phase, Quaternion turn, Vector3 forward)
    {
        float along, lift;
        if (phase < .6f) {along=.3f-phase;lift=0;}
        else {float swing=(phase-.6f)/.4f;along=-.3f+.6f*Mathf.SmoothStep(0,1,swing);lift=Mathf.Sin(swing*Mathf.PI)*(settings!=null && settings.ReducedMotion ? .06f : .1f);}
        return transform.TransformPoint(turn*rest)+forward*along+transform.up*lift;
    }
    private void KeepLegReachable(Transform upper, Transform lower, Transform foot, Vector3 target)
    {
        float length=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,foot.position)-.005f;
        Vector3 delta=upper.position-target;
        float horizontal=Vector3.ProjectOnPlane(delta,transform.up).sqrMagnitude;
        float vertical=Vector3.Dot(delta,transform.up);
        float available=Mathf.Sqrt(Mathf.Max(.01f,length*length-horizontal));
        if(vertical>available) hips.position-=transform.up*(vertical-available);
    }
    private static void SolveLeg(Transform upper, Transform lower, Transform foot, Vector3 target, Vector3 bend)
    {
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, foot.position);
        Vector3 delta = target - upper.position;
        if (a < .001f || b < .001f || delta.sqrMagnitude < .000001f) return;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b) + .001f, a+b-.001f);
        Vector3 axis = delta.normalized, pole = Vector3.ProjectOnPlane(bend, axis).normalized;
        float along = (a*a + distance*distance - b*b) / (2*distance);
        Vector3 knee = upper.position + axis*along + pole*Mathf.Sqrt(Mathf.Max(0, a*a-along*along));
        upper.rotation = Quaternion.FromToRotation(lower.position-upper.position, knee-upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(foot.position-lower.position, target-lower.position) * lower.rotation;
    }

    // Cache animation in target-local coordinates, then update the existing compound colliders before physics.
    // This avoids mixing an interpolated render root with Rigidbody.position and adds no rigidbodies or allocations.
    private void FixedUpdate()
    {
        if (session != null && session.IsPlaying) ApplyHitPose();
    }
    internal void CacheHitPose()
    {
        if (!HitPoseReferencesReady) return;
        cachedHead = transform.InverseTransformPoint(head.position);
        Vector3 hip = transform.InverseTransformPoint(hips.position);
        Vector3 torso = transform.InverseTransformPoint(chest.position);
        Vector3 feet = transform.InverseTransformPoint((leftFoot.position + rightFoot.position) * .5f);
        cachedBody = (hip + torso) * .5f;
        cachedLegs = (hip + feet) * .5f;
        cachedBodyHeight = Mathf.Max(bodyCollider.radius * 2, Mathf.Abs(torso.y - hip.y) + bodyCollider.radius * 2);
        cachedLegsHeight = Mathf.Max(legsCollider.radius * 2, Mathf.Abs(hip.y - feet.y) + .15f);
        hitPoseCached = true;
    }
    internal void ApplyHitPose()
    {
        if (!hitPoseCached || !HitPoseReferencesReady) return;
        headCollider.transform.localPosition = cachedHead;
        bodyCollider.transform.localPosition = cachedBody;
        legsCollider.transform.localPosition = cachedLegs;
        bodyCollider.height = cachedBodyHeight;
        legsCollider.height = cachedLegsHeight;
    }

    internal void ApplyArmPose(TargetMovementState state, float time, bool reduced)
    {
        if (visualAnimator == null || visualAnimator.avatar == null || !visualAnimator.avatar.isHuman) return;
        if (chest == null)
        {
            chest = visualAnimator.GetBoneTransform(HumanBodyBones.Chest) ?? visualAnimator.transform;
            hips = visualAnimator.GetBoneTransform(HumanBodyBones.Hips);
            head = visualAnimator.GetBoneTransform(HumanBodyBones.Head);
            leftArm = visualAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = visualAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftForearm = visualAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightForearm = visualAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftHand = visualAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = visualAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        }
        float guard = !reduced && (state == TargetMovementState.TelegraphDodge || state == TargetMovementState.Dodge) ? .5f :
            !reduced && state == TargetMovementState.HitReact ? .25f : 0f;
        float swing = !reduced && state == TargetMovementState.Traverse ? Mathf.Sin(time * 6f) * .18f : 0f;
        PoseArm(leftArm, leftForearm, leftHand, -1f, guard, swing);
        PoseArm(rightArm, rightForearm, rightHand, 1f, guard, -swing);
    }
    private void PoseArm(Transform upper, Transform lower, Transform hand, float side, float guard, float swing)
    {
        if (upper == null || lower == null || hand == null) return;
        // Imported bone axes are arbitrary: derive a torso basis from joint positions instead.
        Vector3 up = hips != null && head != null ? (head.position - hips.position).normalized : transform.up;
        Vector3 right = leftArm != null && rightArm != null ? (rightArm.position - leftArm.position).normalized : transform.right;
        PoseArmInBasis(upper, lower, hand, side, guard, swing, up, right);
    }
    internal static void PoseArmInBasis(Transform upper, Transform lower, Transform hand, float side, float guard, float swing, Vector3 up, Vector3 right)
    {
        if (upper == null || lower == null || hand == null) return;
        Vector3 forward = Vector3.Cross(right, up).normalized;
        Vector3 desired = -up * (1f - guard) + right * (side * .12f) + forward * (guard + swing);
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, desired) * upper.rotation;
        Vector3 forearm = -up * (1f - guard) + forward * (guard * 1.4f + .08f + swing);
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, forearm) * lower.rotation;
    }

    internal void PlayHit(Vector3 position, Vector3 normal)
    {
        if (session == null || !session.IsPlaying || burst == null) return;
        movement.ToVisualContact(ref position, ref normal);
        Vector3 local = transform.InverseTransformPoint(position);
        bool reduced = settings != null && settings.ReducedMotion;
        int count = reduced ? 2 : 8;
        burst.Play();
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            Vector3 velocity = reduced ? Vector3.zero : transform.InverseTransformDirection(normal * .5f +
                Vector3.up * .25f + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * .35f);
            var emit = new ParticleSystem.EmitParams { position = local, velocity = velocity,
                startLifetime = reduced ? .12f : .22f, startSize = reduced ? .035f : .055f };
            burst.Emit(emit, 1);
        }
    }

    private void CreateBurst()
    {
        if (particleTemplate == null) return;
        var effect = new GameObject("TomatoHitBurst"); effect.transform.SetParent(transform, false);
        burst = effect.AddComponent<ParticleSystem>();
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = burst.main; main.loop = false; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local; main.maxParticles = 32;
        main.startSpeed = 0f; main.startLifetime = .22f; main.startSize = .055f;
        var emission = burst.emission; emission.enabled = false;
        var shape = burst.shape; shape.enabled = false;
        var collision = burst.collision; collision.enabled = false;
        dropletMesh = new Mesh { name = "TomatoBurst_Octahedron" };
        dropletMesh.vertices = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        dropletMesh.triangles = new[] { 0,4,3, 0,3,5, 0,5,2, 0,2,4, 1,3,4, 1,5,3, 1,2,5, 1,4,2 };
        dropletMesh.RecalculateNormals(); dropletMesh.RecalculateBounds();
        burstMaterial = new Material(particleTemplate) { name = "TomatoAvatarBurst" };
        burstMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
        burstMaterial.SetColor("_BaseColor", new Color(.65f, .055f, .02f, .8f));
        ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh; renderer.mesh = dropletMesh;
        renderer.sharedMaterial = burstMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
    }
    private void OnDestroy()
    {
        if (Application.isPlaying)
        {
            if (burstMaterial != null) Destroy(burstMaterial);
            if (dropletMesh != null) Destroy(dropletMesh);
        }
        else
        {
            if (burstMaterial != null) DestroyImmediate(burstMaterial);
            if (dropletMesh != null) DestroyImmediate(dropletMesh);
        }
    }
}
