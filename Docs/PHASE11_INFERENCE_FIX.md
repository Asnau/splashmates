# Phase 11: recycled bitmap inference failure

23 November 2026. This fixes a confirmed image-ownership error in the previous photo-fixes build. Physical S24 FE acceptance remains required.

## Confirmed cause

The old `OfflineFaceBridge.detect` constructed a MediaPipe `MPImage` directly from a retained input bitmap and closed that wrapper after `engine.detect`. Inspection of the already bundled MediaPipe Tasks Core 0.10.32 bytecode confirms that `BitmapImageBuilder` retains the supplied bitmap without copying, and `BitmapImageContainer.close` calls `Bitmap.recycle`.

This invalidated the full-image bitmap before retry crops could read it. It also invalidated the final face bitmap before the result preview was compressed. Exceptions from those later operations were reported as `NativeInferenceFailed`, whose UI message was "Local face inference failed." Detection may already have succeeded when that message appeared. The issue was in application ownership, not evidence that the selected photograph lacked a face.

## Changes

- New Android `OfflineFaceInput.java` gives MediaPipe an independent ARGB_8888 copy for each synchronous detection. Closing the SDK image releases only that temporary copy. The worker still owns and releases the original full-image and final face-crop bitmaps. Only one temporary inference copy exists at a time; existing bounded dimensions and maximum seven-call search remain.
- `OfflineFaceBridge.java` uses the ownership wrapper and distinguishes full-image detection, retry detection, detailed-crop detection and result encoding. Unexpected exceptions return a fixed stage plus exception class. Android log tag: `SplashMatesLocalFace`. No exception messages, stack traces, photo pixels, file paths or URIs are logged by these diagnostics.
- `OfflineFaceMeasurements.cs` and `OfflineFacePrototypeUI.cs` show the sanitized diagnostic reference. Unknown stages and malformed/oversized type names are discarded. Older callbacks without diagnostics still work. Creator caption: **Photo fixes 2**.
- `OfflineAvatarBuild.cs` and `VerifyOfflineFaceBuild.ps1` add a separate inference-fix APK and verify the new code markers. Previous APKs are retained.
- `OfflineFaceInputChecks.java`, its minimal Android bitmap ownership fixture and `RunOfflineFaceInputChecks.ps1` exercise the actual cached MediaPipe image classes. `OfflineFaceChecks.cs` adds safe-diagnostic tests.

Gameplay, rendering geometry, avatar saves, models, package dependencies, permissions, controls and animations are unchanged by this follow-up. No downloads were performed.

## Tests and limits

- **Passed: 40 ownership checks.** The harness reproduces the old premature recycle with the real cached MediaPipe image classes, then confirms seven copied-input lifecycles preserve source pixels, release temporary copies, handle an inference exception and reject missing/recycled inputs. The Android bitmap is a JVM fixture: this is not native phone inference or codec validation.
- **Passed: 1,867,582 gameplay assertions and 31 offline guards**, including five new diagnostic validation checks. Editor and Android runtime C# plus Editor tools compile.
- Android build and package results are recorded separately in `Builds/Phase11_InferenceFix`; consult `ApkVerification.json` for the final APK hash and `AndroidBuild.log` for the actual build outcome.
- Actual S24 FE processing, photo resemblance, crop recovery rates, Android decoding and device memory/latency still require testing. The approximate head fitting limitations documented in `PHASE11_PHOTO_FIXES.md` remain.

## Phone verification

The APK build succeeded with zero errors. Package checks passed for signing identity, ARM64/API 26, native alignment, model hash, offline permissions and packaged ownership/diagnostic markers. Output: [SplashMates-InferenceFix.apk](../Builds/Android/SplashMates-InferenceFix.apk), 61,427,495 bytes (58.6 MiB). SHA-256: `EF6AB554BD5E15706BE609ADEBB605B20B15F2D817F749913844832B09E5E4DD`. It uses the existing Android debug signing identity and omits development overlays. Successful packaging does not replace the phone tests below.

1. Install `Builds/Android/SplashMates-InferenceFix.apk` over the previous build. Keep existing app data; uninstalling would remove local saves. Confirm the creator caption says **Photo fixes 2**.
2. Use airplane mode and a locally stored, authorized, clear single-person JPEG/PNG. Open Avatar Creator, choose **Create face**, confirm permission, select the photo and generate.
3. Retry the same photo that previously failed. Then try a clear portrait and a full-body photo. Confirm the result reaches the face preview and remains visible when cycling diagnostic views.
4. Test Clear/cancel, select another photo and repeat generation several times. Save/use and reopen the app to check the saved avatar. Legacy saved fits retain their old revision until regenerated from a selected photo.
5. If a failure persists, record its exact message and **Diagnostic** line, for example `detect-crop/IllegalArgumentException`. That identifies the failing stage without sharing the photograph. A `NoFaceAfterRetry`, retry-time-budget or crop-validation result is a distinct outcome and should not be described as the same recycled-bitmap bug.
6. Verify a round, pause/resume and retry still work. No Inspector changes are required.
