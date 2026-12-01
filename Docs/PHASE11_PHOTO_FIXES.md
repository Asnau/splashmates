# Phase 11 photo mapping and detection fixes

23 November follow-up: [the inference ownership fix](PHASE11_INFERENCE_FIX.md) corrects premature bitmap recycling in this version. Use the newer **Photo fixes 2** APK and its test instructions when checking that error. The details below describe the original Photo fixes 1 batch.

22 November 2026. This implements the first two corrective stages from `PHASE11_VISUAL_FAILURE_AUDIT.md`: repair the approximate photo renderer and add a bounded native face search with a detailed source crop. The result remains a landmark-driven fit of the included head. It is not a genuine photorealistic identity reconstruction model.

## Renderer changes

New avatars use `rocketbox-photo-head-2`. The previous `rocketbox-mediapipe-head-1` template, mesh and blend shader remain available for existing saves. The new template corrects the horizontal coordinate convention and uses a 53-point planar facial cage. Nineteen anatomical positions were authored against an orthographic render of the licensed generic model; a preparation-time thin-plate warp and triangulation establish continuous correspondence. Runtime mapping uses that prepared cage instead of independent closest points on arbitrary 3D canonical triangles. Both canonical and measured geometry use the same upright normalization convention.

Head/eye/brow regions participate in the corrected mapping, including geometry whose skin weights use eye bones rather than the head bone. The Humanoid skeleton and bind poses are preserved. Unobservable edge-on surface slivers fade out of frontal photo projection using geometric facing and the animated head's photo direction. They use the underlying material rather than stretched photo samples. UV validation records those exclusions explicitly. This is not hidden-side reconstruction.

The new atlas stores straight photo RGB with coverage alpha. Coverage is applied once in the shader. Feather width follows face size; source resampling is bilinear in linear light, and the atlas uses explicit filtering and mipmaps. Pixels outside the face oval retain neutral fill rather than the original background. Skin matching uses a measured reference from the licensed head texture instead of a fixed assumed skin color. Android decoding explicitly requests sRGB.

A fresh diagnostic render also exposed a material binding problem: the original head could receive body/clothing texture patterns. The model importer now reassigns known materials after their names are settled, and the personalized renderer explicitly binds the licensed head and opacity textures. Native checks confirm `m002_body → m002_body_color`, `m002_head → m002_head_color`, and `m002_opacity → m002_opacity_color`. Head/eye materials blend the selected photograph; hair alpha clipping is retained.

The creator has a **View** button cycling through lit, photo-only, shape, UV, mask and original-material views. These are preview diagnostics; saving does not make the game use a diagnostic material. They provide a way to distinguish bad input landmarks/mapping from lighting or original-material contamination. UV colors outside the actual photo mask are not a claim of usable photo coverage.

## Detection and source crop

The existing bundled MediaPipe model and confidence thresholds are retained. Each operation creates one task engine and first scans the oriented full image. If no face landmarks return, it tries up to five overlapping crops with the same engine. Candidate detections are mapped into full-image coordinates and deduplicated. Distinct multiple faces are rejected. Partially clipped tile results are not treated as reliable complete-face candidates.

Search has at most six scans including the initial image, followed by one final landmark pass on the detailed face crop: **seven detection calls maximum**. Retry scanning uses a two-second cooperative budget. No new retry starts after that budget; an in-flight synchronous inference is allowed to return. A budget exhausted before completing the planned scan produces its own error rather than accepting an incompletely checked candidate. Device latency and recovery rates still need measurement.

The active operation retains at most the already bounded compressed input, not a persisted source photo. Once a candidate is found, Android's region decoder retrieves a padded region from the original compressed image using the inverse EXIF transformation. It does not allocate a full 20 MP bitmap just to crop it. That bounded, oriented face region is used for the final landmark pass and the 512-longest-side texture source. Final landmarks and pixels therefore share one crop frame. This recovers original face detail rather than enlarging the original whole-image thumbnail.

Existing 10 MiB, 20 MP, 8192-side and downsample limits remain. Very small source faces, unsupported formats and invalid poses can still fail. Cancellation/operation IDs remain authoritative; worker-owned image buffers are recycled after use. There are no runtime model downloads or uploads.

Messages now distinguish exhausted search, search time budget, failed detailed crop, native inference failure, memory pressure, incomplete callback data and later fitting failure. Missing face-count fields preserve an invalid sentinel rather than becoming a false zero-face result. The creator labels this build **Photo fixes 1** and calls its result an approximate fit.

## Existing saves

Old saves remain readable, selectable and editable. Their pinned template revision selects the legacy resources and shader; the saved atlas/parameters are not silently reinterpreted or deleted. A legacy label explains that choosing the original photo again is necessary to use the corrected mapping. The original photograph was never retained in the avatar save, so it cannot be automatically reprocessed.

Creating a new fit and choosing **Save & use** replaces the one accepted local avatar through the existing atomic save path. Delete and the included-avatar fallback retain their existing behavior. No new Inspector assignments are required; both prepared resource sets ship with the project.

## Files changed and why

| Files | Purpose |
| --- | --- |
| `Assets/Editor/OfflineHeadPreparation.cs`, new `OfflineHeadPreparationV2.cs` | Direct preparation to a separately versioned anatomical cage while keeping the old assets intact. |
| New `Assets/Resources/OfflineHeadTemplateV2.asset`, `OfflineHeadV2.mesh` | Prepared correspondence, coverage, measured reference and texture references; existing mesh budget and rig. |
| `Assets/Scripts/OfflineHeadTemplate.cs`, `OfflineAvatarStore.cs`, `TargetModeController.cs` | Resolve supported template revisions and preserve legacy save selection. |
| `Assets/Scripts/OfflineHeadGeometry.cs` | Validate the photo cage, bake straight alpha, use face-relative feathering and linear-light bilinear sampling. |
| `Assets/Scripts/OfflineAvatarVisual.cs` | Bind correct head/eye textures, animate projection direction, apply measured skin matching, explicit visibility and diagnostic views. |
| `Assets/Resources/OfflineFaceBlend.shader`, new `OfflineFaceBlendLegacy.shader` | Correct blending/color handling, projection visibility, alpha-clipped eye/hair rendering and retained legacy appearance path. |
| `Assets/Editor/RocketboxAssetImport.cs` | Correct final named-material texture assignments without replacing model geometry or skeleton. |
| `Assets/Scripts/OfflineFacePrototypeUI.cs`, `AvatarPreviewUI.cs`, `OfflineFaceMeasurements.cs` | Consume the detailed crop atomically, classify failures, expose preview diagnostics and label legacy fits/build version. |
| Android `OfflineFaceBridge.java`, new `OfflineFaceCropRules.java` | Bounded retry, candidate deduplication, EXIF-aware original-image region decoding, consistent final frame and buffer cleanup. |
| New `Assets/Editor/OfflineFaceCorrectionChecks.cs`, updated `OfflineAvatarChecks.cs` | Check UVs, asymmetric rendering, GPU alpha, sampling, legacy storage and current UI wording; reuse game regressions. |
| `Assets/Editor/OfflineAvatarBuild.cs`, `Tests/VerifyOfflineFaceBuild.ps1` | Produce and verify a separate corrected APK while retaining previous outputs. |
| New `Tests/OfflineFaceCropRulesChecks.java`, `RunOfflineImageChecks.ps1` | Repeatable crop/EXIF/deduplication tests alongside existing Java input guards. |

Gameplay physics, scoring, splatter generation/clipping/attachment/global 40 limit, audio/haptics, round duration, movement policies and gameplay camera code were not changed. No package dependencies or model weights were added.

## Verification

Final evidence belongs in `Builds/Phase11_Fixes/FinalSummary.json`, with individual reports, rendered synthetic fixtures and build/package logs beside it.

- Editor/Android runtime C# and Editor tool compilation: passed.
- Pure gameplay suite: 1,867,582 assertions passed; offline result/operation/manifest guards: 26 passed.
- Java input rules: 70 passed. Crop geometry, all eight EXIF inverse coordinate mappings and candidate deduplication: 44 passed. These are pure geometry/rule tests, not Android codec or inference tests.
- Modified Android bridge: compiled against cached SDK/MediaPipe dependencies with Gradle offline. The final APK build also compiles the complete plugin.
- Native correction suite: 19 passed, including GPU single-coverage alpha in a controlled linear target, asymmetric red-left/blue-right rendering, correct material bindings, no collapsed/flipped UVs in the validated canonical region, malformed cage rejection and legacy atomic save/load.
- Current prepared fixture: 2,335 covered validated triangles, zero collapsed and zero flipped; 3,798 edge-on triangles explicitly excluded by the projection visibility threshold. These counts describe the synthetic canonical fixture and are not a real-photo acceptance score.
- Native existing suites: avatar generation/gameplay 46, photo UI lifecycle 11, arena 21, real-projectile/gameplay 23 and project validation 57 passed.

The native graphics diagnostic initially hit a Direct3D 12 driver crash in the disposable Editor. Retesting with Direct3D 11 passed. Production graphics settings were not changed.

No personal image was used in these checks. Android region decoding/EXIF codec behavior, detection recovery on actual full-body photographs, acceptable photo likeness, memory/latency/thermal behavior and full airplane-mode operation of this new version still require S24 FE verification. Desktop tests and a successful package build cannot establish those results.

## S24 FE test instructions

Installable output: [SplashMates-PhotoFixes.apk](../Builds/Android/SplashMates-PhotoFixes.apk), 61,426,043 bytes (58.6 MiB). SHA-256: `E08A28B841DB230524F3CDBD8F3184B5B674CF3777E3521D96F4B0E11E8EAFF2`.

The ARM64 APK build succeeded with zero errors. Package verification passed for the existing signing identity, approved bundled model hash, offline permissions and native alignment. This is a non-development build using the existing Android debug signing identity. The three previous APKs remain unchanged. All 37 runtime source files and six head/shader resources match the disposable project used for native validation and packaging. Baseline integrity checks found 350 of 366 existing files unchanged, 16 intended changes, no missing files and no unexpected changes. New files are listed above.

1. Install **`Builds/Android/SplashMates-PhotoFixes.apk`**. Previous APKs are retained. Confirm the creator caption says **Photo fixes 1** so the old generator is not tested accidentally.
2. Enable airplane mode and select a photograph already stored locally. Use an explicitly authorized, single-person JPEG/PNG within the limits above. Start with a clear neutral portrait, whole face visible, eyes open and mouth closed.
3. Open **Avatar Creator → Create face**, confirm permission, choose the photo and tap **Generate face**. If **Saved** says legacy, reselect its photo; merely loading an old save intentionally retains the old fit.
4. Inspect the result in **View: photo** first. Check left/right asymmetry against the input, eye/nose/mouth alignment, absence of triangular patches and reasonable edge transitions. Then compare **lit**, **shape**, **mask** and **original**. A defect visible in photo-only is not fixed by changing the room light. Shape-only still shows the included head's approximate anatomy.
5. Repeat with an authorized full-body photograph. The UI may show additional-region search and detailed-crop preparation. Record success or the exact message; no-face, retry-budget, crop, pose and mapping failures are different cases. Try a tighter crop of the same source as a comparison. A face with too few original pixels should receive guidance rather than a fabricated success.
6. Test rotated/mirrored selfies, a two-person photo, a no-face image, picker cancellation and Clear during processing. The two-person case must not silently select the wrong subject. Check background/resume and ensure a cancelled result never reappears.
7. Use all ten controls, reset and undo; save/use; play a 45-second round with head/body/leg hits, movement/crouch/reactions, pause/resume and retry. Verify photo/wall/floor splatters and the 40 limit still behave normally. Close/reopen the app, reload/edit/delete the saved fit and select the included avatar.
8. Record total generation time, any UI stalls, memory trend and heat over repeated operations. Keep screenshots/results local unless you explicitly choose to share them. Real-photo improvement is an acceptance gate for these fixes, not assumed from the synthetic examples.

## Remaining reconstruction work

The project still lacks an approved genuine identity-reconstruction model and realistic replacement-head proof of concept. These fixes make the existing approximate pipeline more consistent; they do not reconstruct unseen anatomy, photorealistic skin materials or hairstyles. Any DECA/other-model acquisition, new head assets, conversion tooling or additional runtime requires the separate dependency/license/download approval described in the audit. No such acquisition was performed in this batch.
