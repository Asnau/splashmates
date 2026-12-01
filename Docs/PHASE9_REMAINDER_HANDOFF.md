# Phase 9 remainder — dynamic targets and generic avatar

Prepared 13 November 2026 (Asia/Calcutta). This supersedes the current-status statements in the earlier Phase 9.1 handoff; historical records remain preserved.

The user confirmed Milestone 9.1 works in PC Play Mode and authorized the remaining features together. The chosen avatar is a generic licensed adult, not a reconstruction of the personal photograph. The earlier milestone-by-milestone approval workflow was superseded by that direct request. Production signing/publishing remains outside this work.

## Implemented game behavior

| Feature | Behavior |
| --- | --- |
| Dynamic traversal | Horizontal kinematic FixedUpdate movement and interpolation retained; direction changes are scheduled at configurable 2–4 second intervals. |
| Fair dodges | Independent 4–7 second schedule, no projectile/throw input, minimum 0.2-second telegraph (default 0.25), default 0.7 m sidestep over 0.35 seconds, minimum 3-second cooldown and bounded recovery. |
| Difficulty | Easy before 15 seconds, Medium at 15, Hard at 30. Default traverse speeds 1.5, 2.025 and 2.55 m/s; actual traversal/dodge speed is capped at 3 m/s. Pause does not advance scheduling. |
| States | Traverse, TelegraphDodge, Dodge, Recover and HitReact. Hits remain scoreable during every active-round state. Hits do not cancel a committed dodge; brief traversal hit reactions are throttled against stun-locking. |
| Readable tells | A plain amber “Dodge left/right” cue follows above the target and stays inside the safe area; difficulty appears in the HUD. No camera movement/shake was added. |
| Target modes | Start/Results menu cycles Moving photo → Static photo → Avatar → Moving photo. Switching is rejected during Playing and Paused. Mode choice is per session rather than a new persistent preference. |
| Avatar | One generic Microsoft Rocketbox adult, a valid Humanoid rig, five Humanoid clips and a six-state Animator controller. Source model has 4,811 vertices and one renderer with three URP materials. Root motion is off; only the kinematic root controls world movement. Walking turns the visual child, while explicit arm references provide relaxed/swing/guard poses. The character is grounded on the referenced floor. |
| Hit regions | Explicit root-local head, body and leg proxy colliders award the same 10-point base score through ScoreTarget; the existing projectile first-hit and round-ID gates remain. |
| Avatar impact policy | Brief local-space red droplet burst, capped at 32 particles, rather than rectangular stamps on curved/skinned geometry. Normal hits emit 8 particles for 0.22 seconds; reduced motion emits 2 still particles for 0.12 seconds. No persistent floating avatar quads. |
| Preserved photo effects | Photo/frame clipping, four shared patterns, original accepted appearance, target-local attachment, stationary wall/floor marks and the global 40-stamp queue remain. Avatar particles are a separate bounded transient pool. |
| Settings/lifecycle | Existing audio, haptics, volume, reduced motion, pause/background behavior and Android input retained. Retry resets state/timers/direction/difficulty and clears effects; mode switching preserves photo fallback. |

The target scheduler uses its own repeatable random state, so it does not consume the procedural splatter generator's Unity random sequence. Safe room/camera bounds remain enforced without moving the camera.

## Assets, source and license

Generic candidate: **Microsoft Rocketbox Male_Adult_01**, from the official repository at pinned revision `0943055db6ec570bcef9f2c8b41c9e5467c808f9`.

- Repository: https://github.com/microsoft/Microsoft-Rocketbox
- Original license: [LICENSE.md](../Assets/ThirdParty/Rocketbox/LICENSE.md), MIT, copyright Microsoft 2020.
- Download list, original URLs, file sizes and SHA-256 hashes: [SOURCE_MANIFEST.json](../Assets/ThirdParty/Rocketbox/SOURCE_MANIFEST.json).
- Player-bundled notice: [Rocketbox-LICENSE.txt](../Assets/StreamingAssets/ThirdParty/Rocketbox-LICENSE.txt).
- Original model, textures and idle/walk FBXs are under `Assets/ThirdParty/Rocketbox`. Original file digests are checked; imported rig/material changes do not rewrite source FBXs.
- Idle/walk are owned derivatives of the licensed clips; tell, dodge and reaction are Splat-authored Humanoid muscle-pose clips, not additional motion-capture downloads. Root-height curves and the idle muscle baseline are retained, with explicit procedural arm posing supplementing the model's rig lookup. They require animation-quality approval in Unity.
- Scoped importer picks the lowest available named mesh level; this model contains one available mesh level. Native measurement is 4,811 vertices. Textures import at a maximum 1024 pixels, with Android ASTC 6×6 settings; no runtime model download or new package was added.

No personal photo/reference was uploaded. The existing photo asset was not replaced. This is a generic adult character, not a claim of resemblance to the photographed person or of photorealistic animation quality.

Prepared assets are in `Assets/_Project/Avatars/Prepared`. [GenericAvatarDefinition.asset](../Assets/_Project/Avatars/GenericAvatarDefinition.asset) points to the ready inactive prefab; Gameplay's TargetModeController references this definition. Runtime references are injected before the avatar activates. Only the referenced prefab, controller and five clips were copied back from isolated preparation; failed intermediate output remains outside game assets in the ignored test copy.

## Files changed

| Files | Why |
| --- | --- |
| `Assets/Scripts/ArcadeTargetMotion.cs` | Separate tunable schedule/state policy, deterministic randomness, difficulty, bounded dodges and hit recovery. |
| `MovingTarget.cs`, `HorizontalTargetMotion.cs` | Integrate dynamic policy with accepted movement/attachment, expose direction/state and copy movement settings to an avatar. |
| `TargetModeRules.cs`, `TargetModeController.cs` | Guard mode selection and provide static/moving photo fallback with one reused avatar instance. |
| `AvatarTargetDefinition.cs` | Prefab, rig/controller/region readiness and recorded source/license gate. |
| `AvatarTarget.cs`, `AvatarHitRegion.cs` | Explicit hit-region setup, Animator state integration, local bounded burst and owned resource cleanup. |
| `ScoreTarget.cs`, `TomatoImpact.cs` | Inject avatar score manager, notify hit reaction and route avatar surfaces to transient feedback. Existing photo path retained. |
| `RoundUI.cs` | Target-mode control, difficulty and text-based dodge tell; existing UI input blocking retained. |
| `Assets/_Project/Scenes/GameScene.unity` | Wire TargetModeController/UI and tuning. Disable only the proven redundant second photo collider. Camera/environment/score/audio/input configuration preserved. |
| `Assets/Editor/RocketboxAssetImport.cs` | Scoped model/rig, URP material and mobile texture import. |
| `AvatarSetupTools.cs` | Asset setup window and bundled generic-avatar builder; unique outputs and recorded provenance. |
| `SplatPlayModeSmoke.cs`, `AvatarVisualChecks.cs`, `SplatProjectTools.cs` | Isolated native gameplay regression, pose-capture tooling and expanded native validation. Automated smoke/capture refuse to operate in the user's live project. |
| `Tests/GameplayChecks.cs`, `RunChecks.ps1`, `FetchRocketboxAssets.ps1` | Extended behavior/source-asset checks and reproducible pinned downloads. |
| `Assets/ThirdParty/Rocketbox`, `Assets/_Project/Avatars`, `Assets/StreamingAssets/ThirdParty` | Licensed model/source files, prepared player assets and distributed license notice. |

New Unity files include metadata. No unrelated tracked changes were staged, reset, stashed or committed. Before-files and initial Git status are in `Builds/Phase9_Remainder/Before`; this is a scoped filesystem checkpoint, not a Git commit. Existing HEAD remains `73c6f03` and is not a complete snapshot of the previously uncommitted project.

## Verification ledger

- Milestone 9.1: **PC verified by user report** before this batch.
- Source/helper/asset runner: **1,132,324 assertions passed**, including 120 simulated full rounds, minimum tell/cooldown, speed/bounds, pause/determinism/reset, mode readiness, downloaded file hashes, bundled license and copied prepared-asset references. Runtime scripts compiled for Editor and Android; Editor tools compiled against the installed Unity assemblies. This assertion count is not a device benchmark or visual test.
- Isolated native Humanoid preparation: valid Humanoid model, five Humanoid clips, 4,811 vertices, URP materials. Initial mesh-selection failure was fixed after inspecting the actual single available mesh.
- Native saved-scene/attachment/material validation: **56 passed, zero errors**, including explicit pose references, five Humanoid clips, referenced textures and their 1024-pixel limit.
- Isolated Unity Play Mode smoke: **19 passed, zero test errors**, including real projectile center/edge scoring, a real hit during Dodge, target pause, all three avatar regions, visual-facing/relaxed-arm contracts, no persistent avatar stamps, bounded local particles, fallback, global stamp cap and container cleanup.
- Five still poses were rendered with the real GPU and inspected in the normal room/camera context. This caught and corrected missing Humanoid root-height data, floor placement and raised-arm posture. Pose captures and height diagnostics are under `Builds/Validation/AvatarCaptures`; this is not a claim of user approval of motion quality or device rendering.
- Duplicate photo collider: **disabled only after** actual isolated native projectile tests passed with both colliders, then with the remaining collider alone. The original component remains available, disabled; ScoreTarget/clipping stay on the same PhotoSurface.
- An isolated Editor startup produced a UnityEditor.Search indexing exception before gameplay tests; logs are retained. No gameplay-script exception was identified in that run. “Zero test errors” is not a claim that Unity emitted no environment warnings.
- No Android phone was connected in the fresh ADB check. Phone touch/Back/background/audio/haptics, 20+ device rounds, device FPS/GC/memory and thermal behavior remain unverified.

Evidence: `Builds/Validation/Checks.json`, `Phase9NativePlayModeSmoke.json`, `Phase9UnityValidation.json`, `Phase9AvatarRigReport.txt`. Full isolated logs are in `Builds/Phase9_Remainder`. Unity licensing blocked the sandboxed attempt, but the approved outside-sandbox isolated copy successfully imported, prepared and tested the game. The live user's Editor/scene was not driven into Play Mode or saved/closed by these tests.

Android development packaging completed successfully from the validated isolated copy. The current artifact and verification report are recorded below; older APKs are historical evidence.

## Exact Unity test steps

1. Leave Play Mode, choose **Assets → Refresh**, wait for compilation/import, and reopen **Assets → _Project → Scenes → GameScene**. This reload is necessary if your already-open scene still shows the earlier UI. Open Console and Clear.
2. Press Play, close Help/instructions if shown, and find **Target: Moving photo** above Start. Start and play a complete 45-second round. Watch Easy → Medium at 15 seconds → Hard at 30 seconds. Check that each occasional dodge is preceded by a readable left/right warning and that hits during dodges still score.
3. Hit the photo, its edges and frame, then walls/floor. Photo/frame marks must remain attached and clipped; room marks stay stationary. Count all persistent TomatoSplatter objects across both groups after 40+ hits. Only photo hits should score; frame/room hits reset combo.
4. Pause during a tell, dodge and normal traversal. Wait several seconds, resume and verify no skipped movement/timer phase. Reach Results and Retry; movement starts centered/rightward with reset difficulty and no old effects.
5. At Start or Results, click Target once for **Static photo** and test the original stationary game. The control is intentionally unavailable during Playing/Paused.
6. At Start/Results, click Target until **Avatar** appears, then Start. Check model scale, facing, skin/clothing/hair materials, walking, tells, sidesteps and reactions from your normal camera. Inspect idle and each Animator transition; approve appearance/animation separately from physics tests.
7. Hit avatar head, torso and legs separately. Each tomato should score once with existing combos/audio/haptics. You should see a short red droplet effect, with no long-lived floating rectangular stamps. Inspect the runtime AvatarTarget hitboxes using Gizmos; they are stable root-local proxies, not exact per-finger/limb skinned-mesh collision.
8. Turn Reduced motion on through Pause. Score/throwing remain functional; photo/HUD pulses and popup rise stop, avatar tells/reactions use the calmer recovery pose, and avatar particles reduce. Confirm plain-text dodge warning remains. Check Sound/Volume/Vibration persistence as before.
9. Finish/retry several avatar rounds; cycle back to either photo mode from Results. Check score/reset/cleanup and Console. Try 16:9 and another landscape aspect ratio without moving the camera.
10. Leave Play Mode and run **Tools → Splat → Validate saved project**. Inspect the new timestamp and error list. A fresh native preview pass still does not replace the visual checks above.
11. On a representative Android phone, repeat these checks, then the existing [QA_CHECKLIST.md](QA_CHECKLIST.md). Include primary touch/multitouch, UI filtering, Back, background during a dodge, 20+ rounds, memory/GC and frame-time capture. Agree a device budget before further graphics/pooling changes.

If Avatar is absent, inspect **Gameplay → TargetModeController → Avatar Definition**: it should reference GenericAvatarDefinition. The definition should point to the prepared AvatarTarget prefab. Its root must stay inactive in the asset; runtime mode selection activates a configured instance. Do not manually activate the prefab root to bypass readiness. Use **Tools → Splat → Avatar setup** to integrate a different licensed Humanoid model/clips, or **Prepare bundled generic avatar** to rebuild unique outputs; original source assets remain untouched.

## Inspector values

Root PhotoStand remains at **(0, 1.7, 7)** with unit scale; Rigidbody kinematic, gravity off, Interpolate. Existing camera remains at **(0, 1.7, 2)** with 65° FOV. Requested travel is ±3 m, base speed 1.5 m/s, world padding 0.15 m and viewport padding 0.04. Gameplay's TargetModeController references the existing session/score/settings, root PhotoStand mover and prepared definition; RoundUI references that controller.

MovingTarget's **Dynamic Movement** foldout exposes seed 1337, direction interval 2/4, dodge interval 4/7, tell 0.25, distance 0.7, duration 0.35, recovery 0.35, cooldown 3, hit reaction 0.14, hit cooldown 0.8, difficulty thresholds 15/30, multipliers 1.35/1.7 and speed cap 3. To retain the earlier simple traversal, turn **Dynamic Movement Enabled** off before the round. To stop movement entirely, use Static photo mode or Movement Enabled off. Gameplay's TargetModeController also references Environment/Floor for avatar placement.

Generic avatar is normalized to 2.4 m high, placed with its feet about 0.03 m above the referenced floor; for this room its physics root starts at Y=1.23. PhotoStand remains at Y=1.7 and the camera is unchanged. Root-local proxies: head sphere center Y=0.85/radius=0.24; body capsule Y=-0.05/height=1.55/radius=0.38; legs capsule Y=-0.8/height=0.75/radius=0.3. All regions use 10 base points. These approximations and animation poses need user review; perfect deformation-following decals/collisions are not implemented.

## Remaining acceptance gates

The Phase 9 feature code and generic asset integration are implemented. User approval of the new movement feel, avatar appearance/animation, fresh Android installation/gameplay, measured target-phone performance/memory and release content/permissions/signing remains outstanding. Generic clip quality and proxy alignment may need tuning after viewing them. No photorealism, likeness, device performance or store-readiness guarantee is made.

No leaderboards, analytics, additional rooms, purchases, release signing or publishing were added. Existing IAP/AI packages remain; their permissions/build-size implications still need the earlier owner review. The source/photo rights review applies if retaining the personal-photo fallback in distribution.

## Final build note

The final Unity Android build succeeded. A clean Gradle debug package removed unused space from incremental packaging without changing the compiled gameplay assets. Final APK: [SplashMates-Development.apk](../Builds/Android/SplashMates-Development.apk), **110,926,015 bytes (105.79 MiB)**. SHA-256: `63265942B21A0A15A01966ED7BBC7E436C3D0631BBF91CCDAF5858A1C0D5DECC`.

Packaged verification **passed**: application identifier `com.asnaugames.splashmates`, minimum API 26, ARM64 native code, vibration permission, valid Android debug signature and exact original Rocketbox license notice. Version remains 0.1.0/code 1; target API 36 and landscape framing are preserved. This is a development APK. It has not been installed or tested on a physical phone.

Evidence: `Builds/Validation/Phase9AndroidBuild.json`, `ApkVerification.json`, `ApkBadging.txt`, `ApkCertificate.txt`, final `Phase9UnityValidation.json` (56 passed), `Phase9NativePlayModeSmoke.json` (19 passed), `Checks.json` (1,132,324 assertions), and `AvatarCaptures/`. The earlier APK was retained in `Builds/Android/Archive/SplashMates-PrePhase9-Development.apk`.
