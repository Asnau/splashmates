# Phase 11 offline landmark prototype

Historical milestone report. The owner subsequently reported 478 landmarks and 86 ms native inference on the S24 FE. The subsequent geometry, customization and local-avatar implementation is documented in [SplashMates offline avatar implementation](PHASE11_OFFLINE_AVATAR_HANDOFF.md); full phone acceptance and likeness review remain pending there.

22 November 2026, Asia/Calcutta. Scope: **11.1B implemented; physical-device acceptance pending**, following approval of the offline feasibility report and explicit approval to download the Google model/Android SDK. Owner's test phone: Samsung S24 FE; actual Android version/RAM and physical testing remain unrecorded.

## Current behavior

Avatar Creator now includes **Photo prototype**. It opens a separate page within the existing modal and leaves Full body, Face, orbit, zoom, Use avatar, Back and the generic avatar available.

On Android, the player confirms permission to process the subject's photo locally, chooses a JPEG/PNG through the system picker, sees an oriented local preview, and presses **Measure face**. MediaPipe performs real still-image CPU inference with the bundled model. A successful single-face result is validated and summarized as 478 landmarks, normalized facial proportions and measured native elapsed time. This elapsed time includes task setup; it is not total picker/decode time.

**This does not generate a personalized 3D head.** No photo is applied to the generic avatar, no likeness claim is made, and no geometry/customization/gameplay replacement from Phase11.1C–E is implemented.

The system rejects missing/multiple faces, invalid model coordinates, unreliable face size and unsupported/oversized input. It limits encoded input to10MiB,20MP and8192 pixels per side, downsamples before full decode, corrects rotation/mirroring and re-encodes only a small in-memory preview. No original gallery file is modified.

Clear/cancel, revoking authorization, Back, closing Creator and backgrounding after preview invalidate the operation and release the image. Cancellation cannot forcibly interrupt an already-running native inference; its result is ignored and resources are closed afterward. A selected image is never uploaded or written by this feature. After measurements, the image and raw results are released; only the readable summary remains until Clear/Back.

An OS system picker can expose cloud-backed items. For airplane-mode testing choose an image already downloaded to the phone. External picker availability is distinct from the game's offline processing.

## Files and dependencies

| File or group | Why |
| --- | --- |
| Assets/Scripts/AvatarPreviewUI.cs | Adds Photo prototype and routes Back to the existing3D Creator; reuses its camera/RenderTexture and disables hidden preview rendering. |
| OfflineFacePrototypeUI.cs | Consent, local preview, stages, real-result display, timeout/cancellation and bounded callback handling. |
| OfflineFaceReceiver.cs / Assets/link.xml | Private operation-scoped JNI callback target and explicit IL2CPP preservation. |
| OfflineFaceMeasurements.cs | Pure result validation, normalized ratios and late-result operation tokens. |
| Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/ | Minimal native picker Activity, bounded decoder/EXIF handling, worker-thread MediaPipe inference and resource cleanup. Does not replace Unity's Activity. |
| Assets/Editor/OfflineFaceAndroidBuild.cs | Verifies exact model hash and edits only generated manifests: remove network/broad-gallery permissions, preserve activity/haptics, disable backup. Ensures the task model is stored uncompressed in the final app. |
| ProjectSettings/ProjectSettings.asset | submitAnalytics1 ->0 only. Android minimum remains26; original camera/scene/prefabs/physics/scoring remain unchanged. |
| Assets/StreamingAssets/ThirdParty/MediaPipe/ | Original Apache license, source manifest/hash and attribution notice. |
| Tests/OfflineFaceChecks.cs | Pure measurement, cancellation/stale results and idempotent generated-manifest checks. |
| Tests/OfflineImageRulesChecks.java | Executes the real Java header, dimension/overflow and downsampling rules on synthetic inputs. Android codec/inference is separate. |
| Tests/RunChecks.ps1 | Retains prior suite and compiles/runs the new C# checks. |
| Tests/VerifyOfflineFaceBuild.ps1 | Checks the actual handoff APK, model hash/storage, private Activity, callback retention, permissions, ABI, licenses and signature. |
| Assets/Editor/OfflineFacePrototypeChecks.cs | Isolated native Play Mode UI/authorization/Back/resource tests using synthetic fixtures; Android build and prior native regression entry point. |

New Unity assets retain their metadata/GUIDs. Existing unrelated Git changes are preserved. Before-files and source hashes are under Builds/Phase11_1B/Before. Existing source projectile/splatter/movement/score/session/audio/haptics and generic assets are unchanged.

Android dependencies: **MediaPipe Tasks Vision0.10.32**, its normal Android dependencies, and **AndroidX ExifInterface1.4.2** for consistent JPEG/PNG orientation on supported Android versions. No new Unity package or second neural runtime was installed. MediaPipe and ExifInterface use Apache2.0; model/code sources are recorded separately in SOURCE_MANIFEST.json. Transitive notices remain relevant if this private build is later distributed.

Approved model: Google's FaceLandmarker float16/version1, **3,758,596 bytes**, SHA256 **64184E229B263107BC2B804C6625DB1341FF2BB731874B0BCC2FE6544E0BC9FF**. Original pinned SDK AAR:19,656,750 bytes, SHA256 D6E69475707D07A24478E9FF00C437C48C9A834FFB04D4E6E0BA907DEFA87777.

Artifact inspection found SDK minimum API24 and ARM64 ELF load-segment alignment16384. The compiled library manifest preserves this game's minimum API26. This resolves the pinned-artifact question from11.1A; it does not guarantee every future MediaPipe version supports API26. No latest.release dependency is used.

## Validation ledger

- Runtime scripts compiled for both Editor and Android branches; Editor tools compiled.
- Existing source/helper/asset suite: **1,867,582 assertions passed**.
- New C# helper/manifest tests: **26 passed**.
- Real pure Java image-rule checks: **70 passed**.
- Actual JNI bridge/picker/MediaPipe Java compilation and library manifest processing: **passed**, Gradle8 tasks,39 seconds. This proves API/type/build compatibility, not successful inference on a phone.
- Isolated Unity Play Mode Creator tests: **11 passed, zero errors**, using synthetic nonpersonal image/numeric fixtures. Tests cover old Creator, prototype entry, no fake Editor picker, local texture ownership, authorization revocation, stale callbacks, multiple-face rejection and Back/camera restoration.
- First Android build: **failed** during native C++ compilation with allocation and no-space errors. Only obsolete Il2CppBackup and old il2cppOutput/build directories inside the disposable project's generated Bee cache were cleared. Source/user Editor files were untouched. Retry evidence is retained separately.
- Subsequent attempts exposed a debug-symbol copy space limit and a managed-linker memory limit. Both were resolved by recovering the generated build steps with two workers, lowering .NET memory overhead and building without the graphical test scene. Final **Unity Android development build succeeded**; clean Gradle packaging also **succeeded in53seconds**. Earlier failed logs remain available.
- Final native regressions: **21 arena checks,23 real-projectile/gameplay checks and57 project checks passed**, zero test errors. Fresh reports are copied into Builds/Phase11_1B.
- Final APK verification **passed**: ARM64 only, minimum API26/target36, exact uncompressed Google model hash, private picker Activity, backup disabled, IL2CPP callback/type names retained, original Rocketbox notice, MediaPipe notices and valid debug signature. **No INTERNET, ACCESS_NETWORK_STATE or broad-gallery permission is present.** Existing BILLING and VIBRATE remain. The signing certificate matches the previous development APK.
- Physical S24 FE local picker, face inference, airplane mode, cancellation/codec cases, memory, latency, thermal and touch behavior: **not tested**. Only an emulator was found in the connected-device check; no personal photos were processed.

Evidence lives in Builds/Phase11_1B; the reused disposable project is Builds/Phase9_Remainder/NativeProject. Android package validation must check the actual final APK's model hash, SDK/native libraries, permissions, activity and licenses. Build success alone is not feature acceptance.

Initial compilation also caught an obsolete Unity GetInstanceID call and unavailable Preserve attribute references. Receiver naming now uses Guid and stripping protection uses link.xml. Final Editor/Android compilation passed. The logs can contain existing package/licensing/SDK warnings; zero test errors does not mean a completely warning-free Editor.

## Development APK

[SplashMates offline landmark prototype](../Builds/Android/SplashMates-OfflineLandmarks-Development.apk), **121,766,668 bytes (116.13MiB)**. SHA256: **E89D71909632F9353D8C4D445D7B623FC84D31CCF9C4E2E0EF3DDD697BD45123**.

The older Builds/Android/SplashMates-Development.apk remains unchanged and contains Phase10. Use the newly named APK above for this prototype. The new APK has not been installed on or run on the S24 FE. Current validation covers build/package/native Editor behavior, not Android face inference, likeness or physical performance.

The [captured prototype screen](../Builds/Phase11_1B/Captures/OfflineFacePrototypeUI.png) was inspected in native Unity. It shows the Editor-only explanation; Android enables the actual picker/measurement flow after authorization.

## Unity Editor check

1. Exit Play Mode, select Assets > Refresh, wait for scripts to compile, and open Assets/_Project/Scenes/GameScene.unity.
2. Enter Play Mode. Open Avatar Creator, then Photo prototype.
3. Expect an explanation that selection/inference require Android. The consent/Back/Clear UI is visible, but Choose photo and Measure face are disabled in Editor; there is no simulated success.
4. Back returns to the original Creator. Check Face/Full body/orbit/zoom/Use avatar. Another Back closes it.
5. Start a normal round and confirm throwing, avatar/photo modes, scoring, splatters and pause/retry still behave normally.

No Inspector wiring or camera changes are required. Do not change the original inactive generic prefab or run avatar-preparation tools to enable this prototype.

## S24 FE acceptance steps

Use the **new Phase11 offline-landmarks APK named in the final handoff**; the older Phase10 APK has no Photo prototype.

1. Install the APK on the S24 FE and open SplashMates. If installing over the previous debug build, the signature must match; do not uninstall or erase app data merely to bypass an installation error.
2. Put one authorized, clear front-facing JPEG/PNG in local phone storage. Do not send the photo to Codex or commit it to Git. Record Android version/RAM from Settings > About phone and Device care.
3. Enable airplane mode, then explicitly turn Wi-Fi off as Android can leave it enabled. Cold-launch the game. No model download, account or subscription should be required.
4. Open Avatar Creator > Photo prototype. Tap the local-processing permission bar; an amber square indicates authorization and Choose photo becomes enabled. Choose photo, select the already-local file and return to the game.
5. Expect the correctly oriented local preview. Press Measure face. Expect actual measurement text for478 landmarks and proportions, or a clear rejection. This is not a personalized3D avatar.
6. Clear/cancel and repeat with no face, two faces, a small/distant face, rotated JPEG, PNG and oversized/unsupported input. Verify no crash and that original gallery files are unchanged. Cancel the system picker too.
7. Start measurement then use Clear/Back or background the app. Old callbacks must not restore a cleared image. A native call may finish before cleanup; new measurements must not overwrite a newer selection.
8. Back to the3D Creator, use the included avatar and play a full45-second round. Check movement/dodges/crouch, head/body/leg scoring, pause/retry, sound/haptics and both photo modes.
9. Repeat creation/cancel/Back several times. Record errors as safe UI text only; do not share screenshots containing a private photograph unless explicitly intended. Report whether measurements work and any lag/crash.

If successful, confirm11.1B on the phone. Next is11.1C: prepare an approved realistic head and implement actual geometry fitting/appearance. No FLAME/MICA/DECA weights or assets have been downloaded as part of11.1B.

## Limitations

Private in-memory photographs and landmark arrays are not a saved avatar library. No reconstructed mesh, personalization sliders or avatar save/delete lifecycle exists yet. Clear deletes this prototype's temporary in-memory state, not the gallery original. Relative landmark depth and expression coefficients do not establish identity or metric skull geometry. Android end-to-end and performance remain manual acceptance gates; no photorealism or production-readiness claim is made.

