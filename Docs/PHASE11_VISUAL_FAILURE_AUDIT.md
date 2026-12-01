# Phase 11 visual failure audit

22 November 2026. Status: investigation complete; corrective implementation awaits approval.

**The current output does not meet the requested photorealistic, recognizable avatar requirement.** The implementation produces a bounded deformation of the Rocketbox head with projected photo color. Passing its mesh, storage and gameplay tests did not establish faithful reconstruction. The owner's Android report is consistent with several confirmed defects: reversed horizontal correspondence in the neutral visual, collapsed/folded photo UVs, photo color blended twice at mask boundaries, and continued use of the original character's facial textures and features. Increasing atlas resolution cannot fix those defects.

No production code, scene, prefab, material, model or dependency was modified for this audit. No models were downloaded and no personal photos were processed. Diagnostic scripts/results are confined to `Builds/Phase11_VisualAudit` and the existing disposable Unity project under `Builds/Phase9_Remainder/NativeProject`.

## Evidence and scope

Read `PHASE11_OFFLINE_AVATAR_HANDOFF.md`, the actual implementation, the prepared mesh/template, existing test coverage, and pinned MediaPipe Java/C++ sources. A Python standard-library diagnostic decoded the prepared Unity mesh streams and correspondence arrays. A separate native Unity diagnostic inspected a cloned avatar and camera in the disposable project without saving assets or entering gameplay.

The owner describes severe texture patches, stretching, poor likeness, template features dominating, and frequent no-face failures. The source photograph, raw Android result, saved atlas and GPU capture are not available for a per-pixel reproduction here. Therefore the mechanisms and prepared-asset defects below are confirmed; attributing every reported dark/light patch or measuring the owner's failure rate still requires device diagnostics. No assumption is made that one defect explains the whole screenshot.

Diagnostic evidence:

- `Builds/Phase11_VisualAudit/analyze_assets.py` and `PreparedAssetAnalysis.json`: immutable asset inspection and canonical-frontal synthetic mapping.
- `Builds/Phase11_VisualAudit/NativeCoordinateAudit.json` and `.log`: native cloned-rig coordinate/material inspection, successful Unity exit.
- `Builds/Phase11_VisualAudit/BeforeProductionHashes.json`: pre-audit working-tree hashes, including existing uncommitted content.
- `Builds/Phase11_VisualAudit/ProductionIntegrity.json`: final comparison, recorded after writing this report.

These are audit results, not an Android reconstruction pass. Previous native gameplay checks remain historical evidence; the complete gameplay suite was not rerun for this documentation-only production change.

### Source locations

Runtime C# paths below are under `Assets/Scripts/`. The shader is `Assets/Resources/OfflineFaceBlend.shader`; preparation is `Assets/Editor/OfflineHeadPreparation.cs`. Java filenames are under `Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/src/main/java/com/asnaugames/splashmates/offlineface/`.

| Source | Relevant locations |
| --- | --- |
| `OfflineHeadGeometry.cs` | 9–22 normalization; 28–57 displacement; 60–81 local triangle safety; 104–114 photo UV interpolation; 117–143 atlas/mask baking |
| `OfflineHeadTemplate.cs` | 6–17 template revision, axes, topology and correspondence; 31 onward saved data schema |
| `OfflineAvatarVisual.cs` | 29–51 renderer/material/UV/mask assignment; 54–73 normals; 74–87 root-bone bounds |
| `OfflineFaceBlend.shader` | 24–28 lighting variants; 36–45 UV and mask transport; 49–62 color blending and PBR lighting; 66–68 borrowed depth/shadow passes |
| `OfflineHeadPreparation.cs` | 24–49 renderer/axis/scale/material selection; 59–86 subdivision; 90–101 nearest-triangle mapping; 128–137 closest-point weights; 139–153 canonical normalization |
| `OfflineFacePrototypeUI.cs` | 130–153 completion/timeout/pause; 154–193 callback and generation; 235–246 errors; 249–268 cancellation/bridge |
| `OfflineFaceMeasurements.cs` | 27–50 result validation and face-size rejection |
| `OfflineFaceBridge.java` | 49–80 operation/callback ownership; 82–136 bounded decode/thumbnail; 139–151 EXIF; 153–188 inference and release |
| `PhotoPickerActivity.java` | 17–35 picker selection, format filter differences and result handling |
| `OfflineImageRules.java` | 5–19 accepted formats, dimensions and power-of-two downsampling |
| `OfflineAvatarStore.cs` | 22–37 compatibility/atlas checks; 42–72 atomic save, backup recovery and delete |
| `Assets/Editor/RocketboxAssetImport.cs` | 84–100 original material textures, skin and opacity material behavior |
| `AvatarPreviewUI.cs` | 65–90 cloned visual, neutral camera and fill light; 123–135 camera direction and pose handling |

## Part 1 Photograph to rendered face

### Complete transformation

```mermaid
flowchart LR
    A[System picker URI] --> B[Bounded JPEG or PNG decode]
    B --> C[EXIF oriented bitmap up to 1024 longest side]
    C --> D[MediaPipe full image detection and landmarks]
    C --> E[Filtered thumbnail up to 512 longest side and JPEG 85]
    E --> F[Unity readable thumbnail pixels]
    F --> G[512 square full image atlas with oval alpha]
    D --> G
    D --> H[Pose normalized landmark deltas]
    H --> I[Clamped Rocketbox mesh deformation]
    D --> J[Image X and one minus image Y]
    J --> K[Prepared nearest triangle barycentric mapping]
    K --> L[Mesh UV2]
    G --> M[FaceMap]
    L --> N[Blend shader]
    M --> N
    O[Original UV0 and Rocketbox head texture] --> N
    P[Static template vertex mask] --> N
    I --> N
    N --> Q[URP PBR lighting]
```

Unity `mesh.uv2` supplies shader `TEXCOORD1`; original `mesh.uv` supplies `TEXCOORD0`. That channel pairing is correct in the inspected implementation.

### Orientation and mirroring

**Android image orientation is implemented, not absent.** `orientationMatrix` covers EXIF 1–8, including reflections and transposed orientations. The combinations for 5/7 agree algebraically with Android's documented post-scale multiplication order. The same oriented bitmap produces both the detector input and thumbnail. There is no independent front-camera capture path or unconditional selfie flip. A selfie already mirrored in its stored pixels should remain that way; EXIF correction must not be followed by an indiscriminate second mirror. Full Android codec tests for all eight EXIF cases are still required. [Android Matrix reference](https://developer.android.com/reference/android/graphics/Matrix#postScale(float,%20float))

**The vertical pixel convention is internally consistent by inspection.** Photo UVs and the atlas polygon use `(x, 1-y)` once; the CPU source is Unity's bottom-left-first pixel array. Do not add another V flip without an asymmetric reference fixture. MediaPipe reports coordinates in its input-image frame, so pre-orienting the bitmap and using that same frame is appropriate. [Unity GetPixels32](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/texture2d/getpixels32), [pinned MediaPipe graph](https://github.com/google-ai-edge/mediapipe/blob/v0.10.32/mediapipe/tasks/cc/vision/face_landmarker/face_landmarker_graph.cc)

**A separate horizontal mesh-space reversal is confirmed.** Preparation chooses right from anatomical arm positions and front from `Cross(right, up)`. On the actual cloned prefab, with a neutral preview-facing camera:

- Increasing canonical right maps to world direction approximately `(-1.2985, 0.00094, 0.01379)`.
- Its viewport X delta is **−0.00585082** for a displacement of 0.02 mesh units along the prepared right axis.
- Front points toward the camera, dot product **0.99957**, so this is not a camera viewing the back of the head.

Canonical/photo X increases toward image right, but the prepared right axis projects left. Thus the mapping reverses horizontal asymmetry relative to the supplied image in this neutral configuration. The native diagnostic used the same FBX/import metadata and template/mesh bytes as production. Sources: preparation 32–46, prefab Visual rotation override around 435–457, preview camera setup, and `NativeCoordinateAudit.json`.

Proposed correction: define the canonical-to-skinned-head handedness explicitly and test screen right/up/front together. Correct both geometric correspondence and UV mapping in a versioned prepared template. Merely mirroring the JPEG would conceal one symptom while leaving geometric asymmetry and coordinate contracts inconsistent.

### Landmark normalization

`Normalize` scales X and Z by image width, Y by height, flips Y/Z, removes eye-midpoint translation, and divides by eye distance. It derives an upright basis from the eye line and forehead/chin line. This is a relative landmark fit, not calibrated metric reconstruction. The returned MediaPipe matrix and expression scores are not used in that fit.

Preparation only centers/scales its canonical points; it does not perform the same basis normalization. The canonical self-test therefore has a small nonzero neutral bias: **0.70393°** up-axis tilt and **0.007595 eye spans RMS**, maximum **0.016742**. This should be made consistent, but its size does not justify blaming it for all severe patches. Landmark normalization is separate from photo UVs, which correctly retain image coordinates rather than the pose-normalized 3D coordinates.

### Correspondence and triangle mapping

**The principal texture mapping defect is confirmed in the prepared data.** Scale and center are estimated from head-bone-weighted bounds using constants `.54` and `.62`; no Rocketbox eye, nostril, lip or jaw landmarks constrain alignment. Each influenced mesh vertex independently chooses the closest point on any canonical face triangle. Independent nearest-point assignments do not guarantee a continuous, anatomically correct, injective surface correspondence. Several source vertices can project onto one canonical edge, or adjacent vertices can choose incompatible surface regions.

The audit constructs the same UV mapping using an ideal frontal canonical image, matching the existing synthetic fixture: `u=.5+.32*canonical.x`, `v=.64+.32*canonical.y`. These coordinates are within the image. It compares signed UV area with the source face-plane area, excluding degenerate source projections. A strongly frontal triangle requires all vertex masks above .5 and mean source normal facing above .5.

| Rendered head submesh | Total triangles | Strongly frontal, high-mask triangles | Collapsed UVs in that strong subset | Reversed UV orientation in that strong subset |
| --- | ---: | ---: | ---: | ---: |
| 1, remaining head | 9,103 | 1,322 | 12 | 63 |
| 3, designated face patch | 2,925 | 2,253 | **40** | **92** |

Zero-area threshold is `1e-10` in canonical eye-span coordinates. Reversed means a negative product of source-projection and mapped signed areas, excluding collapsed UVs. These are mapping diagnostics for the canonical-frontal fixture, not counts of visible bad pixels on the owner's phone. UV foldovers must also be checked after actual subject fitting.

An example is face submesh triangle **902** (zero-based), vertices **7795, 7801, 7800**, whose source frontal triangle has area but whose mapped points are effectively collinear at the stated tolerance; the report stores the exact indices/coordinates and a second example. A texture can smear along that line regardless of atlas resolution. These indices describe the currently inspected template and must be remeasured if it is regenerated.

What did not fail in this static inspection:

- All 6,199 active correspondence entries have finite, in-range anchors, nonnegative weights and sums within `1e-5` of one.
- Subdivision orders `(a,ab,ca)`, `(ab,b,bc)`, `(ca,bc,c)`, `(ab,bc,ca)` preserve source winding. No simple global winding reversal is evident there.
- No differing photo UVs were found among exact duplicate positions when both copies had positive influence and visible masks in this fixture. This does not certify material or normal seams on a real photograph.

**Real-image bounds handling has a separate inconsistency.** Landmark validation accepts X/Y in `[-.05, 1.05]`; UI then clamps photo UVs to `[0,1]`, while `FaceAtlas` builds its polygon from the unclamped landmark positions. Slightly clipped faces can therefore be accepted with several UV landmarks collapsed onto an image edge and a mask in a different boundary convention. With convex valid weights, in-range UVs do not prove correct correspondence. Reject insufficiently visible faces or use one consistent validated crop/frame; do not hide missing facial pixels by clamping them into a stretched border. Sources: `OfflineFaceMeasurements.cs:34–40`, `OfflineFacePrototypeUI.cs:183`, `OfflineHeadGeometry.cs:119–139`.

`KeepTrianglesFacingOut` protects **3D** triangles only. It cannot detect UV collapse, UV foldover, anatomical misregistration or incorrect photo visibility. A mesh can pass that safety test while its texture is severely wrong.

### Sampling, atlas and alpha

The atlas is not baked into a proper head UV layout. It is the whole thumbnail resampled into a 512-square image with an oval mask. Using a square is not itself a coordinate error when normalized coordinates agree, but it wastes face texels on background and discards useful facial detail for full-body inputs. Java already reduces the entire image to a longest-side-512 JPEG at quality 85; Unity does not retain a detailed face crop for baking.

The CPU atlas baker samples one source pixel using integer indices. It does **not** perform bilinear resampling. Java's filtered thumbnail resize and subsequent GPU sampling do not recover the detail discarded by that nearest-neighbor bake. Runtime textures are created without mipmaps; `filterMode` is not explicitly configured. Confirm the actual texture sampler in a GPU capture rather than attributing the patches to a guessed default. Proposed fixes are explicit, tested bilinear sampling at consistent pixel centers and suitable mipmaps after mapping is correct.

The polygon uses 36 outer-face landmarks only. It has no visibility/depth, hair, eye or mouth segmentation. Feather width `.025` is measured against the whole image, not face size: a face .10 image-width across gets an edge transition about one quarter of its width. This disproportionately suppresses small faces. Only four cheek pixels determine the skin mean; shadows, glasses, occlusion or mislocalized landmarks can contaminate that mean.

**Double color feathering is confirmed.** The baker writes RGB `lerp(skin, photo, a)` and alpha `a`. The shader then blends that RGB with the original texture using `a*vertexMask` again. In one consistent color space, ignoring transfer functions to expose the weights:

```text
atlasRGB = (1-a)*K + a*P
output   = (1-a*m)*B + a*m*(1-a)*K + a*a*m*P
```

`B` is the tinted original face, `K` sampled skin, `P` the photo, and `m` the vertex mask. At `a=.5, m=1`, photo contribution is only .25, while original face contributes .5 and the skin fill .25. This can produce both dirty light halos and dark contamination depending on the colors. Corrective options must choose one coherent straight-alpha or premultiplied-alpha contract and apply coverage once. Protect privacy by replacing pixels outside the oval even if alpha is zero.

### Shader, color and original materials

`OfflineAvatarVisual` assigns the same custom face material to head slots **1 and 3**, retaining the original UV0 texture as `_BaseMap`. Slot **0** remains `m002_body`; slot **2** remains `m002_opacity`. The native diagnostic confirms those original material names. Thus `photoPatch` does not limit the custom shader to the designated face patch; `PhotoUV` also maps every positive-influence vertex. The original eyes/hair/opacity details are not comprehensively replaced. Explicitly inspect which opacity triangles are hair, brows and eye surfaces before removing any of them.

The photo mask is built once from the **template's** normals, height and depth. It is not image visibility or subject anatomy. It uses `influence>0` as a binary gate, rather than the actual correspondence confidence. The audit found 1,010 vertices with partial masks between .01 and .99 across the mesh. Where photo alpha or mask is low, original Rocketbox eyes, lips, skin shading and other identity cues deliberately remain. Where partial masks vary across a coarse or incorrectly mapped region, the two faces mix unevenly. Mask normals are not recomputed when the sliders change, although lighting normals are.

Project color space is Linear (`m_ActiveColorSpace: 1`). Atlas pixels and cheek averages are processed as raw `Color32` values without an explicit color-management pipeline; a fixed reference RGB `.62/.45/.36` controls original-head tint, clamped to `.45–1.6`. That is not calibrated skin-color matching. Embedded image color profiles, GPU sRGB decoding and the use of material color values need a color-strip/readback test. A specific device gamma error is **not** proven merely by finding those omissions.

The original photo already contains illumination, specular highlights, shadows, possibly makeup or glasses. It is used as PBR albedo without delighting, then shaded again by URP. This is a confirmed design limitation and a plausible contributor to dark/light patches. Rotating a light cannot remove a shadow baked into the photo. The shader has no reconstructed skin detail normal, roughness or subsurface information. It also lacks explicit Forward+ cluster-light variants while the PC renderer uses mode 2; Android's mobile renderer uses mode 0. Compare equivalent neutral lighting before diagnosing a phone-versus-Editor color difference. Borrowed Lit depth/shadow passes and their material layout should be checked in Frame Debugger; they are secondary hypotheses, not proven causes of the reported face patches.

### Proposed debug visualizations

These are proposals for the approved correction phase, not production changes made during this audit.

| Debug view | What it separates |
| --- | --- |
| Oriented bitmap with asymmetric corner labels, subject left/right labels and landmark overlay | EXIF/codec errors, unintended mirroring, wrong coordinate frame or genuinely poor landmarks |
| Actual thumbnail versus atlas RGB, alpha alone and checkerboard composite | Source compression/detail loss, sampling artifacts, masks and background handling before 3D rendering |
| Unlit photo-only mesh with base contribution forced off, then UV ramp/checker | Mapping/collapse/stretching versus lighting and original-face contamination |
| Per-canonical-triangle colors, anatomical anchor labels and barycentric RGB | Nearest-surface jumps and eye/nose/mouth misregistration |
| UV area-ratio heatmap, zero-area and flipped triangles highlighted | UV defects that 3D winding/safety checks miss |
| Vertex mask, atlas alpha and final product as separate grayscale views | Double feathering, low coverage and source-mask discontinuities |
| Flat gray mesh, wireframe, normals RGB; zero sliders and measured shape side by side | Geometric distortion or bad normals independent of texture resemblance |
| Distinct solid colors for all submeshes, plus original-only/photo-only/blend toggles | Retained template eye/hair/skin geometry and material leakage |
| Fixed neutral light followed by rotated light; unlit versus lit output | Baked photo shading, color transfer and URP lighting; compare controlled GPU readbacks |

## Part 2 Reconstruction capability

### What the current geometry does and does not reconstruct

The implementation adds smoothed landmark deltas to the **unchanged base anatomy**, clamps individual canonical deltas to .32 eye spans and final displacement to `.38*eyeScale*influence`, then locally attenuates unsafe vertices toward Rocketbox. Prepared `eyeScale` is .11282279 mesh units, so the pre-safety bound is about **.04287 mesh units**, before prefab scale. The bound is not itself an error, but together with heuristic correspondence and an identity-specific base it restricts subject reconstruction. One subdivision adds interpolation density, not learned anatomical detail.

Not faithfully reconstructed: complete cranial volume/profile, true nose bridge/nostril anatomy, eyelid/eyeball/iris structure and color, lip volume and mouth interior/teeth, ears, neck anatomy, hairstyle/hairline, skin microgeometry/pores/wrinkles, reflectance/roughness and illumination-independent skin appearance. Some sparse proportions move, but no learned identity shape model, photometric optimization, camera-calibrated mesh solve or identity-specific texture/material estimation is implemented. Expression output and iris landmarks 468–477 are not used by this head fit.

**Conclusion:** the current Rocketbox-plus-deltas implementation is not an adequate photorealistic identity-reconstruction solution. Correcting UVs and blending should remove corruption and improve the approximate portrait, but cannot establish the requested realistic likeness. Rocketbox could serve as a body or retopology target after a genuine reconstruction pipeline; that is substantially more than increasing texture resolution or widening sliders. Treat the previous 11.1C likeness acceptance as failed/open, not successfully completed.

### Model comparison and recommended proof of concept

| Approach | Actual capability | Fit for this project |
| --- | --- | --- |
| Current MediaPipe plus Rocketbox deltas | Relative face landmarks, heuristic deformation and photo projection; no identity/reflectance reconstruction model | Retain for diagnostics/legacy approximate avatars. Not evidence of photorealism. |
| FLAME-compatible realistic head alone | Parametric/riggable head representation; no automatic inference of a person's identity from a photo | Useful target topology after lawful acquisition, with proper eyes/neck/materials. A new generic head alone does not solve likeness. |
| DECA research pipeline | Learned shape/expression/pose/camera and detail estimation; FLAME decoding, optional albedo model and illumination estimation | **Conditional first genuine reconstruction PoC candidate.** Evaluate offline on the PC only after exact asset/license/download approval, then assess mobile export. It is not already Android-ready. |
| MICA | Identity-oriented metric shape estimation with FLAME; uses ArcFace/InsightFace components | Geometry comparison candidate, not the default integration choice: recognition-backbone policy and separate licenses/assets need review; it does not by itself solve complete realistic skin/hair rendering. |

DECA's official implementation separates shape, texture, expression, pose, camera and light parameters and has a detail decoder. Its extracted photo texture path can still carry original lighting; distinguish estimated albedo from an extracted shaded texture, rather than assuming all DECA output is suitable PBR albedo. [DECA project](https://github.com/yfeng95/DECA), [decoder implementation](https://github.com/yfeng95/DECA/blob/master/decalib/deca.py)

DECA's license limits permitted purposes and redistribution; its FLAME and optional texture assets have separate acquisition/licensing requirements. Private hobby use does not automatically resolve every condition. MICA additionally requires FLAME and InsightFace assets and uses an ArcFace backbone. This is a preliminary dependency/licensing assessment, not an approval to install or redistribute either pipeline. [DECA license](https://github.com/yfeng95/DECA/blob/master/LICENSE), [MICA official requirements](https://github.com/Zielon/MICA)

DECA's reference acquisition instructions use FLAME 2020 and a separately obtained optional albedo space. A newer FLAME/Open asset must not be assumed to be a compatible or automatically licensed drop-in replacement. Prove the exact model/topology/parameter combination before proposing integration.

The project already declares Unity AI Inference 2.6.1. That does not prove the chosen model exports or runs there. After approval, first inventory encoder/decoder operators, static/dynamic shapes, FLAME math, texture sampling and renderer-only operations. Compare numerical outputs against the reference implementation. Do not add ONNX Runtime or another native SDK until the existing runtime's compatibility has been evaluated and any additional dependency explicitly approved. No model sizes, S24 FE timings or compatibility passes are invented here.

### Realistic head integration without replacing the skeleton

1. Preserve the current body Animator, Humanoid Avatar, skeleton, root transforms, movement and scoring components. Add the reconstructed visual through a compatible skinned head renderer using the existing head/neck bones and correctly converted bind poses.
2. Author an explicit boundary for original head and relevant eye/hair triangles. The current avatar is one skinned mesh with three original material regions, not a ready-made independent head object. Remove only replaced triangles in a derivative visual; do not disable the whole renderer or all opacity geometry blindly.
3. Match units, handedness, neutral pose, eyes, neck opening, normals and UVs. Blend a neck adapter to the original neck weights without moving the body's bones. Test rotation and crouching before adding facial animation. A FLAME jaw joint must not silently replace or invalidate the existing body skeleton; map/skin or bake facial deformation separately.
4. Use subject-estimated head geometry and validated UV/albedo/material outputs. Retaining generic hair is an explicit visual limitation until separately licensed presets are approved. Do not overlay a new head on a visible old face.
5. Keep `AvatarTarget` hit/reaction and `MovingTarget` behavior intact. Recompute bounds in the correct root-bone frame and verify that head variants still fit the scoring proxy and camera. Avoid a second physics root or skeleton.

## Part 3 Face detection reliability

### Actual pipeline and error taxonomy

The picker uses Android's system image picker at API 33+ when available, otherwise the document picker. The former requests `image/*`; only the fallback explicitly lists JPEG/PNG. The decoder later rejects other formats. A HEIC/WebP choice may therefore be selectable but unsupported; that should remain an explicit format error, not be relabeled no-face.

Decode is limited to 10 MiB, 20 megapixels, 8192 pixels per side and at least 32 pixels per dimension. Power-of-two downsampling targets longest side at most 1024. For example, 1025 pixels becomes roughly 512 rather than 1024. Some input-resolution changes therefore have discontinuous quality effects. EXIF is applied after decoding; the full input is passed as ARGB_8888 through `BitmapImageBuilder`. There is no manual BGR swap or custom normalization in the game bridge; preprocessing belongs to the task graph.

The **actual already bundled** detector tensor is `[1,128,128,3]`; the landmark model is `[1,256,256,3]`, inspected from the existing `.task` FlatBuffers. A 1024-long input does not make the detector operate at 1024 resolution. A small full-body face shrinks heavily in the first detector stage. MediaPipe then locates a face ROI for its landmark model; the application currently makes only one full-image call. [Pinned detector graph](https://github.com/google-ai-edge/mediapipe/blob/v0.10.32/mediapipe/tasks/cc/vision/face_detector/face_detector_graph.cc)

Both detection and landmark-presence thresholds are .5, the library defaults. There is no evidence that lowering them is the correct first fix. `numFaces=2` intentionally detects ambiguity; preserve that policy. A new task engine is created/closed for every attempt, and reported `nativeMillis` includes that initialization and inference interval, not the whole selection-to-render workflow.

| Result | Actual code path and interpretation |
| --- | --- |
| True zero returned landmark faces | Java sends `faces=0`; `OfflineFaceMeasurements.Validate` returns `NoFace`; UI shows “No face found”. This does not reveal whether initial face detection or later landmark-presence rejection failed. |
| Face detected but too small/outside accepted frame | `FaceTooSmall`/`FaceOutsideImage` become a closer/centered-face message, not no-face. Eye span must be at least `max(32, .06*min(width,height))` decoded pixels. |
| Unsupported pose/open mouth | `Normalize` throws a specific message before atlas generation. Not no-face. |
| Decode/URI/format failure | Known image errors or catch-all `UnsupportedImage`. Some valid-format I/O/EXIF failures are consequently obscured. |
| Native inference exception | Broad exception/linkage catches produce `ModelUnavailable`, even when the specific failure is not a missing model. |
| Fit, atlas, shader or visual failure after landmarks | Completion catch gives a generic generation failure; important stage details are lost. It is not mapped to `NoFace` by that catch. |
| Stale/cancelled callback or backgrounded generation | Native and Unity operation IDs suppress stale messages; pause clears preview/generation. These should be reported as cancellation, not detection failure. |
| Missing face-count field in malformed `measured` JSON | C# `int faces` defaults to zero, so malformed protocol data could look like `NoFace`. The normal Java path supplies the field; no evidence shows this happened on the owner's device. |

The native bitmap is released in `measure`'s `finally`, and UI failure clears the selected preview/operation. A later Unity-side crop retry cannot reuse that bitmap as currently owned. The retry must be completed within the native operation or ownership must be deliberately extended. Avoid recycling an in-flight input or bypassing cancellation checks.

### Bounded face-crop retry proposal

Keep the existing bundled task and single native worker. No new detector model is needed for the first reliability experiment.

1. Run the whole oriented image once. If it returns multiple faces, reject ambiguity; never silently choose the largest face.
2. If it returns zero, examine at most **five** deterministic overlapping crops covering the image, including the center. Reuse the same task instance within this operation. Proposed bounds: six total passes including the first, each bitmap at most 1024 longest side, and initially a two-second cooperative retry budget. This stops starting new calls after the budget; it cannot forcibly interrupt an already-running synchronous `detect` call. Measure that call's worst-case latency on S24 FE before setting the final budget. Check cancellation between passes; recycle only owned, completed inputs.
3. The Java FaceLandmarker API **does not support `ImageProcessingOptions.regionOfInterest`**. Make bounded bitmap crops explicitly and carry the crop/resize transform. Map detected candidates back to the full oriented image, deduplicate overlapping views, and reject distinct multiple faces. Completing only the first successful tile could conceal another person. A finite scan cannot guarantee recovery of every very small face; offer manual crop or a closer-photo prompt after the cap. [Pinned Java API](https://github.com/google-ai-edge/mediapipe/blob/v0.10.32/mediapipe/tasks/java/com/google/mediapipe/tasks/vision/facelandmarker/FaceLandmarker.java)
4. Once one candidate is established, obtain a padded, detailed face crop. Upscaling the 512 thumbnail cannot restore lost detail. Retain at most the bounded compressed input/valid URI for the active operation and decode a bounded original-resolution region where supported, applying the inverse EXIF/crop transform correctly. Do not allocate the entire original 20 MP bitmap merely to crop it. Validate peak memory before shipping.
5. Rerun final landmarks on the exact oriented face crop that supplies texture pixels, and use its dimensions/frame consistently in geometry, UVs and the atlas. This avoids mixing full-frame landmarks with crop-relative UVs. If transporting intermediate crop landmarks, full-image X/Y require crop offset and scale; normalized Z also needs width-scale conversion. Do not treat a crop-derived camera matrix as unchanged full-frame calibration.
6. Preserve the exactly-one-face and minimum-quality gates. Insufficient original face detail should produce “Face detected, but too small for reconstruction; crop/select a closer photo,” rather than fabricated details or a false success.

### Proposed diagnostics

Use stage-specific, privacy-safe codes: picker cancelled/unavailable, unsupported format, image read timeout, orientation/decode failure, no landmarks after full-image scan, no landmarks after bounded retries, multiple faces, face too small for reconstruction, invalid landmarks, unsupported pose/expression, unsafe fit, atlas failure, missing template, unsupported shader, or cancelled/backgrounded operation. Include an installed build ID and template revision so an older measurement/approximation APK is not mistaken for a corrected build.

Show readable guidance and distinguish “a face was detected but generation failed” from “no face landmarks returned.” A consent-gated in-app diagnostic can show oriented/decoded dimensions, crop attempts, face span, result count and stage durations. Retain no face coordinates, photo bytes, gallery URIs or personal identifiers in ordinary logs. Debug image export should be explicit, local and separately consented; never auto-upload it. Validate required callback fields before interpreting their default values.

## Part 4 Smallest safe corrective sequence

All steps below are recommendations awaiting approval, not changes made by this audit.

### Step 1 Repair texture corruption and establish diagnostic baselines

Scope: `OfflineHeadPreparation`, template/correspondence data, `OfflineHeadGeometry`, `OfflineAvatarVisual`, `OfflineFaceBlend.shader`, and opt-in debug views in the existing creator.

Fix horizontal handedness and shared normalization contracts first. Replace the unconstrained nearest-surface mapping with anatomically anchored, continuous correspondence or validated projection from a fitted head/camera, with visibility checks. Add UV Jacobian/area validation before accepting prepared data. Make alpha coverage apply once, use a face-relative feather, explicit bilinear sampling and controlled color handling. Compare unlit photo-only and flat-gray modes before adjusting light intensity or tint. Replace the fixed tint reference with measured, controlled matching; do not disguise corruption with darkness or a larger texture. This step repairs the approximate renderer and must not be called photorealistic reconstruction.

Acceptance:

- All eight non-square EXIF fixtures and an asymmetric selfie/checker fixture preserve intended orientation; a positive image-X marker appears on the corresponding side of the neutral avatar.
- Zero UV collapses or orientation reversals in the validated visible frontal texture region for the canonical fixture and approved test inputs; allowed seams/occluded regions must be explicitly marked, not counted as silent passes.
- Barycentric weights/anchors remain valid, UVs finite/in bounds for accepted crops, and intended seams continuous. Shader channel mapping verified on Android.
- Alpha endpoints reproduce base/photo correctly; `a=.5, m=1` matches the chosen single-coverage reference in a defined linear test space. No squared photo coverage. Sampling has a numeric bilinear reference test; neutral color-strip GPU readback is checked with color conversion/exposure controlled.
- Original-material, photo-only and combined views explain every retained template facial region. No uncontrolled rectangular/triangular patches in front or three-quarter views. Owner approves improved corruption-free output before quality claims advance.

### Step 2 Improve face detection and preserve detailed face pixels

Implement the bounded retry and error taxonomy above inside the existing native ownership/callback architecture. Keep format/byte/pixel/time limits and exactly-one-face checks. Begin with existing thresholds; change them only if a consented benchmark supports the tradeoff.

Acceptance:

- An agreed set of authorized local portraits, full-body images, mirrored/rotated selfies, no-face and multi-face images records full-scan versus retry outcomes and stage timings. Test real Android decode/inference, not only synthetic C# arrays.
- Every failed case identifies its actual stage. No fit, shader or lifecycle error is labeled no-face. Multiple people and overlapping crop detections are handled without accepting the wrong subject.
- Full-body successes use a detailed source face crop; a small thumbnail is not merely enlarged. Crop-to-image overlays agree within one source pixel for synthetic fixtures.
- Retry count and memory caps hold; no new attempt starts after the cooperative time budget, and worst-case in-flight latency is recorded. UI stays responsive and cancellation invalidates all later results. A deliberately unsupported/tiny face yields useful guidance. Use measured device results to set the final retry time budget.

### Step 3 Prove realistic head reconstruction before gameplay replacement

Prepare an approval packet for a genuine reconstruction candidate, initially DECA subject to its exact asset/license fit. Include pinned source/weight versions, byte sizes, hashes, licenses for every model and texture space, required tooling and runtime/export risks before any download/install. If those terms cannot support this project, select another explicitly authorized model rather than silently substituting generic geometry.

After approval, run a local PC reference PoC with separately authorized photographs, producing neutral geometry, supported profile views, camera/landmark overlays and a clearly identified albedo/texture output. This development experiment does not authorize a PC/cloud runtime dependency: the finished game must still generate on the phone. Only then test export of needed inference/math to Android and attach the new visual head to the unchanged Humanoid skeleton as described above.

Acceptance:

- Several authorized subjects produce visibly different neutral geometry at zero sliders; front/three-quarter/profile comparisons and texture-disabled renders establish changed anatomy rather than texture-only identity.
- Owner accepts recognizable likeness and realistic materials under controlled lighting. Landmark reprojection alone cannot pass likeness; a provisional mean error target of at most 5% interocular span is useful for registration only. Do not introduce face-recognition identity scoring.
- Correct eye/neck scale, no visible old face underneath, no neck gap or folded mesh, and suitable eye/hair treatment. Hidden-side uncertainty and any remaining generic components are explicitly disclosed.
- Rig motion, head/neck binding, bounds and all ten controls work without changing the body skeleton, Animator or physics root. Reprojection/visibility and material tests pass on the reconstructed head, not just the old canonical fixture.

### Step 4 Integrate and validate on Android

Preserve the menu flow, slider/reset/undo controls, atomic private storage, delete behavior, included-avatar fallback, photo-target modes, scoring, 45-second rounds, tomato physics, splatters/clipping/global 40 limit, audio/haptics, Android input and existing animations. Keep gameplay camera framing unchanged.

**Storage compatibility must be designed before replacing the template.** Current saves pin `version=1` and `rocketbox-mediapipe-head-1` with fixed 468-point arrays and a 512 atlas. A new topology/correspondence or genuine model cannot safely reuse that revision. Keep a legacy loader/template for accepted existing avatars; introduce explicit backend/template/appearance versions for new results. Old saves must remain available or clearly offered a non-destructive regeneration path. Their original photos were not retained, so genuine new reconstruction may require explicit re-selection. Never reinterpret old landmark arrays as model coefficients or silently overwrite/delete a legacy avatar.

Acceptance:

- Native regressions cover the personalized head in movement, all relevant hit regions, crouch/dodge/react, pause/results/retry, correct bounds, existing clipping and splatter cleanup. Include maximal legal customizations, not only the neutral head.
- S24 FE in airplane mode: choose local photo, reconstruct, orbit/zoom, customize, save/use, play, force-stop/relaunch/load, edit/reset/undo, delete, fallback. No model download, hidden network call or broad gallery permission is introduced.
- Measure total pipeline latency, per-stage time, process/native/managed/GPU memory, frame times and heat. Run 20 generation/save/delete cycles and 20 rounds, checking resource growth and stale callbacks. Existing proposed memory/latency budgets become acceptance claims only after physical measurement.
- Verify the actual final APK's signing, API/ABI, offline permissions, native alignment, retained types, models/licenses and stored task asset. Do not claim phone integration from an Editor screenshot or package inspection alone.

## Reproduction and test coverage gaps

The current audit is reproducible without a personal image:

1. From the repository root, run `C:/Users/asnau/AppData/Local/Python/bin/python.exe Builds/Phase11_VisualAudit/analyze_assets.py` with the existing local Python launcher. It reads prepared assets and bundled model metadata; it writes diagnostic JSON only under that audit folder. Inspect the face-submesh collapse/fold counts and the exact example triangles.
2. The native coordinate result was produced with `Phase11VisualReadOnlyAudit.Run` in the disposable Unity project. The helper source is in that project's `Assets/Editor`, not production. It instantiates the visual and a camera, measures the head skinning basis and destroys the clones; it does not save scenes/assets. Re-run only in the guarded disposable project using the installed Editor, `-batchmode -nographics -quit -executeMethod Phase11VisualReadOnlyAudit.Run`.
3. Algebraically evaluate the current baker/shader at alpha .5: observe .25 photo contribution rather than .5 in a common linear reference space. This does not require a model or a photograph.
4. After implementation approval, use the debug views above and an authorized local image on S24 FE to reproduce the exact reported visual failure and no-face cases. Record input/crop sizes and stages locally; do not reuse the existing game photo as an implicitly authorized test image.

`OfflineAvatarChecks.cs` currently uses canonical synthetic landmark coordinates and a repeated grid/skin-colored image. It checks deformation exists, body vertices are unchanged, 3D triangles remain outward at selected extremes, save/load/cleanup and gameplay work. It does not assert correct asymmetric UV mapping, UV triangle areas, real photograph registration, calibrated color/alpha, identity likeness, or small-face Android detection. Its illustrative atlas fixture is RGB24/opaque, while production creates a feathered RGBA atlas; it therefore cannot prove the production blend is correct. `OfflineImageRulesChecks.java` checks header/dimension/downsampling arithmetic, not EXIF codec behavior or MediaPipe inference. These gaps explain why earlier passes did not catch the reported quality failure.

## Approval boundary

Only this audit and disposable diagnostics are delivered. Production fixes, template regeneration, new head assets, model downloads, dependencies, training/export tooling, save migrations and an updated APK are **not approved or performed by this investigation**. Recommended first approval: Step 1 texture/mapping correction and its debug/acceptance tests, followed by Step 2 bounded detection work. Any genuine-model acquisition or new visual-head integration requires the separate Step 3 approval packet. Stop here pending the owner's decision.
