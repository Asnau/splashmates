# Phase 9.1 — moving PhotoStand implementation

> **Superseded current status:** The user subsequently confirmed this milestone works in PC Play Mode. [PHASE9_REMAINDER_HANDOFF.md](PHASE9_REMAINDER_HANDOFF.md) records the authorized batch that followed, successful isolated native checks, verified duplicate-collider disabling, dynamic movement and generic avatar integration. The text below preserves the original milestone handoff and its then-pending tests.

**Date:** 13 November 2026 (Asia/Calcutta).  
**Status:** Implemented and source/asset regression checks passed. Native Unity, Play Mode and Android verification are pending. Milestone 9.2 has not begun.

## What changed

The visible root-level PhotoStand now has an interpolated, gravity-free, kinematic Rigidbody and a MovingTarget controller. It traverses horizontally at 1.5 m/s, initially to the right, reverses at its limits, and moves only during an active round. The requested range is ±3 m around the saved center; room walls, the complete frame width, screen safe area and camera view can reduce it. The camera and target's saved position/scale are unchanged.

Every successful Start/Retry synchronously resets the movement phase, direction and position using a small GameSession round-start event. Pause and Results stop traversal. Disabling **Movement Enabled** gives a stationary fallback while retaining round reset and attachment. The deterministic traversal policy is separate from the Rigidbody driver so later movement states can extend it. Random direction changes, dodges, difficulty progression and avatars are not implemented.

### Splatter attachment decision

The audit proposed a following anchor under SplatterContainer. Inspection showed that the existing global cleanup already supports tracked splatters parented elsewhere. The simpler implementation uses **PhotoStand/AttachedSplatters**, created lazily at runtime. Marks inherit the same interpolated transform as the photo/frame, avoiding a separate LateUpdate follower and its potential one-frame mismatch. World/floor/wall marks stay under the stationary SplatterContainer.

Physics contacts are converted from the Rigidbody pose to the current visual pose before existing clipping/placement, preserving target-local hit geometry when interpolation differs from physics. This also avoids attaching the mark using an unrelated rendered world position. The direct parent is unscaled relative to the existing unit-scale PhotoStand root.

The single global queue still owns all marks and enforces **40 total**, across both hierarchy groups. Four pattern textures/materials remain shared. Container destruction removes tracked marks under the target too; target destruction removes its branch; each clipped mark retains its mesh cleanup. Primitive colliders are disabled immediately before deferred destruction, so decorative marks cannot become target hit surfaces.

**No jitter-free visual result is claimed yet.** The parenting strategy and pose math are implemented, but interpolation, collision-time placement and rendering must be checked in Play Mode.

### Duplicate photo collider

Both original MeshColliders remain enabled and unchanged. They have identical saved mesh/cooking settings, and score-once protection remains intact, but that is not proof of native collision/scoring equivalence after disabling one. Your requirement makes successful verification a prerequisite to disabling the duplicate. Unity licensing prevented that check, so no automatic or permanent disabling was added. See the optional comparison procedure below; the cleanup remains pending rather than being silently claimed complete.

## Files changed and why

| File | Purpose |
| --- | --- |
| `Assets/Scripts/MovingTarget.cs` + `.meta` | Rigidbody driver, camera/wall limits, stationary switch, round reset subscription, and target-local splatter parent. |
| `Assets/Scripts/HorizontalTargetMotion.cs` + `.meta` | Deterministic, reflected horizontal traversal with bounded motion, reset and pause gates; independently testable. |
| `Assets/Scripts/SplatterAttachmentPose.cs` + `.meta` | Map physics contact point/direction into an interpolated visual pose before clipping/attachment. |
| `Assets/Scripts/GameSession.cs` | Add `RoundStarted(int roundId)` after existing score/splatter reset. Existing clock, pause/time-scale ownership and score gates retained. |
| `Assets/Scripts/TomatoSplatterEffect.cs` | Select target-local attachment only for a collider on a MovingTarget Rigidbody; retain static attachment, global queue/cache/cleanup and appearance; disable decorative colliders immediately. |
| `Assets/Scripts/TomatoImpact.cs` | Editor diagnostic names the actual collider rather than the new compound Rigidbody root. Collision/scoring/audio processing unchanged. |
| `Assets/_Project/Scenes/GameScene.unity` | Add the controller and Rigidbody to root PhotoStand and wire existing session/camera/wall references. |
| `Assets/Editor/SplatProjectTools.cs` | Add saved moving-target configuration checks and native production-attachment/vertex-follow/static-wall checks for a future licensed validation run. |
| `Tests/GameplayChecks.cs`, `Tests/RunChecks.ps1` | Exercise production movement/pose helpers and serialized scene integration alongside existing checks. |
| `Docs/PHASE9_1_HANDOFF.md`, `DEVELOPMENT_PROGRESS.md`, `PROJECT_REVIEW.md`, `FINAL_HANDOFF.md` | Current status, exact verification procedure, and a warning that the old APK predates Phase 9.1. |

No packages, camera, Input System, audio assets/settings, scoring rules, projectile prefab, photo files, collider components or URP quality settings were changed.

## Actual verification

Command executed after the final C# changes:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/RunChecks.ps1
```

**Passed: 44,577 assertions.** This includes the existing 1,360 checks plus:

- 20,000 fixed-step traversals with bounded positions and continuous endpoint reversals.
- Exact endpoints, large-step reflection, collapsed bounds, zero timestep/speed, stationary fallback, pause/results gates, and 100 round resets.
- 500 attachment-pose cases covering interpolation translation/rotation, normals and complete stamp geometry. These are production math checks, not native Transform or rendering tests.
- Unique scene IDs, resolved local references, intended root placement, saved Rigidbody/controller references, and retained photo colliders/scoring/clipping.

All runtime scripts compiled for Editor and Android conditional branches. Editor tools, including new native checks, compiled against the installed Unity assemblies. Comparing the scene against the before snapshot found exactly **one changed existing YAML block** (the root PhotoStand's component list) and **two added blocks** (Rigidbody/controller). Camera, photo/collider/score, environment, audio and input blocks are identical to the snapshot.

### Checks not completed

During Milestone 9.0, both the normal batch Editor launch and the approved outside-sandbox retry failed with **“No valid Unity Editor license found”** / exit code 198. Logs: `Builds/Validation/Phase9Editor.log` and `Phase9Editor-Retry.log`. The operating-system launch wrapper returned success, but Unity's own log shows validation never ran. No further native success is inferred from that wrapper result.

The earlier **34 native checks and Android APK are from before Phase 9.1**. The new native attachment checks were added and compiled but have not executed. Native collisions/scoring with a moving compound target, visible smoothness, reset/interpolation behavior, scene-unload memory stability and physical Android gameplay remain unverified. No new APK was built for Phase 9.1.

## Inspector setup (already saved in GameScene)

Leave Play Mode before inspecting/editing the persistent setup. In the Hierarchy choose the **root-level PhotoStand containing PhotoSurface and the four Frame_* children**, not the empty `Target/PhotoStand` placeholder.

| Component / field | Value |
| --- | --- |
| PhotoStand Transform Position | X 0, Y 1.7, Z 7 |
| PhotoStand Transform Rotation / Scale | 0,0,0 / 1,1,1 |
| Rigidbody Use Gravity / Is Kinematic | Off / On |
| Rigidbody Interpolate | Interpolate |
| Rigidbody Collision Detection | Discrete; existing tomatoes retain their original collision settings. |
| Moving Target → Session | Gameplay's GameSession |
| Moving Target → Player Camera | Camera/Main Camera |
| Moving Target → Left Wall / Right Wall | Environment/LeftWall and Environment/RightWall BoxColliders |
| Movement Enabled | On |
| Travel Distance | 3 metres each side of the starting center; safe limits may reduce this. |
| Speed | 1.5 metres/second |
| Edge Padding | 0.15 metres |
| Viewport Padding | 0.04 normalized viewport units on each horizontal side, in addition to the safe-area edges. |
| PhotoSurface MeshColliders | Both enabled, Convex off; unchanged pending native verification. |

You do not need to create an AttachedSplatters object or configure new materials. It appears on the first target impact. Keep the root target unit scale and the existing full-screen camera setup for this milestone; arbitrary changing scale/camera layouts are outside its verified scope.

## Exact Unity Play Mode test

1. Open this project through Unity Hub in **6000.6.8f1** after restoring a valid Editor license. Wait for import/compile to finish. If licensing still fails, stop here; source compilation does not replace this check.
2. Open **Assets → _Project → Scenes → GameScene**. Open **Window → General → Console**, choose Clear, and set the Game view to **16:9**. Confirm the root PhotoStand settings above. Do not move the camera.
3. Press Play, close instructions if shown, and remain on the Start screen for five seconds. The target should remain centered and stationary.
4. Click Start. Watch without shooting for at least ten seconds: the complete photo/frame should move right, reverse, move left, and reverse again, without teleporting, changing height/depth, crossing walls, or leaving the camera view. With an unclamped ±3 m range, its first right endpoint is reached after roughly two seconds.
5. Hit the moving photo near its center, then its left/right/top/bottom edges. Marks must stay attached to the same place on the image and remain clipped as the target reverses. Watch both marks and frame edges for relative jitter. Hits still award points and show the existing feedback.
6. Hit Frame_Top, Frame_Left and Frame_Right. Marks should follow the frame and stay on their hit face. The Console's `Tomato hit:` entry should name the actual collider. Frame hits should not award photo points.
7. Hit a wall and the floor. Observe them while the target crosses the room: those marks must remain stationary. No changes to normal throw, miss, SFX, preferences or UI input filtering should be apparent.
8. Pause mid-traverse (also try with an airborne tomato). Wait five seconds. The target, timer, attached marks and physics should freeze. Resume: motion should continue from the same position/direction. Test sound, volume and reduced motion without shooting through their UI controls.
9. Let the round reach Results. The target should stay at its final position. Click Retry: score/marks reset and the target returns to X=0, Y=1.7, Z=7 and starts rightward again. Repeat three times, including after a leftward traverse. If safe bounds clamp the center on an unusual screen, reset uses the safe clamped start instead.
10. During Play, select root PhotoStand and turn **Moving Target → Movement Enabled** off. Movement should stop; photo scoring and attached marks should still work. Leave it off and Retry: target resets and stays stationary. Turn it on to resume traversal. Use this field rather than disabling the entire component for the fallback test.
11. Throw more than 40 tomatoes across the target and room. Count **all TomatoSplatter objects across both PhotoStand/AttachedSplatters and SplatterContainer**, not just direct children of one container. After deferred destruction, at most 40 should remain in total. Confirm shared materials still range from M_TomatoSplatter_1 through _4.
12. Delete SplatterContainer **in Play Mode only**. All tracked marks, including those on PhotoStand, should disappear; the next impact should recreate the cache/container and a valid mark. The target's empty AttachedSplatters branch may remain for reuse. Recheck the Console.
13. Stop and restart Play Mode. Try another landscape aspect ratio (for example 18:9 or 4:3), then Start. The target's full frame should stay in view; its travel range can shrink to fit. Saved camera/scene transforms should be unchanged after leaving Play Mode.
14. Leave Play Mode and run **Tools → Splat → Validate saved project**. Inspect the fresh JSON timestamp, error list and native attachment checks. A preview validation pass still does not replace the Play Mode observations above.

Record failures with the step number, first red Console error, and whether the mark was on PhotoSurface, a Frame_* collider, wall or floor.

### Optional duplicate-collider comparison (no permanent change yet)

Only after the normal moving-target tests pass, perform a temporary comparison **in Play Mode**. Select **PhotoStand → PhotoSurface** and locate its two Mesh Collider components in the normal Inspector. Leave the upper/first one enabled; turn off only the enabled checkbox on the lower/second Mesh Collider component. Their saved file IDs are 614315256 and 614315259 respectively (these IDs are provided for source inspection, not as visible Inspector labels). Do not change Convex, mesh, transform, ScoreTarget, or clipping bounds.

Repeat center/edge photo hits, rapid hits, moving endpoint hits, miss/reset, clipping and first-hit scoring. Compare against both-enabled behavior and check the Console. Native script/physics inspection must verify the intended remaining collider is hit; merely seeing the photo is insufficient. Stop Play Mode to discard this temporary change. Report the comparison result before a permanent collider change is made. If component identification is unclear, skip the comparison and leave both enabled.

## Workspace preservation and checkpoint

The repository already contained substantial unrelated modified/untracked content. No staging, stash, reset or commit was performed. Existing HEAD is `73c6f03` (`Initial check-in`); it is not a complete pre-milestone snapshot of the working tree. Before-files for edited implementation/test/document files and the initial Git status are in **Builds/Phase9_1/Before**. This is a scoped filesystem checkpoint, not a Git commit. These build outputs are ignored by Git and should be copied separately if a persistent backup is needed. Do not restore them wholesale over subsequent work.

## Next gate

Stop at Milestone 9.1. Await the user's PC Play Mode results, resolve any failures, and verify collider equivalence before disabling the duplicate. Milestone 9.2 remains unimplemented. The later objective remains a rights-cleared realistic rigged avatar, fair dynamic movement/dodges and satisfying non-graphic hit reactions.
