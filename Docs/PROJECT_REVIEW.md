# Splat! / SplashMates — consolidated project review

> **Current offline batch:** [PHASE10_OFFLINE_HANDOFF.md](PHASE10_OFFLINE_HANDOFF.md) covers 3D avatar movement, arcade artwork, creator preview, final development APK and the current test limits. Earlier artifact/test records below are historical.


> **Latest Phase 9 work:** See [PHASE9_REMAINDER_HANDOFF.md](PHASE9_REMAINDER_HANDOFF.md) for dynamic movement/dodges/difficulty, photo/avatar modes, the licensed generic avatar, fresh native test results and Android packaging status. Phase 9.1 is now user-verified on PC. The inventory and APK evidence below describe earlier milestones unless explicitly updated.

> **Phase 9.1 update:** Moving PhotoStand and target-local splatter attachment are now implemented; 44,577 source/helper/asset checks passed. Native/Play Mode tests are blocked by Unity licensing, both photo colliders remain enabled, and no new APK was built. See [PHASE9_1_HANDOFF.md](PHASE9_1_HANDOFF.md) for the current additions and test steps. The first-release inventory/build evidence below describes the earlier baseline, not a verified moving-target build.

**Prepared:** 13 November 2026 (Asia/Calcutta)  
**Purpose:** A single record of the work completed in this conversation, its implementation, verification evidence, and remaining decisions.  
**Project:** `C:\Users\asnau\OneDrive\Desktop\splashmates`

## 1. Current position

The existing tomato-throwing sandbox has been extended into a short-session game with scoring, combos, 45-second rounds, menus, feedback, preferences, and Android input. An ARM64 Android development APK was built successfully and its packaged metadata/signature were checked.

The implementation preserves the existing room, framed photo, physics-based projectiles, collision-driven impacts, procedural splatters, impact-dependent sizing, and maximum of 40 active splatters. The project was not rebuilt from scratch.

Earlier stages were accepted through the user's PC Play Mode reports. The final batch has compilation, automated, native Editor preview, and APK-build evidence, but no subsequent user confirmation of its complete rendered behavior. There is no recorded physical-phone test. A successful development build does not establish release readiness.

This document was prepared by reviewing source files, serialized scene/prefab values, existing development notes, and saved validation reports. No new gameplay test or build was run for this documentation task.

## 2. Scope and instructions followed

| Source | Meaning for the work |
| --- | --- |
| Original user requirements | Inspect before editing; preserve working functionality; make targeted changes; use Unity 6 APIs; prioritize Android; avoid unnecessary dependencies; explain modifications; test changes; confirm major architecture changes. |
| `C:\Users\asnau\Downloads\CODEX_PROJECT_PLAN.md` | Supplied roadmap with tasks 0–8, optional extensions, and a future backlog. It was a planning reference, not independent authorization for publishing or external actions. |
| Later direct user request | Authorized implementing the remaining first-release features together, superseding the plan's stop-and-confirm-after-each-task workflow. |
| User testing messages | Provide evidence for individual PC milestones; they do not establish physical Android performance or validate later modifications automatically. |

No new package dependency was installed for the final batch. Existing packages and unrelated workspace changes were preserved. No production keystore was supplied, no production release was signed, and nothing was published.

## 3. Starting baseline

Already present before the requested improvements:

- A working 3D room and framed photo target.
- A tomato projectile prefab with Rigidbody physics.
- Mouse-based aiming and collision detection.
- Procedural tomato splatter generation with impact-dependent size.
- A queue limiting active splatters to 40.

The initial inventory established Unity **6000.6.8f1**, URP **17.6.0**, Input System **1.20.1**, and uGUI **2.6.0**, with an existing Mobile rendering profile. Both input backends were originally enabled; the final implementation uses the installed New Input System for device polling and UI.

## 4. Feature inventory and evidence

“PC confirmed” means the user reported successful Play Mode testing at that stage. “Checked” means the specific automated/native/build checks described below passed. None of these labels implies phone QA.

| Area | Implemented behavior | Evidence and remaining work |
| --- | --- | --- |
| Hierarchy organization | Generated objects become children of an automatically managed `SplatterContainer`, preserving world transforms. | PC screenshot/user confirmation. |
| Bounded variation | Four shared procedural 256 × 256 textures/materials; consecutive hits avoid the same pattern index. Rotation and impact-dependent size still vary. | PC material assignment/appearance accepted; native texture checks passed. |
| Readability and shape | Corrected alpha mapping; restrained red/brown variation, irregular lobed body, droplets, short trails, and thickness variation. | User accepted the final appearance after several iterations. |
| Frame/photo containment | Splatter geometry is clipped to supported surface bounds with UVs preserved; photo has explicit local bounds; diagonal frame contacts resolve to a box face. | PC containment accepted; native box/photo corner checks passed. |
| Resource ownership | Container owns generated materials/textures; clipped splatters own generated meshes. Cleanup clears queues/cache references and handles destroyed cached objects. | User accepted repeated PC/container tests; native texture checks passed. Scene-unload and sustained device memory measurements remain pending. |
| Throw rate | Configurable 0.15-second cooldown; rejected attempts are not queued. | PC confirmed; source compilation passed. |
| Aim | Default-on shallow gravity compensation toward the clicked/tapped location, preserving Rigidbody impulse launching. | PC confirmed; deterministic trajectory checks passed. Physical touch accuracy pending. |
| Miss cleanup | Tomatoes expire after 8 gameplay seconds or 60 metres from spawn; expiry does not create a fake impact splatter. | PC confirmed; long phone sessions pending. |
| Score | Only an explicitly marked PhotoSurface awards points; first-impact guards prevent repeated scoring from one tomato. | PC confirmed; native scoring checks passed. |
| Combo | Three-second hit window; hits 1–3 use x1, 4–6 x2, 7 onward x3; misses/timeouts reset the streak without removing earned score. | PC confirmed; automated boundary/reset checks passed. |
| Round flow | Ready → Playing → Results → Retry; default 45 seconds; stale projectiles cannot score in a later round. | PC confirmed; repeated clock/pause/retry tests passed. |
| Audio | Distinct generated throw, ordinary impact, and photo-hit clips; four reused voices with headroom and session gating. | PC sound accepted; WAV data checked. Phone sound/latency pending. |
| Visual feedback | Brief bounded photo brightness pulse, six reused score-popup labels, combo-tier HUD emphasis. | PC confirmed before final reduced-motion additions; native pulse/restoration checks passed. |
| Preferences | Persistent Sound, Vibration, tutorial-seen, Reduced motion, and master Volume. Slider saves are debounced and flushed on lifecycle events. | Earlier sound/tutorial preferences PC confirmed. Final volume/motion behavior needs visual/lifecycle checks. |
| Haptics | Optional short Android photo-hit vibration with cooldown; unavailable hardware fails without stopping gameplay. | Android code compiled; final VIBRATE permission verified. Physical response pending. |
| Pause/resume | Freezes round time and physics, retains current-round airborne tomatoes, restores the prior time scale on resume/disable, and pauses when backgrounded. | PC pause accepted; app background/foreground behavior pending on phone. |
| Menus/tutorial | Start, pause/resume, results/retry, first-play instructions, Help replay, settings, Back navigation, exit confirmation. | Earlier menu/tutorial flow PC confirmed; final Back/exit changes need device checks. |
| Responsive UI | HUD/menu safe-area placement and menu scaling; UI taps are filtered with fresh position-based graphic raycasts. | Earlier PC layout accepted; automated bounds checks passed. Actual cutouts/font readability pending. |
| Mobile gestures | One attempt per gesture from the primary touch; held/additional fingers and compatibility mouse duplication are suppressed. Desktop mouse remains supported. | Helper policy tests and Android compilation passed; actual input integration pending on phone. |
| Reduced motion | Removes photo/HUD pulses and popup rise; score labels may still fade. Splatter/scoring remain active. | Implemented and compiled; visual confirmation pending. |
| Startup/performance | Prepare four patterns in Ready; bulk pixel upload and zero-coverage work skipping; runtime pattern sharing; Editor-only impact logging. | Native generation/upload checks passed. Device frame-time gains are unmeasured. |
| Build tools | Validate the saved scene in preview scenes and build a development APK through Tools → Splat. | Native validation and actual Android build succeeded. |

## 5. Important fixes and decisions

| Reported problem or decision | Finding | Final resolution / limitation |
| --- | --- | --- |
| Generated splatters showed `None (Material)` | Cached Unity object references can be destroyed while static arrays survive when Domain Reload is disabled. | Validate cached materials/textures and regenerate missing entries; user subsequently saw `M_TomatoSplatter_1` through `_4`. |
| Single splashes barely visible | The original alpha expression treated `Mathf.SmoothStep` as an edge-remapping function. One intermediate adjustment made the maximum opacity worse. | Remap distance with `InverseLerp`, then smooth the result. The incorrect intermediate tuning was superseded. |
| Correction produced solid, unnatural red shapes | Fixing visibility exposed excessive opacity/size and sharp streaks. | Refined body size, irregular boundary, color/thickness and droplet trails; user approved the resulting appearance. |
| Splashes extended beyond photo/frame | Clipping was bypassed on unsupported rectangle paths and diagonal contact normals. Screenshots also showed some apparent photo overhangs were frame hits. | Explicit photo bounds, supported rectangular mesh handling, face-normal resolution, box clipping and Editor diagnostics. User confirmed containment. |
| Aim choice for mobile | User asked for a decision suited to mobile users. | Shallow gravity-compensated aim enabled by default, with an Inspector switch. Projectile launch still uses physics. |
| Android input backend | Original project used Both. | Use the existing Input System consistently for pointer/key polling and UI; set Active Input Handling accordingly. |
| Player shader availability | Runtime-only shader lookup is a weak build dependency. | Scene references a transparent URP template material that runtime patterns clone. Packaged rendering still requires phone inspection. |
| Build entry scene | Saved build setup needed to start in the playable scene. | GameScene is the enabled entry scene; the bootstrap asset is retained. |
| Orientation | Existing game framing is landscape. | Preserve Landscape Left and current room/camera rather than redesigning them. Phone framing remains a review item. |
| Pooling and graphics tuning | No device profiler result establishes a bottleneck. | Keep bounded resources and existing rendering/physics settings; defer speculative pooling, batching and quality changes. |

Clipping is designed for the project's supported flat rectangular surfaces and box faces. It is not a general solution for arbitrary curved/uneven meshes; unsupported geometry retains quad placement.

## 6. Runtime flow

```mermaid
flowchart TD
    A[Mouse click or primary touch] --> B[Round, cooldown, safe-area and UI checks]
    B --> C[Raycast aim and launch Rigidbody tomato]
    C --> D{First valid collision?}
    D -->|Photo target| E[Score and combo]
    D -->|Other surface| F[Reset combo]
    E --> G[Photo feedback, SFX and optional haptics]
    F --> H[Impact SFX]
    G --> I[Resolve surface and clip splatter]
    H --> I
    I --> J[Shared pattern under SplatterContainer; enforce cap]
    J --> K[Destroy projectile]
    C --> L[Expiry or travel-distance cleanup]
```

`GameSession` owns round state. `GameRoundClock` calculates deadlines and pause budgets. `GameScore` and `ComboTracker` own scoring state; events update `RoundUI`. Each projectile records its launch round ID so old impacts cannot award points in a new round. Pause is a separate state that preserves current-round projectiles while blocking awards.

The runtime UI is created by `RoundUI`; not every UI element is a saved scene object visible before Play Mode. `SplatterContainer` and generated materials/textures are also managed at runtime.

## 7. File map

These are the principal files involved in our work, including original scripts that were extended. This is a functional map, not a claim that every file or unrelated Git change was created by this conversation.

### Gameplay and aiming

| File | Responsibility |
| --- | --- |
| [ProjectileLauncher.cs](../Assets/Scripts/ProjectileLauncher.cs) | Pointer input, UI/safe-area/cooldown gates, camera raycast, spawn and Rigidbody impulse. |
| [ProjectileAim.cs](../Assets/Scripts/ProjectileAim.cs) | Shallow ballistic launch-direction calculation and unreachable-target fallback support. |
| [TouchGestureGate.cs](../Assets/Scripts/TouchGestureGate.cs) | One-attempt-per-gesture state independent of scene/UI code. |
| [TomatoImpact.cs](../Assets/Scripts/TomatoImpact.cs) | First collision, round ownership, score/miss notification, SFX/haptic/visual calls, splatter creation and lifetime cleanup. |
| [TomatoProjectile.prefab](../Assets/_Project/Prefabs/Projectiles/TomatoProjectile.prefab) | Existing projectile setup and serialized cleanup limits. |

### Splatter generation and containment

| File | Responsibility |
| --- | --- |
| [TomatoSplatterEffect.cs](../Assets/Scripts/TomatoSplatterEffect.cs) | Four-pattern cache, procedural RGBA texture generation, appearance/size/rotation, hierarchy, cap and reset. |
| [SplatterPlacement.cs](../Assets/Scripts/SplatterPlacement.cs) | Supported rectangle/box bounds, resolved placement normals, clipped mesh/UV generation and Editor diagnostics. |
| [RectangularSplatterSurface.cs](../Assets/Scripts/RectangularSplatterSurface.cs) | Explicit photo bounds in local XY coordinates. |
| [SplatterContainerCleanup.cs](../Assets/Scripts/SplatterContainerCleanup.cs) | Ownership/destruction of generated materials/textures and static-cache cleanup. |
| [SplatterMeshCleanup.cs](../Assets/Scripts/SplatterMeshCleanup.cs) | Destruction of a splatter's owned clipped mesh. Interior splatters reuse the built-in quad. |
| [M_TomatoSplatterTemplate.mat](../Assets/_Project/Materials/M_TomatoSplatterTemplate.mat) | Transparent URP template and explicit scene/build shader dependency. |

### Game loop, UI and feedback

| File | Responsibility |
| --- | --- |
| [GameSession.cs](../Assets/Scripts/GameSession.cs) | Round lifecycle, final score, startup pattern preparation, pause/time-scale ownership and retry cleanup. |
| [GameRoundClock.cs](../Assets/Scripts/GameRoundClock.cs) | Pure state/deadline model and round identity. |
| [GameScore.cs](../Assets/Scripts/GameScore.cs) | Score totals, hit gates, combo coordination and feedback events. |
| [ScoreTarget.cs](../Assets/Scripts/ScoreTarget.cs) | Explicit score-bearing collider, configured on PhotoSurface. |
| [ComboTracker.cs](../Assets/Scripts/ComboTracker.cs) | Hit window, streak, tier/cap and reset calculation. |
| [RoundUI.cs](../Assets/Scripts/RoundUI.cs) | Runtime canvas/HUD/menus, six popup slots, safe-area layout, tutorial, settings and Back/exit flow. |
| [GameSettings.cs](../Assets/Scripts/GameSettings.cs) | PlayerPrefs, audio settings, tutorial flag, reduced motion and deferred volume persistence. |
| [GameAudio.cs](../Assets/Scripts/GameAudio.cs) | Four reusable audio voices, levels, master volume, sound/session gates. |
| [GameHaptics.cs](../Assets/Scripts/GameHaptics.cs) | Android vibration support, throttling, cancellation and JNI resource cleanup. |
| [PhotoHitFeedback.cs](../Assets/Scripts/PhotoHitFeedback.cs) | Bounded brightness pulse through a MaterialPropertyBlock, restoration and reduced-motion handling. |
| `Assets/_Project/Audio/TomatoThrow.wav`, `TomatoImpact.wav`, `TomatoPhotoHit.wav` | Three generated, replaceable mono sound effects and their import metadata. |

### Scene, settings, tools and documentation

| File | Responsibility / change |
| --- | --- |
| [GameScene.unity](../Assets/_Project/Scenes/GameScene.unity) | Existing room/target retained; gameplay, score, feedback, settings, clipping and material references wired. |
| [EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset) | Playable build entry scene. |
| [ProjectSettings.asset](../ProjectSettings/ProjectSettings.asset) | Input backend and Android application identifier; existing landscape/Android configuration retained. |
| [AndroidHapticsBuild.cs](../Assets/Editor/AndroidHapticsBuild.cs) | Idempotent VIBRATE insertion into Unity's generated Android manifest without replacing launcher/activity settings. |
| [SplatProjectTools.cs](../Assets/Editor/SplatProjectTools.cs) | Tools → Splat validation and development build, native preview checks, local request/status/report files. |
| [GameplayChecks.cs](../Tests/GameplayChecks.cs) | Regression assertions using production helper source and compiled code/assets. |
| [RunChecks.ps1](../Tests/RunChecks.ps1) | Compile Editor/Android branches and run checks with the installed Unity toolchain. |
| [VerifyAndroidBuild.ps1](../Tests/VerifyAndroidBuild.ps1) | APK badging, permission, ARM64 and signature checks; SHA-256 report. |
| [DEVELOPMENT_PROGRESS.md](DEVELOPMENT_PROGRESS.md) | Detailed chronological implementation/debugging history and milestone evidence. |
| [FINAL_HANDOFF.md](FINAL_HANDOFF.md) | Final batch changes, build/use instructions and release gates. |
| [QA_CHECKLIST.md](QA_CHECKLIST.md) | Editor/phone regression, profiling and production-review checklist. |

Unity scripts/assets have associated `.meta` files; keep those with their assets when moving or sharing files. Existing room/photo materials, Mobile URP settings, input assets and package files can have pre-existing workspace changes; the functional list above must not be used as a clean Git attribution diff.

## 8. Current configuration and tuning points

Values below come from saved scene/prefab settings or current script defaults where an override is absent. They are intended for analysis; this documentation task does not change them.

| Setting | Value | Where to inspect/change |
| --- | --- | --- |
| Round duration | 45 seconds | Gameplay → GameSession in GameScene. |
| Base photo award | 10 points | PhotoSurface → ScoreTarget. |
| Combo window / tier size / cap | 3 seconds / 3 hits / x3 | Gameplay → GameScore. |
| Throw force / spawn distance / aim distance | 12 impulse units / 0.7 m / 30 m | Camera launcher → ProjectileLauncher. Force is not the same as speed; Rigidbody mass affects launch speed. |
| Throw cooldown | 0.15 seconds | ProjectileLauncher; 0 disables throttling. |
| Gravity compensation | Enabled by default | ProjectileLauncher. |
| Miss cleanup | 8 gameplay seconds / 60 m from spawn | TomatoProjectile prefab → TomatoImpact. |
| Splatter cap / variants | 40 / 4 | Constants in TomatoSplatterEffect. |
| Generated texture dimensions | 256 × 256, RGBA32, no mipmaps | TomatoSplatterEffect generator. CPU copies are released after upload. |
| Surface offset | 0.003 m | TomatoSplatterEffect constant. |
| Size mapping | Relative collision speed 5–60 maps to 0.65–1.25 world-size scale; additional 0.9–1.1 variation | TomatoSplatterEffect. |
| Explicit photo bounds | Local center (0,0), size (1,1) | PhotoSurface → RectangularSplatterSurface; transformed with the object. |
| Photo pulse | 0.14 seconds / 25% brightness boost | PhotoSurface → PhotoHitFeedback. |
| Popup capacity / duration / rise | 6 / 0.7 seconds / 55 UI units | RoundUI; reduced motion removes rise. |
| Audio voice count / headroom | 4 / 0.7 | GameAudio constants; clip gains also configurable. |
| Default sound / vibration / reduced motion | On / off / off | GameSettings defaults, overridden by saved preferences. |
| Default master volume | 0.8 | GameSettings; slider preference persists. |
| Volume-save debounce | 0.5 unscaled seconds | GameSettings; flushes on disable/background/quit. |
| Haptic pulse / cooldown | 25 ms / 0.25 seconds | Gameplay → GameHaptics; user opt-in required. |

Persistent keys are `Splat.Settings.SoundEnabled`, `Splat.Settings.VibrationEnabled`, `Splat.Settings.TutorialSeen`, `Splat.Settings.ReducedMotion`, and `Splat.Settings.MasterVolume`. These store preferences, not a leaderboard or saved round. Existing saved preferences can make defaults appear different during testing.

## 9. Verification ledger

| Evidence | Recorded result | What it does not prove |
| --- | --- | --- |
| User PC reports | Confirmed successive milestones through responsive UI/input blocking, including appearance, containment, scoring, rounds, audio, pause and tutorial. | The final batch's full visual behavior, physical touch, native Back, phone audio/haptics, device FPS or long-term memory. |
| Runtime/tool compilation | Runtime sources compiled for Editor and Android conditional branches; Editor tools compiled against the installed Unity module. | Correct behavior in every scene/lifecycle path. |
| Automated regression runner | **1,360 passing assertions**. Timing/deadline and 100 pause/retry cycles; combos; gesture policy; deterministic ballistic cases; UI bounds; WAV data; manifest merge idempotence. | Rendered UI, actual mobile input delivery, phone hardware or sustained gameplay profiling. The aiming suite tries 500 deterministic cases; assertions validate the solvable cases. |
| Native Unity preview checks | **34 passed, zero errors** in the saved validation/build report. Includes missing-script/reference checks, scoring, clipping, material dependency, pulse/restoration and generated texture behavior. | A Play Mode session or installed player test. |
| Runtime source/metadata audit | No UnityEditor/AssetDatabase/EditorApplication references found in gameplay scripts; script `.meta` files present. | Absence of every potential runtime exception. |
| Android build | Actual Unity Android development build **Succeeded**. | Device installation, gameplay correctness or store acceptance. |
| Packaged APK checks | Package ID, minimum API, ARM64, VIBRATE, valid signature and debug certificate passed. | Appropriate production permissions, licensed artwork or production signing. |
| Device availability | ADB reported no attached phone during the implementation session. | There is no recorded physical-device result. |

Saved reports are under `Builds/Validation/`: `Checks.json`, `UnityValidation.json`, `AndroidBuild.json`, `ApkVerification.json`, `ApkBadging.txt`, `ApkPermissions.txt`, and `ApkCertificate.txt`. Build/report outputs are ignored by Git; preserve them separately if sharing an evidence snapshot. Timestamps inside JSON are UTC; the recorded APK verification at 19:41 UTC on 12 November corresponds to **01:11 IST on 13 November 2026**.

### Performance observations and limits

- Four generated textures contain **1 MiB** of raw RGBA pixels in total. Unity's native memory measurement reported **2,100,864 bytes** including overhead for the four textures.
- One native Editor validation measured four-pattern generation at **347.8569 ms**. This is startup work in Ready, not a per-impact operation.
- Bulk upload was checked against per-pixel RGBA32 conversion with a maximum difference of one channel unit.
- Four material/texture variants, six popup labels, four audio voices and the 40-splatter queue bound those resource categories. Bounded counts alone do not demonstrate stable total memory or a frame-rate target.
- No measured Android FPS, GC allocation budget, draw-call/overdraw baseline, physics budget or sustained-memory result is available. No device performance improvement percentage is claimed.

## 10. Android artifact and configuration

| Item | Recorded value |
| --- | --- |
| APK | `Builds/Android/SplashMates-Development.apk` |
| Build type | Development, debugging enabled, Android Debug signature. |
| File size | 108,738,239 bytes, approximately 103.7 MiB. |
| Application ID | `com.asnaugames.splashmates` |
| Version / code | 0.1.0 / 1. |
| Backend / architecture | IL2CPP / ARM64 (`arm64-v8a`). |
| Minimum / packaged target SDK | API 26 / API 36. Target selection in project settings is automatic. |
| Orientation | Landscape Left configuration; packaged launcher declares landscape. |
| Build entry | `Assets/_Project/Scenes/GameScene.unity`. |
| SHA-256 | `69D0265DE5EAAEAD73B851B31C855471C07A6DD9E41D9ED21E24FE90E30EF2B2` |

Final APK permission inspection found VIBRATE, INTERNET, ACCESS_NETWORK_STATE, BILLING and `com.asnaugames.splashmates.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`. The existing Unity IAP package contributes billing capability; no purchase flow was implemented in this work. Existing AI/IAP-related packages were retained. Their inclusion warrants a dependency/permission/build-size review before production; this report does not claim the app performs purchases or that every installed module is actively used by gameplay.

## 11. How to reproduce checks

1. Open the project in Unity 6000.6.8f1 and let imports finish. Accept a restart if requested for input configuration.
2. Open GameScene. Follow [QA_CHECKLIST.md](QA_CHECKLIST.md) for the detailed manual PC checks, then repeat on Android.
3. Leave Play Mode and select **Tools → Splat → Validate saved project**. Inspect the Console and `Builds/Validation/UnityValidation.json`.
4. Run the source/helper regression runner from the project folder:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File Tests/RunChecks.ps1
   ```

5. Build using **Tools → Splat → Build development APK**. It uses the existing project/scene and does not create a production signing configuration. It refuses configured custom-keystore signing rather than changing it.
6. After a successful build, verify the artifact:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File Tests/VerifyAndroidBuild.ps1
   ```

The script policy option applies to that PowerShell process, not the system policy. Scripts use the installed Unity toolchain; an alternative installation can be supplied with `-UnityEditorPath`. Native preview validation does not save or close the user's working scene. APK checks do not install or launch the player.

## 12. Remaining work and analysis priorities

| Priority | Work | Completion evidence needed |
| --- | --- | --- |
| 1 | Test the final batch in PC Play Mode. | Volume/reduced-motion persistence and appearance, menus/exit, input filtering, rounds and Console checks from the QA checklist. |
| 2 | Test the APK on a representative Android phone. | Touch/multitouch, photo-edge containment, UI, Back, vibration/audio, safe areas, background/resume and repeated rounds. |
| 3 | Establish an intended minimum device and performance budget. | Agree FPS/memory targets, collect Profiler CPU/GC/rendering/physics and memory data; inspect startup `Splat.GeneratePattern` marker. |
| 4 | Verify lifecycle/resource stability. | Scene unload/reload and long-session material/texture/mesh/projectile counts, settled memory and device logs. |
| 5 | Review release content/configuration. | Final icon/artwork, rights to the user-supplied photo and all assets/packages, application ID/title/version, permissions and retained dependencies. |
| 6 | Prepare the production release after QA. | Secure owner-managed signing, explicit release approval, production artifact verification and any distribution requirements. |

The current icon configuration still needs owner review. Audio is generated placeholder content and can be replaced. Android visual/readability checks are particularly important because the final input/accessibility batch has not been manually accepted yet. The APK is intended for development testing.

Optional work remains deliberately deferred: variable throw-strength UX, projectile pooling without measured need, extra/moving targets, multiple rooms/progression, cosmetics, leaderboards, achievements, analytics and more elaborate splatter shaders/decals. The roadmap marks these as conditional or future work, rather than requirements for this first playable release.

## 13. Reading order

Use this document for the complete overview and analysis. Use [FINAL_HANDOFF.md](FINAL_HANDOFF.md) for the final implementation/build handoff, [QA_CHECKLIST.md](QA_CHECKLIST.md) for test execution, and [DEVELOPMENT_PROGRESS.md](DEVELOPMENT_PROGRESS.md) for the detailed history of changes, intermediate mistakes, corrections and user confirmations. Historical entries describe evidence available at that time; the current consolidated evidence above supersedes older “pending” statements where later checks exist.
