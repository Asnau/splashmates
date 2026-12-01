# Phase 10 offline game handoff

Implemented 21 November 2026; final package verification and emulator attempt recorded 22 November 2026 (Asia/Calcutta). The user authorized batching the remaining work and then confirmed: **no personalized assets or provider account yet; finish the offline game first**. This handoff covers the implemented offline batch after 10.1. Photo generation, uploads, remote jobs, runtime downloads and backend services remain outside this completed scope.

## A Current result

The existing game now has grounded X/Z avatar movement, four configurable path patterns, velocity-based facing and stepping, the earlier grounded crouch, a colorful arcade arena, and an offline Avatar Creator entry with a real 3D preview. Both photo modes, the included licensed avatar, 45-second rounds, scoring, combos, projectiles, audio/haptics, pause/retry, Android input and the shared splatter architecture remain.

This is an offline playable extension, not completion of the personalized photo-to-avatar product vision. The Creator explicitly identifies the included avatar and says photo personalization is unavailable. It never selects, stores or uploads a photograph.

## B Implemented features

| Feature | Behavior |
| --- | --- |
| Ground-plane travel | Avatar moves in X/Z with Y determined by the existing floor. Kinematic FixedUpdate/MovePosition and interpolation remain the only world-motion authority. Photos keep the accepted horizontal/static policies. |
| Four path patterns | Roaming, Diagonal, Depth and Curved. Default is Curved with seeded waypoints and bounded heading changes. No NavMesh dependency or target teleportation was added. |
| Safe arena | Requested X ±3 m, Z 6–10.5 m is intersected with floor, walls and a conservative near-depth camera corridor. The whole standing envelope is checked against camera/safe-area/HUD margins before accepting each move. Unsafe steps stop and replan. |
| Obstacles | A bounded, non-allocating capsule sweep checks the actor's conservative footprint. Self-colliders and incoming tomatoes are excluded from path obstacles. Existing projectile collisions still score normally. Decoration has no colliders. |
| Fair difficulty | Existing 15/30-second Easy/Medium/Hard tiers remain. Traverse speeds start at 1.5 m/s, then 2.025 and 2.55; all movement stays capped at 3 m/s. Arena waypoint intervals shorten by tier. Arena dodge cadence scales to 0.9/0.8 of the base interval; dodge distance scales to 1.05/1.1. Minimum warning and >=3-second cooldown remain. Photos retain their previous cadence. |
| Avatar animation | Facing and playback respond to accepted velocity. A procedural stepping layer alternates stance/swing feet and adjusts pelvis height to keep legs reachable; speed drives phase. Existing crouch coordinates hips/knees/ankles and blends with locomotion. Root motion stays disabled. |
| Round lifecycle | Ready/Results freeze movement; in-game Pause freezes movement, timer, gait and crouch. Retry resets X/Z, difficulty, gait and effects. Switching target mode remains restricted to Ready/Results. |
| Arcade setting | Shared matte teal/cream/coral/gold/blue URP materials, wall panels, pennants, balloon clusters, SPLAT sign and floor depth markers. Original room collision geometry and camera position/FOV are preserved. |
| Lighting | One gameplay directional key, intensity 1.25, with avatar/floor shadows. The room shell and decorations do not cast blocking shadows, allowing the key to illuminate faces. No gameplay post-processing or extra shadow lights were added. |
| Offline Avatar Creator | Accessible from Start/Results. Full-body and face views, drag orbit, scroll or button zoom, Use avatar and Back. Uses the included model and existing rig/materials; no personalized-likeness claim. |
| Preview lifecycle | One 512×512 owned render texture, isolated visual clone and camera, and one unshadowed preview-only fill light. Close destroys owned resources; preview cannot open during an active round. UI blocks world input. Back/Escape closes the preview first. |

## C Files changed

| Path | Purpose |
| --- | --- |
| `Assets/Scripts/ArenaTargetMotion.cs` plus metadata | New deterministic, pure ground-plane path policy and serialized arena tuning. |
| `Assets/Scripts/MovingTarget.cs` | Optional arena policy; floor/camera bounds, conservative obstacle sweep, capped MovePosition and accepted velocity. Keeps photo attachment and horizontal behavior. |
| `Assets/Scripts/ArcadeTargetMotion.cs` | Aligns traversal with actual X position before a planned arena dodge; optional arena difficulty cadence/distance scaling. Existing callers retain defaults. |
| `Assets/Scripts/TargetModeController.cs` | Injects floor/arena configuration into the reused avatar. Exposes the existing definition to the preview. |
| `Assets/Scripts/AvatarTarget.cs` | Velocity-facing/playback and reversible grounded stepping layered with crouch; shared arm-pose helper for the preview. Existing score regions and burst remain. |
| `Assets/Scripts/AvatarPreviewUI.cs` plus metadata | New offline creator/preview with orbit, zoom, selection, Back and owned-resource cleanup. |
| `Assets/Scripts/RoundUI.cs` | Fits Target and Avatar Creator controls into the existing menu row, adds the modal and routes Back correctly. |
| `Assets/_Project/Scenes/GameScene.unity` | New palette/decor and room shadow configuration; enables avatar arena movement. Camera, room colliders, photo and gameplay references retained. |
| `Assets/_Project/Art/ArcadeArena/` plus metadata | Seven shared URP materials and one pennant mesh. Built-in primitive meshes and the existing font supply other decoration. No downloaded art dependency. |
| `Assets/_Project/Avatars/Prepared/GenericAvatar 1/AvatarTarget.prefab` | Saves the new default arena tuning with existing prefab GUID and explicit pose references intact. |
| `Assets/Editor/ArcadeArenaTools.cs` plus metadata | Repeatable arena preparation. Refuses Play Mode or a dirty current scene; source scene/prefab changes were generated and tested in a disposable copy before application. |
| `Assets/Editor/Phase10ArenaChecks.cs` plus metadata | Native preview/creator, live X/Z/floor/camera/speed, pause, reset, difficulty and obstacle checks; then the existing gameplay smoke suite. |
| `Assets/Editor/Phase10UIChecks.cs` plus metadata | Captures the actual menu/creator canvas in the disposable project and supports the development-build QA entry point. |
| `Tests/GameplayChecks.cs`, `Tests/RunChecks.ps1` | Adds 100 simulated full rounds across all four arena patterns, pause determinism, reset, bounds/step caps, and compilation of the new runtime/Editor code. |
| Documentation | This handoff and the current progress entry record implementation, evidence and remaining device checks. |

No change was made to `ProjectileLauncher`, `ProjectileAim`, `TomatoImpact`, `TomatoSplatterEffect`, `SplatterPlacement`, `GameSession`, `GameScore`, `GameAudio`, `GameHaptics`, package dependencies or player settings. The original source model/textures and Rocketbox MIT notices are retained. No unrelated Git changes were staged, reset, stashed or committed. Before-files are in `Builds/Phase10_Remainder/Before`; source scene/prefab hashes were checked before applying their validated replacements.

## D Architecture decisions

MovingTarget remains the physics actuator. ArenaTargetMotion only proposes ground-plane positions; the actuator supplies safe bounds, validates floor/camera/obstacles, and accepts bounded steps. ArcadeTargetMotion remains the fair state scheduler and never receives projectile input. Each policy owns its seeded randomness, independent of splatter variation.

The locomotion layer reuses the grounded leg solver and restores the original animation inputs before each evaluation. It adds no per-bone Rigidbodies, runtime mesh baking or package dependency. The preview clones visuals rather than gameplay target components, uses the prepared Humanoid mapping, and shares meshes/materials without duplicating textures.

The original camera remains (0,1.7,2), FOV 65. Room geometry is retained as a studio backdrop. Removing its shadow casting resolves its previous obstruction of the external directional key while preserving grounding shadows from the avatar.

## E Limits and remaining work

The stepping, crouch, guard and reactions are procedural animation layers on the existing Humanoid. They are not a newly licensed motion-captured run/turn/sidestep library. Turning can still produce some foot sliding; assess feel on the actual device before deciding whether authored clips are needed. Three collision proxies approximate the body rather than tracking individual limbs/fingers.

The movement policy is for grounded avatars on the current flat floor. No flying target type, terrain navigation or arbitrary moving-platform system was introduced. Camera/framing checks deliberately reduce the requested area on narrow views; if no safe area fits, movement stays stationary until framing/configuration is corrected.

Personalized-avatar provider selection/authorized samples, a validated downloaded rig, private backend/auth/storage, Android photo selection, upload/job states, deletion and end-to-end generation remain deferred by the user's offline-first instruction. The generic preview is not evidence that a generated likeness works.

No physical-phone FPS, CPU/GPU frame time, GC/memory or thermal budget has been established. A successful APK is not a device-performance signoff. Existing AI/IAP packages and permissions remain pre-existing release-review items.

## F Implementation status

The offline source, scene, artwork and prepared prefab are installed in the real project. Artwork and scene were first generated in the disposable native copy at `Builds/Phase9_Remainder/NativeProject`. The same runtime source was used for native QA; subsequent creator text-size changes were compiled and captured before packaging. No user Editor window was closed, saved or forced into Play Mode.

## G Verification evidence

- **1,867,582 source/helper/asset assertions passed** after application, including 100 full 45-second arena-policy rounds and the prior aiming, timing, touch, score, splatter and licensed-asset regressions. This repeated-assertion count is not a device benchmark.
- **21 new native offline checks passed, zero test errors.** Covers preview orbit/zoom/selection/cleanup, refusal during play, actual X/Z movement, speed cap, floor separation, pause, Medium/Hard thresholds, two-coordinate retry reset and solid-obstacle detection/non-penetration.
- **23 existing native Play Mode checks passed, zero test errors.** Includes real projectile scoring, a moving crouched-head hit, pause/retry, photo fallback, global 40-splatter cap and cleanup.
- **57 native project checks passed** before final packaging; the build performs its own current validation as well.
- The recorded arena run sampled **926 physics updates**, reached Z **6.0–9.73 m**, and reported lowest sampled rendered vertex **+0.01718 m** above the floor. Its maximum observed speed was approximately **2.10 m/s**; the full-round policy tests cover faster tier settings separately.
- Runtime compiled for Editor and Android branches, and Editor tools compiled against installed Unity assemblies. All new scripts have metadata and the copied asset-reference graph resolves.
- Arena/full-body/face model captures were generated and inspected. The actual menu and creator canvas were rendered through the gameplay camera at matching screen dimensions in the disposable Play Mode session; the canvas's overlay configuration was restored afterward. This is visual layout evidence for that configuration, not all phones/aspect ratios.
- UnityEditor.Search.SearchDatabase still emits a startup indexing exception in the disposable Editor. It is recorded separately from gameplay results; no claim of an entirely clean Editor Console is made.

Evidence: `Builds/Phase10_Remainder/Checks.json`, `Phase10Arena.json`, `NativePlayModeSmoke.json`, `UnityValidation.json`, `FinalOfflineQA.log`, `FinalUICaptures.log`, `AndroidBuild.log`, and `Captures/`. Earlier failed artwork-path/capture attempts remain in separate logs. Final native gameplay timestamps are `2026-11-21T17:32:50.5889653Z` (arena) and `17:33:13.6086101Z` (existing smoke suite).

### Development build

The Unity Android development build **succeeded**, and the generated Gradle package was rebuilt cleanly to remove unused incremental ZIP space. Final artifact: [SplashMates-Development.apk](../Builds/Android/SplashMates-Development.apk), **111,126,923 bytes (105.98 MiB)**.

SHA-256: `C8FE7DD5F579D6DBA4411C2713EC510E557EA26ABFC44C75D7DEA4E32DD5B16C`.

Packaged verification passed for `com.asnaugames.splashmates`, version 0.1.0/code 1, minimum API 26, packaged target API 36, ARM64, VIBRATE, a valid Android Debug signature and the exact original Rocketbox license notice. This is a development APK. The previous Phase 9 APK remains in `Builds/Android/Archive/SplashMates-Phase9-Development.apk`.

An API 37 emulator (`sdk_gphone16k_x86_64`, reported ABIs x86_64/arm64-v8a) was connected. The APK transferred successfully, but installation did not return a result or register the package during the checks. After checking boot readiness/storage, only the matched host install client was stopped; the emulator, ADB server and unrelated apps were left running. **No emulator launch/gameplay pass is claimed.** Physical-phone touch, Back, rendering, sound/haptics, repeated-round and performance QA remain pending.

Build/package evidence: `Builds/Phase10_Remainder/AndroidBuild.json`, `Packaging.json`, `ApkVerification.json`, `ApkBadging.txt`, `ApkCertificate.txt`, `ApkPermissions.txt`, and `Emulator/Smoke.json`. The artifact is ready for manual installation; the emulator attempt is recorded separately from successful Editor/build/package checks.

## H Exact testing instructions

1. Leave Play Mode, select **Assets > Refresh**, wait for compilation/import, then reopen **Assets > _Project > Scenes > GameScene**. The new arcade decoration should be under **Environment > ArcadeDecor**. Do not rerun the artwork tool to get the changes; they are already applied.
2. Press Play and dismiss Help if shown. Choose **Target: Avatar**, Start, and play a complete 45-second round. Watch it approach/recede, travel diagonally, curve and sidestep. Check feet, facing, readable warnings and Easy/Medium/Hard progression. Hits must continue scoring during movement and crouching.
3. Use in-game Pause during movement/crouch, wait several seconds, Resume, finish and Retry. X/Z should reset to the usual center, difficulty to Easy, and old effects/score/time should reset. Repeat several rounds and check for sinking or accumulating effects.
4. At Ready/Results open **Avatar Creator**. Drag the model viewport left/right, use **Full body**, **Face**, **Zoom +**, **Zoom −**, and mouse wheel. Touch users use drag and the buttons. Select **Use avatar**; it should close and select Avatar without automatically starting a round. Back/Escape closes it. No photo upload is available.
5. Open/close Creator repeatedly. Confirm no extra gameplay targets, preview cameras or preview models remain after closing. Controls must not throw tomatoes. Creator is unavailable during Playing/Paused.
6. Test Moving photo and Static photo from Results. Photo/frame clipping and moving attachment must remain correct; room marks stay stationary. Throw over 40 times and count persistent splatters across both containers. Avatar hit particles remain a separate transient effect.
7. Check Sound/Volume/Vibration/Reduced motion and Help, then test 16:9 and a wider landscape Game view. Inspect creator text, HUD, target visibility and safe-area margins. Camera position should not need adjustment.
8. For pattern comparison, leave Play Mode and open the prepared AvatarTarget prefab. On Moving Target expand **Grounded avatar arena > Arena Movement** and choose Roaming, Diagonal, Depth or Curved. Keep the prefab root inactive. Reenter Play Mode and select Avatar. Avoid editing the original scene camera to compensate for bad bounds.
9. On Android install the fresh development APK from this handoff, then repeat the above with touch, Back, background/resume, sound/haptics and at least 20 rounds. Collect Profiler frame time, GC, draw calls, memory and thermal evidence on the intended minimum phone. The prior Phase 9 APK cannot test these changes.

**Configured Inspector defaults:** Gameplay > Target Mode Controller > **Avatar Arena Movement = enabled**. Disable it before selecting Avatar to use the earlier horizontal policy. On the prepared avatar's MovingTarget: **pattern Curved**, half width **3**, nearest/farthest depth **6 / 10.5**, footprint radius **0.65**, turn speed **120°/s**, waypoint interval **3.5 s**. Existing movement tuning remains base speed **1.5**, speed cap **3**, warning **0.25 s**, base dodge distance/duration **0.7 m / 0.35 s**, cooldown **3 s**, thresholds **15 / 30 s**. Crouch depth/blend remain **0.22 m / 0.2 s**. Floor/camera/session references are injected; no new manual wiring is required.

## I Next acceptance gate

The offline batch is ready for the user's Play Mode and Android review. Device performance and final motion/visual approval remain open. Personalized-avatar work resumes only when an authorized prepared sample/provider access is available and its likeness/rig/privacy/commercial-use proof can be completed. No provider purchase, photo upload, backend deployment, production signing or publishing is included.
