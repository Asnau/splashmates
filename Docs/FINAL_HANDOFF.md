# SplashMates first-release implementation handoff

> **Current offline batch:** [PHASE10_OFFLINE_HANDOFF.md](PHASE10_OFFLINE_HANDOFF.md) covers 3D avatar movement, arcade artwork, creator preview, final development APK and the current test limits. Earlier artifact/test records below are historical.


> **Latest implementation:** [PHASE9_REMAINDER_HANDOFF.md](PHASE9_REMAINDER_HANDOFF.md) covers the dynamic targets and prepared generic avatar. Older build/test numbers below are historical; consult that handoff for the latest artifact and outstanding acceptance checks.

> **Later work:** [PHASE9_1_HANDOFF.md](PHASE9_1_HANDOFF.md) documents the moving target implementation and its pending native/Play Mode checks. The APK and 34 native checks described below **predate Phase 9.1**; that APK does not include the moving target.

For a review of **all work across the project**, including the starting baseline, fixes, runtime flow, file map, configuration, verification ledger and analysis priorities, see [PROJECT_REVIEW.md](PROJECT_REVIEW.md).

The remaining first-release code is implemented in the existing project. The user's latest request authorized completing the remaining work together, superseding the attached plan's stop-after-each-task workflow. Optional future features in that plan remain backlog. Physical-device QA and production release approval remain outstanding.

## Play the game

1. Open this project in Unity **6000.6.8f1**. Allow imports to finish; accept a restart if Unity requests it for the input-backend change.
2. Open `Assets/_Project/Scenes/GameScene.unity`, then press Play.
3. Close the first-play instructions (or open Help to replay them), then choose Start. Click the photo to aim and throw; Android uses the first touch in a gesture.
4. Play a 45-second round. Photo hits score; misses break the combo. Results offers Retry.
5. Pause to adjust Sound, Vibration, Reduced motion, and Volume. Escape pauses/resumes; at the start/results screen it opens the exit confirmation. Exit logs a message in the Editor; it quits in the Android player.

The accepted room, photo, projectile physics, photo/frame clipping, splatter appearance, impact sizing, and 40-splatter limit are retained.

## Completed in this batch

| Files | Change and purpose |
| --- | --- |
| `Assets/Scripts/ProjectileLauncher.cs`, `TouchGestureGate.cs` | Use the installed Input System for mouse/touch. Allow one throw attempt per touch gesture, reject UI/safe-area taps, suppress duplicate mobile mouse input, and reset gesture state on disable/background. |
| `Assets/Scripts/RoundUI.cs` | Add volume slider, reduced-motion preference, Back/Escape navigation and exit confirmation; fit the expanded menu within the safe area and retain fresh UI raycast blocking. |
| `Assets/Scripts/GameSettings.cs`, `GameAudio.cs`, `PhotoHitFeedback.cs` | Persist and apply master volume and reduced motion. Debounce slider saves and flush on background/exit. Reduced motion removes photo/HUD pulses and rising popup movement. |
| `Assets/Scripts/GameSession.cs`, `TomatoSplatterEffect.cs`, `TomatoImpact.cs` | Prepare four shared patterns before the first throw, upload pixels in one operation, skip zero-coverage blob work, add a generation profiler marker, and restrict impact debug logging to the Editor. |
| `Assets/_Project/Materials/M_TomatoSplatterTemplate.mat` | Explicit transparent URP material dependency so player builds retain the splatter shader variant. Runtime patterns clone this template. |
| `Assets/_Project/Scenes/GameScene.unity` | Wire template/settings references without rebuilding the scene. |
| `ProjectSettings/ProjectSettings.asset`, `EditorBuildSettings.asset` | Select the installed Input System backend; make GameScene the build entry; set Android ID to `com.asnaugames.splashmates`. Existing landscape orientation and Mobile URP profile are preserved. |
| `Assets/Editor/SplatProjectTools.cs` | Add saved-scene/native validation and a development APK builder under **Tools > Splat**. Uses preview scenes without saving or closing the user's scene; refuses custom release signing. |
| `Tests/GameplayChecks.cs`, `Tests/RunChecks.ps1` | Repeatable source compilation and regression checks against installed Unity assemblies. |
| `Tests/VerifyAndroidBuild.ps1` | Verify the completed APK's identity, minimum SDK, ARM64, vibration permission and debug signature using the installed SDK. |
| `Docs/QA_CHECKLIST.md`, `Docs/DEVELOPMENT_PROGRESS.md` | Concrete verification steps, evidence, and remaining release gates. |

New Unity assets also include their `.meta` files. No new packages were installed. Existing unrelated workspace changes and packages were preserved.

## Verification evidence

- All runtime scripts compiled for both Editor and Android conditional branches; Editor tools compiled against the installed Unity Android module.
- A source audit found no UnityEditor/AssetDatabase/EditorApplication references in runtime scripts; every gameplay/Editor script has a `.meta` file.
- **1,360 assertions passed**: timing/deadlines, 100 repeated pause/retry rounds, combo resets, gesture policy, 500 deterministic aiming cases, menu/popup bounds, generated WAV data, and idempotent Android manifest permission merging. These are code/asset tests, not rendered UI or physical input tests.
- **34 native Unity Editor preview checks passed, zero errors**: saved-scene references, photo-only scoring, build entry, transparent material, box/photo clipping, score behavior, photo pulse/restoration, texture upload equivalence, and four non-readable 256-square generated textures.
- Native Editor pattern generation was measured at approximately **348 ms for four patterns** in one validation run; approximately **2.00 MiB** native texture memory was reported, including Unity overhead. This is an Editor measurement, not an Android frame-rate result. Generation now occurs on initial session preparation.
- Previous features through responsive UI were accepted by the user's PC testing. The newly added batch still requires the visual/device checklist below.
- ADB found **no connected Android device**. No physical-device FPS, latency, haptics, lifecycle, or memory-stability result is claimed.

The actual Unity Android development build **succeeded**. Its artifact is `Builds/Android/SplashMates-Development.apk` (**108,738,239 bytes**, approximately 103.7 MiB). Packaged checks passed for application ID, minimum API 26, ARM64 code, VIBRATE permission, valid signature, and the Android Debug certificate. The packaged target SDK is **36**, version **0.1.0/build 1**. This is a development APK for testing, not a production release.

SHA-256: `69D0265DE5EAAEAD73B851B31C855471C07A6DD9E41D9ED21E24FE90E30EF2B2`.

Machine-readable reports live in ignored `Builds/Validation/Checks.json`, `UnityValidation.json`, `AndroidBuild.json`, and `ApkVerification.json`. Reports describe build/preview/code checks separately from installed-device tests.

## Repeat checks and build

With Unity imports complete, run from the project folder:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/RunChecks.ps1
```

This process-only policy option does not change Windows policy. An alternative Unity install location can be supplied with `-UnityEditorPath ".../Editor"`.

In Unity, leave Play Mode and select **Tools > Splat > Validate saved project**, then **Tools > Splat > Build development APK**. The builder uses GameScene and development/debug signing; it does not provide a production keystore or publish anything. Full Android Build Support, SDK, NDK, and OpenJDK must be installed for this Unity version. Check `Builds/Validation/EditorStatus.txt` and the Console for completion.

After a successful build, run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/VerifyAndroidBuild.ps1`. This writes `Builds/Validation/ApkVerification.json`, packaged permission/badging reports, certificate details and a SHA-256 digest. It does not install or launch the game.

Current configuration: ARM64, IL2CPP, minimum Android API 26, automatic installed target SDK (36 on this PC), landscape left, version 0.1.0/build 1. Package ID should be reviewed before publishing because changing it later creates a different Android application.

## Remaining release gates

Follow `Docs/QA_CHECKLIST.md` on a representative phone. Device results must guide any changes to quality tiers, resolution, shadows, batching, or projectile pooling; no measured device bottleneck currently justifies those changes.

The owner must review the app icon/store artwork (currently default icon configuration), rights to the supplied photograph, and all asset/package licenses; provide production signing; and approve the production artifact. Existing AI/IAP-related packages were preserved and warrant a release dependency review. The final development APK includes VIBRATE, INTERNET, ACCESS_NETWORK_STATE, BILLING and the application's generated dynamic-receiver permission. In particular, the existing IAP package contributes BILLING; this batch did not implement purchases. Review those dependencies/permissions before production. Release publishing, analytics, leaderboards, moving targets, additional rooms, cosmetics, and elaborate decal shaders were not added.
