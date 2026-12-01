# SplashMates offline avatar implementation

Latest follow-up: [recycled-bitmap inference fix and phone test steps](PHASE11_INFERENCE_FIX.md), 23 November 2026. Use the **Photo fixes 2** APK when investigating "Local face inference failed."

Follow-up: the owner's visual failure report led to the audit and subsequent [photo mapping and detection fixes](PHASE11_PHOTO_FIXES.md). Use that handoff for the corrected APK, versioned-template behavior and current test steps. The implementation below describes the earlier approximation and remains historical context.

22 November 2026. The offline pipeline now fits an existing rigged 3D head to measured facial proportions, creates a face texture from an authorized local photograph, previews and customizes it, and saves it for the existing animated target. Recognizable likeness and physical-phone acceptance remain quality gates; this is an approximate single-photo fit, not a photorealistic reconstruction claim.

## What changed

The previous APK stopped after landmark measurements. **Create face** now continues from those measurements to actual skinned mesh deformation and a derived 512 by 512 face atlas. The existing Rocketbox skeleton, body, animations and scoring proxies remain in use. Different accepted measurements affect neutral geometry before any customization.

The player can rotate the 3D preview, switch between full body and face views, zoom, adjust ten features, undo, and reset to the original photo-fitted shape. **Save & use** selects the personalized animated target. **Included**, **Saved**, **Edit saved** and a two-tap **Delete saved** control provide the local library workflow. One accepted avatar is stored; saving another replaces it.

The ten controls are nose size, nose width, eye size, eye spacing, cheeks, forehead, jaw width, chin length, mouth width and smile. Sliders have bounded ranges. Local displacement attenuation prevents inverted triangles around narrow features; an unsafe fit is rejected rather than represented as successful geometry generation.

The face atlas blends over the original head using a URP shader and separate UV coordinates. The hair material, body and rig are preserved. The original hairstyle and eyeballs remain template assets; this implementation does not reconstruct hair, teeth, the back of the head, or an unseen profile from one photograph. Texture seams and likeness need visual review with authorized photos.

Derived head bounds are calculated in the rig's root-bone frame, retaining the imported animation envelope. Raw bind-pose mesh bounds must not be merged directly into those bounds: doing so enlarges the movement footprint and can suspend traversal. The personalized-target regression covers this with an actual moving target, hit, pause and retry. Unity's [skinned renderer inspector source](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Inspector/SkinnedMeshRendererEditor.cs) shows the root-bone frame used for its bounds handle.

## Files and responsibilities

| File | Purpose |
| --- | --- |
| `Assets/Scripts/OfflineFacePrototypeUI.cs` | Replaces the measurement-only page with selection, generation, editing, cancellation and acceptance. Keeps the native receiver/token flow. |
| `Assets/Scripts/AvatarPreviewUI.cs` | Reuses the existing preview camera and render texture for generated/saved faces; adds library actions and safe visual replacement. |
| `Assets/Scripts/TargetModeController.cs` | Selects a saved personalized visual before activating the existing target; retains the included-avatar fallback. |
| `Assets/Scripts/OfflineHeadTemplate.cs` | Prepared mesh correspondence data and the versioned local avatar schema. |
| `Assets/Scripts/OfflineHeadGeometry.cs` | Pose normalization, local landmark transfer, ten deformations, triangle safety, photo UVs and cancellable face-atlas baking. |
| `Assets/Scripts/OfflineAvatarVisual.cs` | Owns derived mesh, atlas and face material; preserves the source skeleton/body and releases owned resources. |
| `Assets/Scripts/OfflineAvatarStore.cs` | Bounded schema validation, atlas digest, atomic replacement, backup recovery and deletion. Android storage uses the app's internal files directory. |
| `Assets/Resources/OfflineHeadTemplate.asset` and `OfflineHead.mesh` | Prepared licensed head derivative, included in builds. The complete avatar mesh has 10,312 vertices. |
| `Assets/Resources/OfflineFaceBlend.shader` | Lit URP blending of the local face atlas with the original head texture. |
| `Assets/Editor/OfflineHeadPreparation.cs` | Reproducible preparation from the existing licensed Rocketbox model and canonical data already in the approved task bundle. |
| `Assets/Editor/OfflineAvatarChecks.cs` | Native synthetic geometry, persistence, UI and personalized-target regression checks. |
| `Assets/Editor/OfflineAvatarBuild.cs` | Builds a separate Android test APK without development-player networking/console overlays. Uses the existing debug signing identity. |
| `Tests/VerifyOfflineFaceBuild.ps1` | Adds `-Personalization` package checks while preserving the previous landmark APK verification option. |
| `Assets/StreamingAssets/ThirdParty/OfflineHead-NOTICE.txt` | Provenance and modification notice for the head derivative. |

Unity metadata accompanies new assets. Projectile physics, splatter appearance/clipping/attachment/cap, collision handlers, gameplay camera, session timing, scoring, audio and Android input code were not modified in this batch. Existing native game suites are rerun alongside the new checks.

## Models and local data

No additional weights or runtime packages were downloaded for this batch. The already approved MediaPipe task supplies canonical geometry; the already included MIT Rocketbox model supplies the rigged head/body. FLAME was not integrated because its download requires an account. No FLAME, MICA, DECA or face-recognition model is bundled. Original license notices are retained with an additional derivative notice.

The selected photo is decoded by the existing bounded native bridge. A readable thumbnail is retained only until the local atlas is baked, cancelled or cleared. The saved avatar contains normalized shape parameters, UV correspondences, slider values, skin sampling values and the derived face atlas. Pixels outside the detected face oval are replaced; the original gallery image is not copied into the save. Deleting a saved avatar removes its primary, temporary and backup files. It does not remove the original gallery photo.

Android internal location: `Context.getFilesDir()/OfflineAvatar/avatar.json`. Android backup remains disabled. Editor saves use `Application.persistentDataPath/OfflineAvatar`; automated fixtures use a separate directory in the disposable project's `Builds/Validation` folder. Do not commit generated personal saves or photos.

## Unity Editor setup and testing

No new Inspector assignments are required. The prepared resources ship with this change. Continue to use `Assets/_Project/Scenes/GameScene.unity` and the existing Android ARM64/minimum API 26 settings. Do not rebuild the avatar prefab or recreate the scene to install this feature.

1. Let Unity finish importing and verify there are no red compile errors.
2. Open the existing GameScene, enter Play Mode and open **Avatar Creator** from the menu. Verify full body, face, drag to rotate, zoom and Back still work.
3. Open **Create face**. Confirm that the page stays within the modal and its image does not cover the controls. In Editor, photo selection/generation are intentionally disabled because the detector and system picker run on Android. Editor Play Mode alone cannot prove Android photo generation.
4. Check the included target through a 45-second round: hit regions, movement, crouch/dodge/react, pause/resume, retry, audio, and photo-target fallback.
5. Run the compilation/pure regression suite from the repository root: `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/RunChecks.ps1`.
6. The automated native harness is deliberately restricted to `Builds/Phase9_Remainder/NativeProject`. `OfflineAvatarChecks.Run` exercises synthetic generation and then chains the existing UI, arena and real-projectile suites. It must run with graphics enabled to capture the actual preview; do not run it in the working scene or use a personal photo as a fixture.

## S24 FE acceptance checklist

1. Install `Builds/Android/SplashMates-OfflineAvatar.apk`. It uses the same package ID and debug signing identity as the previous test builds. Keep the previous APK as a rollback option. No cloud account or API key is needed.
2. Enable airplane mode. Select an image that is already stored on the phone; a cloud-only gallery item may not be available offline.
3. Open **Avatar Creator > Create face**, enable the visible permission checkbox, and choose a single-person JPEG/PNG. Use an authorized, centered, level, neutral front photograph with eyes open and mouth closed.
4. Tap **Generate face**. Expect a rotating 3D character preview and the ten sliders, not only a landmark-count message. Review the front, three-quarter and profile views. Confirm that the nose, cheeks and jaw have depth. Record whether the subject is recognizable; a successful detector count does not establish likeness.
5. Move each slider. Check the actual silhouette/geometry, especially nose depth and jaw/chin. Test combined extremes, **Undo**, **Reset to original**, zoom and rotation. Watch for folded triangles, detached skin, obvious UV seams, or old template features dominating the face.
6. Tap **Save & use**, start a round, and hit the head, body and legs. Verify movement, fair dodges, crouching, hit reactions, audio/haptics, pause/results and retry. Confirm the personalized head follows the skeleton and stays attached during every pose. Photo, wall and floor splatters should behave as before.
7. Close and reopen the app while still offline. Open Creator, tap **Saved**, rotate it, and tap **Use avatar**. Reopen **Edit saved** and confirm adjustments persist. The default target mode can still start as a photo; the saved avatar is selected through Creator.
8. Tap **Delete saved** twice, restart and verify **Saved** no longer restores that avatar. The included avatar and original gallery photo remain available.
9. Test picker cancellation, Back during creation, Clear during generation, background/resume, no face, two faces, a rotated photo and an oversized image. Old cancelled results must not reappear. Generation should not run during an active round.
10. Perform 20 create/save/delete cycles and 20 rounds. Record generation time, frame pacing, memory trend, heat and any crashes. These physical performance/airplane-mode/endurance results cannot be inferred from desktop tests.

## Verification status

The final reports and package verification are retained in `Builds/Phase11_Remainder/FinalSummary.json` and the named report files beside it.

| Check | Final result |
| --- | --- |
| Runtime C# for Editor and Android, plus Editor tools | Passed |
| Pure gameplay regression | 1,867,582 assertions passed |
| Offline input, operation and manifest guards | 26 checks passed |
| New native avatar generation, mesh safety, persistence, controls and personalized gameplay | 46 checks passed |
| Existing native photo UI lifecycle | 11 checks passed |
| Existing native arena | 21 checks passed |
| Existing native real-projectile and gameplay checks | 23 checks passed |
| Saved project and native geometry validation | 57 checks passed |
| Source versus tested runtime scripts | All 37 runtime files match |
| Source versus tested scene | All 331 objects match after normalizing regenerated internal object IDs |
| Working-tree protection | 324 unrelated baseline files unchanged; no baseline file deleted; previous APK hashes unchanged |
| Android package | Build succeeded; signature, ARM64/API 26, 16 KiB ZIP alignment, private picker/backup settings, model digest, model storage, licenses and retained runtime types passed |

Final APK: [SplashMates-OfflineAvatar.apk](../Builds/Android/SplashMates-OfflineAvatar.apk), **60,802,673 bytes / 57.99 MiB**. SHA256: `2948EF61FFFF653FE3A07A9418EA1074C6FB2AF00A6BBA0A8857F7DAB0DDC8CC`. It is a non-development test build signed with the same Android debug identity as the previous APKs. It has no INTERNET, network-state or broad gallery permissions. Its packaged metadata includes the final skinned-bounds correction. This is not a store-signed release.

Milestone 11.1C has working geometry code but its recognizable-likeness gate remains open. 11.1D and 11.1E have passed the desktop/native checks above. 11.1F still requires physical Android acceptance. Earlier development failure logs are retained for diagnosis; the final successful native run is `NativeBoundsFix.log`, and the final build log is `AndroidFinalBuild.log`.

The owner previously reported 478 landmarks in 86 ms on an S24 FE. That establishes detector operation for the previous landmark APK, not this complete pipeline. Real-photo likeness, phone save/load, Android lifecycle/cancellation, airplane-mode end-to-end operation and phone performance still require the checklist above. Do not mark the full realistic-avatar objective accepted until those checks and likeness review pass.
