# Phase 11 offline architecture and model feasibility

22 November 2026, Asia/Calcutta. **Milestone 11.1A complete: documentation and feasibility research only. Implementation awaits approval.**

This direction supersedes the cloud architecture and OpenAPI proposal. No backend, account service, provider API, remote inference, runtime model downloads or server-generated bundles form part of this plan.

**Recommendation:** prototype native MediaPipe Face Landmarker in still-image CPU mode, then fit genuine geometry on a prepared FLAME 2023 Open-derived head, reusing the current Rocketbox body and Humanoid skeleton. Generate appearance and save parameters entirely on Android. **Fallback:** the same local measurements with a purpose-authored realistic head derived from the existing MIT Rocketbox mesh and bounded procedural deformation, if FLAME preparation or its terms prove unsuitable. The fallback still needs recognizable geometry; an unchanged generic head cannot pass.

This is technically plausible, not a demonstrated photorealistic reconstruction system. No authorized photo has been processed, model weights downloaded, library installed or Android prototype run. Likeness and phone performance are open acceptance gates.

## 1 Existing project and integration findings

Inspected the Phase 10 handoff, prior Phase 11 audit/OpenAPI, package manifest/cache documentation, settings, existing avatar assets/licenses, gameplay and preview integration, Editor setup/crouch tools and recorded test/build evidence. Reuse the earlier source inspection where files remain identical.

| Repository fact | Consequence |
| --- | --- |
| Unity 6000.6.8f1; URP17.6.0; InputSystem1.20.1; ARM64; minimum API26; automatic target SDK (last APK API36). | Pin native dependency versions; prove min-SDK/ABI/16-KiB page compatibility before integration. No implicit min-SDK increase. |
| com.unity.ai.inference 2.6.1 is already installed; its cached display name is Sentis, namespace Unity.InferenceEngine. | An available local runtime, not proof that any face-reconstruction graph works. Its license refers to Unity Terms of Service. |
| AvatarTargetDefinition accepts a prepared inactive target prefab with valid Human Avatar/controller and basic pose references. | Keep it as the offline fallback. A new head should preserve the existing skeleton and avoid runtime AvatarBuilder/retargeting entirely. |
| AvatarTarget owns explicit arm/leg/head/chest references, planted-leg crouch, procedural gait, cached hit proxies and bounded particles. | Prepared replacement head skins to the same Head/Neck bones; retain existing gameplay root, controller and caches. |
| TargetModeController configures one inactive target and only switches in Ready/Results. MovingTarget computes extents in Awake. | Assemble the personalized visual and safe bounds before activation; never swap during Playing/Paused. |
| AvatarPreviewUI already owns one camera/512-square RenderTexture, orbit, zoom, Face/Full body, Use avatar and Back. | Extend this modal and its resource handle rather than creating another preview. |
| Rocketbox model is one skinned renderer with multiple materials, not a ready separate swappable head. | Head removal/neck seam/weights/UVs need a prepared derivative; simply adding another head would duplicate visible geometry. |
| Existing source model/body/animations and MIT notice are present. No parametric head, correspondence map or prepared customization blendshapes exist. | Head preparation is real asset work still required before 11.1C. |
| Current APK includes INTERNET, ACCESS_NETWORK_STATE and BILLING; ProjectSettings submitAnalytics is 1. | Do not claim the whole current build is network-silent. Later disable analytics and verify a standalone offline manifest/package; no face data enters any SDK/telemetry. No such production change in this audit. |

Preserve all existing movement patterns, difficulty/dodges, camera/framing, scoring, photo clipping/global40 persistent splatters, avatar particles, audio/haptics, reduced motion, pause/retry and generic fallback. No local generation component should receive projectile data or change fairness.

## 2 Technology and license evaluation

### MediaPipe baseline

The official task supports still images, face landmarks, expression scores and transformation matrices. Use IMAGE mode with a bundled model asset, not a URL or Play-services model acquisition. Configure detection of at least two faces to reject multiple-face inputs; numFaces=1 alone cannot establish there was only one face. CPU first avoids a Unity/native GPU-context integration dependency. Native inference runs on a dedicated worker; result data returns through a small JNI bridge. [Task guide](https://developers.google.com/edge/mediapipe/solutions/vision/face_landmarker)

The official Face Mesh V2 model card describes 478 landmarks with relative depth, not measured metric skull geometry. Blendshape V2 produces 52 expression coefficients; these are not an identity shape basis. Transformation matrices also do not reconstruct a person's head. Models are priors, particularly for hidden/profile geometry. [Face Mesh model card](https://storage.googleapis.com/mediapipe-assets/Model%20Card%20MediaPipe%20Face%20Mesh%20V2.pdf), [expression model card](https://storage.googleapis.com/mediapipe-assets/Model%20Card%20Blendshape%20V2.pdf)

MediaPipe code is Apache2.0. The official Face Mesh, Blendshape and short-range BlazeFace model cards separately identify Apache2.0 for those weights. Before download, pin the exact task bundle/version, byte length, digest, internal files and notices; code licensing alone does not prove all auxiliary files' provenance. We did not download or inspect the bundle. No raw training dataset is needed for this baseline, and no rights to obtain Google's underlying datasets are implied. [Code license](https://github.com/google-ai-edge/mediapipe/blob/master/LICENSE), [BlazeFace model card](https://storage.googleapis.com/mediapipe-assets/MediaPipe%20BlazeFace%20Model%20Card%20(Short%20Range).pdf)

**Android compatibility gate:** the current Android Tasks setup guide specifies minSdk28, above this game's26. Do not assume old documentation stating24 applies to today's artifact. Before 11.1B dependencies, inspect the selected Maven artifact's manifest, transitive requirements, ARM64 native binaries and page alignment. Either prove a maintained compatible version at API26, or ask approval for an explicit support change; never suppress manifest checks or raise minSdk silently. A lightweight LiteRT-based reimplementation is possible but adds crop/ROI/detection/postprocessing work and is not automatically equivalent. [Current Android setup](https://developers.google.com/edge/mediapipe/solutions/setup_android)

No inference time, model-memory peak or Unity APK-size increment has been measured. Vendor mobile capability is not evidence for the owner's phone.

### MICA

MICA estimates neutral identity geometry through an ArcFace encoder and mapping network into FLAME shape. Its setup requires FLAME2020 and InsightFace assets; it is not an Android library. Source preprocessing aligns a 112-square crop and normalizes channels with mean/std127.5; those exact conventions matter. Export only the encoder/mapping graph, implement the FLAME geometry evaluation separately, and compare numerical outputs before considering mobile deployment. [README](https://raw.githubusercontent.com/Zielon/MICA/master/README.md), [model source](https://raw.githubusercontent.com/Zielon/MICA/master/micalib/models/mica.py), [preprocessing](https://raw.githubusercontent.com/Zielon/MICA/master/datasets/creation/util.py)

Its license permits specified non-commercial research, education and artistic uses, but restricts modification/third-party availability/distribution and prohibits other uses. Private hobby use is not blanket permission to convert/package everything. FLAME2020 has separate restrictive terms; InsightFace code is MIT but supplied training data/weights are restricted to non-commercial research. Dataset aggregation does not make those datasets freely reusable. No weights/datasets are approved. [MICA license](https://raw.githubusercontent.com/Zielon/MICA/master/LICENSE), [InsightFace policy](https://raw.githubusercontent.com/deepinsight/insightface/master/README.md)

ArcFace is a face-recognition-derived encoder. Even without matching a database, adopting it requires a deliberate interpretation of the user's no-facial-recognition constraint; it is excluded from the baseline. No identity embeddings will be created or saved by the proposed baseline.

ONNX feasibility: convolution/batch-normalization/PReLU/linear encoder and mapping operations are plausible export candidates. Full Python/InsightFace detection, FLAME loading, geometry and rendering do not transfer automatically. Exact graph export, casts, normalization, dynamic indexing, skinning and backend operator support remain untested. Desktop checkpoint/activation memory and mobile latency are unmeasured; do not promise a phone budget or a speedup from quantization. **Decision: deferred, not required.**

### DECA

DECA predicts shape, expression, pose, lighting and detailed face geometry from a photo. Its implementation includes ResNet50-based encoders, a detail generator, FLAME and rendering. It can extract photo texture; optional statistical albedo assets are separate. [README](https://raw.githubusercontent.com/yfeng95/DECA/master/README.md), [encoder source](https://raw.githubusercontent.com/yfeng95/DECA/master/decalib/models/encoders.py)

The code/model license has restricted research/education/artistic use and no-distribution/modification provisions similar to MICA. Its original FLAME and optional BFM-derived albedo are not covered by merely accepting the repository license. Training-dataset and checkpoint terms must be reviewed separately before any use; no raw dataset is needed or authorized for this prototype. [DECA license](https://raw.githubusercontent.com/yfeng95/DECA/master/LICENSE)

An ONNX export would isolate neural regressors/detail decoder; the Python/JIT/PyTorch3D rasterizer and UV sampling/normal/displacement pipeline need replacement or omission with disclosed quality loss. Potential trouble points include sampling operators, dynamic geometry, custom rasterization and platform-specific kernels—not a claim that every such op is unsupported. No export, parity, ARM64 build, peak-memory or latency result exists. Detailed wrinkles may bake source lighting/expression rather than identity. **Decision: deferred.** [Implementation](https://raw.githubusercontent.com/yfeng95/DECA/master/decalib/deca.py)

### FLAME and alternative head models

**FLAME2023 Open is distinct from FLAME2023/2020.** The official page identifies its Open release as CC-BY4.0 and provides a separate Open license; older listed models remain under the academic license. The Open page also states use restrictions, which must be read with the full package terms. Preserve attribution, license, modification notice and any packaged notices. Do not relabel old weights as Open or presume MICA/DECA coefficients are directly interchangeable. [Official model license](https://flame.is.tue.mpg.de/modellicense.html)

FLAME provides identity/expression variation with consistent head topology and articulated components. The site documents a conversion between the2023 and2023 Open expression spaces, reinforcing the version distinction. Use only the approved Open artifact and independently authored landmark correspondences/UV preparation if existing mappings are not clearly covered. Texture models, datasets and third-party fitting code each require their own licenses. [FLAME project](https://flame.is.tue.mpg.de/)

Primary asset strategy: offline development preparation converts the licensed numeric model into bounded Unity-ready arrays and a head mesh with UVs, selected shape basis, owned customization deltas and Head/Neck weights. That is preparation of a reusable prior; **every photograph's fitting, texture processing and customization still execute on the phone**. No Python, pickle parser, downloaded scripts, remote Unity worker or runtime AssetBundle is required.

Fallback: prepare a higher-quality realistic head derived from the already-present MIT Rocketbox asset, with authored shape controls and landmark correspondences. Keep original source unchanged and retain Microsoft attribution. The current 4,811-vertex full body is not by itself a suitable detailed parametric head. Retopology/additional authored geometry and quality review are still needed. An alternative statistical model such as Basel is not assumed free of research restrictions; no extra model is selected.

### Inference runtime decision

| Runtime | Finding | Decision |
| --- | --- | --- |
| Native MediaPipe Tasks | Runs its supported packaged pipeline locally, including its underlying inference implementation; managed via JNI. | First prototype candidate, CPU still-image, contingent on API/ABI/license artifact checks. Do not add a second standalone LiteRT package by default. |
| Installed Unity Sentis/InferenceEngine2.6.1 | Cached docs list ONNX opsets7–25 and backend-specific operator constraints; package is under Unity terms, not Apache/MIT. Its presence does not validate MediaPipe task bundles or arbitrary PyTorch code. | Retain existing package. First alternative for a separately approved compatible graph; no installation or conversion now. |
| ONNX Runtime Mobile | Native Android deployment and reduced/operator-specific builds available; MIT runtime, model licenses separate. Java/C++ bridge, JNI/IL2CPP and native dependency/telemetry review required. | Do not install. Consider only if a real approved ONNX graph fails the installed runtime. [Mobile guide](https://onnxruntime.ai/docs/tutorials/mobile/), [license](https://github.com/microsoft/onnxruntime/blob/main/LICENSE). |
| Standalone LiteRT | Apache2.0; Android Interpreter/CompiledModel choices have version-specific minimum APIs and delegates. | Possible Tasks compatibility fallback, not an extra default runtime. Bundle implementation locally; avoid Play-services/runtime downloads. [Android support table](https://developers.google.com/edge/litert/android), [license](https://github.com/google-ai-edge/LiteRT/blob/main/LICENSE). |

No runtime has been benchmarked for this feature. Select precise versions using artifact inspection and physical-device measurements, not a general “supports ONNX” claim.

## 3 Proposed offline architecture

System photo selection -> bounded local decode/orientation -> local preview and authorization -> native face measurements -> regularized head fitting -> UV appearance bake -> existing3D preview/customization -> private save -> existing gameplay.

### Input, lifecycle and privacy

- System picker on supported devices; system document-picker fallback where necessary. No broad gallery permission and no camera requirement. Prefer already-local images for airplane-mode QA; cloud-backed gallery items may be unavailable offline.
- JPEG/PNG only initially. Proposed bounds:10MiB encoded,20MP,8192 pixels/side; read dimensions before allocation, downsample to <=1024-side processing copy, honor EXIF orientation/mirroring, remove metadata on re-encoding. Never modify the original.
- Use a minimal Android library bridge for picker/decode/MediaPipe; keep generation in a creator operation scoped to Ready/Results. Call IMAGE inference on a worker, return bounded numeric results, dispatch Unity object/mesh/texture updates on the main thread.
- States: Selecting, Decoding, Detecting, Fitting, Texturing, Preview, Saving, Cancelled, Failed. Display stages, not invented percentage progress. Increment operation IDs so cancellation/background/close discards late callbacks. Cancellation may wait for one uninterruptible native call; dispose after it returns.
- Selected image and intermediates remain memory-only where practical; wipe/delete temporary copies after cancel/failure/save. No photo/landmark dumps or embeddings in logs, analytics, crash attachments, Git or test reports.
- Later offline build disables analytics and verifies the merged manifest has no INTERNET permission; use local developer profiling/USB. Audit SDK initialization and optional billing/network dependencies before claiming no hidden telemetry. Do not enable any cloud fallback.

### Genuine geometry fitting and appearance

1. Require exactly one sufficiently large, near-frontal, well-lit face. Reject missing/invalid detections, severe pose/occlusion and non-finite results. Use documented scores and explicit geometric checks; do not invent per-landmark confidence values.
2. Map selected stable landmarks to prepared head surface locations through owned barycentric correspondences. Estimate pose/scale/camera jointly; do not treat relative landmark depth as centimeters.
3. Optimize bounded identity coefficients against projected2D landmarks, weak relative-depth cues and shape/smoothness/symmetry priors. Separate expression from identity; require neutral input or robustly neutralize small expression cues. A single view cannot uniquely recover skull depth, ears or unseen profile.
4. Fit coarse-to-fine using a small identity basis and iteration/time caps; update only owned mesh vertices, preserving topology, UVs and bind weights. Recompute finite normals/tangents and bounds. Reject foldovers, implausible eye/mouth/neck geometry and invalid coefficients.
5. Project only visible facial pixels into prepared UVs using pose/occlusion tests. Exclude background/hair/clothing; eyes/teeth use owned geometry/materials. Fill hidden regions with explicit neutral/template priors and restrained symmetry; blend jaw/neck/skin tone. No claim of recovering unseen details or removing all baked lighting.
6. Use matte/controlled URP skin material and licensed hair presets. Infer no facial identity labels or protected attributes. Photo-derived texture supplements actual shape changes; a texture-only generic head fails acceptance.

### Rig and customization

Prepare a visual variant on the original skeleton with the old head removed, a watertight or covered neck transition and stable head/neck weights. Keep torso/limbs and existing Humanoid Avatar/controller unchanged. Bind all existing AvatarTarget references before activation; regenerate only owned visual resources. Validate the original body's rest geometry, feet and bone transforms remain unchanged.

The runtime evaluates head geometry once after fitting and only on slider changes; it does not run inference each frame. Keep the reconstructed neutral mesh immutable as the reset basis. Store customization independently with zero defaults: nose size/width, eye size/spacing, cheeks, forehead, jaw, chin, mouth width and smile. Clamp combinations, preserve eyelids/eyeball placement, neck seam and positive triangle orientation. Smile should be an authored expression delta; identity PCA coefficients are not automatically meaningful UI controls.

Head hit sphere remains an owned collider following the existing head bone; extreme head customization must remain inside a tested envelope or trigger bounded proxy adjustment before gameplay. No changes to projectile/scoring or motion scheduling. Preview and gameplay share validated asset data with explicit resource ownership; preserve one preview camera/RenderTexture.

### Local storage contract

Propose offline.avatar/1 with template/model/correspondence revision, bounded identity coefficients, separate customization coefficients, hair/palette selection, texture format/dimensions/length/digest and compatibility metadata. No original photo, external path, script, serialized GameObject, executable model, arbitrary mesh or network URL in saved records.

Private app storage, excluded from backup; versioned metadata plus bounded PNG/JPEG appearance atlas. Fixed app-owned mesh/template reconstructs geometry. Save to an app-owned temporary file then atomically rename/replace a committed record; recover stale temporary files on startup. Validate finite/range/count/schema/path and decoded texture limits before load. Digests detect corruption, not authenticity. Save/select/delete only outside active gameplay; never store binary data in PlayerPrefs. Delete removes textures/config/cache and releases preview/gameplay handles before safe fallback; original gallery file stays untouched.

## 4 Exact proposed changes after approval

No production changes are made by11.1A.

| File or asset | Planned purpose |
| --- | --- |
| New Assets/Scripts/OfflineAvatars/AndroidFaceBridge.cs | Local picker/native inference requests and bounded callbacks. |
| New Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/ | Java/Kotlin activity/worker bridge and one pinned inference dependency; reviewed manifest/Gradle/proguard/native libraries. |
| New approved bundled model + LICENSE/NOTICE/provenance manifest | Offline inference; download only after explicit approval and artifact review. |
| New FaceMeasurements.cs, ParametricHeadFitter.cs, OfflineAvatarData.cs, OfflineAvatarStore.cs in OfflineAvatars | Pure validation/fitting/shape data, cancellation, versioned bounded atomic persistence. Split resource assembly only if needed. |
| New Assets/_Project/Avatars/OfflineHead/ | Approved prepared head basis/UVs/landmark map/skin weights/owned morphs/materials/hair; preserve generic assets. |
| New Assets/Editor/OfflineHeadPreparation.cs | Deterministic reusable-template preparation and licenses/budget checks; no personal photo processing in Editor required. |
| AvatarPreviewUI.cs / RoundUI.cs | Extend existing modal with local-photo authorization/stages/sliders/reset/save/delete and Back cancellation, retain existing preview navigation. |
| TargetModeController.cs / AvatarTarget.cs | Minimal inactive personalized visual selection/binding/cache reset with unchanged generic fallback. |
| AvatarTargetDefinition.cs, only if needed | Reusable readiness validation with complete head/leg/proxy requirements; retain current definition GUID. |
| ProjectSettings/ProjectSettings.asset and offline Android manifest/build configuration | Scoped analytics disable/network-permission policy after package audit; minSdk unchanged unless separately approved. |
| New Tests/OfflineAvatarChecks.cs / Assets/Editor/OfflineAvatarChecks.cs, existing runners | Pure reconstruction/storage validators and native lifecycle/gameplay regression checks. |

No backend or OpenAPI client. No runtime downloaded rig. No movement/scoring/splatter/camera/scene rewrite. All new Unity assets receive metadata; retain originals, GUIDs and licenses.

## 5 Measurable acceptance gates

These are proposed targets, not results.

| Gate | Required evidence |
| --- | --- |
|11.1B local measurements | ARM64 physical phone; cold start in airplane mode with Wi-Fi/data off and no cached model download; local JPEG/PNG selection; exactly-one-face validation, orientation, cancellation/background/no stale callbacks. No3D likeness claim. |
|11.1C actual geometry | Different authorized photos produce different neutral vertex geometry with zero customization. Inspect wireframe/front/three-quarter/profile. Owner/subject approves recognizable likeness at least in front/three-quarter; hidden profile uncertainty documented. Texture-only or generic placeholder fails. |
| Fit plausibility | Tentative normalized stable-landmark reprojection RMS <=5% interocular distance on accepted near-frontal inputs; finite coefficients/vertices, no face foldovers, closed neck seam and bounded head. Landmark score alone is not likeness evidence. |
|11.1D customization | All controls reversible, zero/reset restores base vertices within1e-5m, persistence round-trip, no eye/neck failure across tested joint extrema. Real-time preview updates target <=100ms on test phone. |
|11.1E gameplay | Existing four movement modes, grounded walk/crouch/dodge/react, all three scored regions, audio/haptics/reduced motion, pause/results/retry, photo fallback and global40 stamps pass unchanged. |
| Geometry/render budget | Proposed added head <=10k vertices/20k triangles, <=2 extra materials, one <=1024-square face atlas; whole avatar <=30k triangles, <=6 material slots. Budget fitting hair/eyes/body together. |
| Memory/latency | Prototype targets <=256MiB extra peak during generation, <=64MiB retained extra, <=15s local generation after decode on agreed owner device. No model size/time claim until measured. Measure RSS/native/managed/GPU, not just C# heap. |
| Responsiveness | Main-thread work chunked; UI remains responsive, no application-not-responding; cancel acknowledges UI within250ms and cleans after current native call returns. No inference while playing. |
|11.1F endurance |20 create/accept/delete cycles and20 rounds with no monotonic resource growth after warmup, no duplicate preview resources; physical phone frame-time/thermal logs, tentative gameplay p95<=33.3ms. |
| Privacy/offline | No INTERNET permission in the tested standalone package, no photo/facial-data logging/analytics; generation/save/load/restart/delete/gameplay succeeds offline. Android picker may require an already-local gallery item. |

Automated cases: corrupt/truncated/oversized/rotated JPEG/PNG, unsupported format, zero/multiple faces, missing/NaN landmarks, invalid coefficient dimensions/ranges, invalid template/bone maps, mesh bounds/foldover failures, slider combination limits/reset, atomic-write interruption/schema mismatch/corrupt texture/path traversal, delete/cancel races and resource cleanup. Use synthetic buffers/numeric fixtures for nonvisual tests; personal likeness evaluation needs separately authorized photographs and is never inferred from a unit-test pass.

## 6 Blockers and limitations

1. **Physical phone details and access are unknown.** Need owner model, Android version, RAM and device testing before choosing API/runtime and declaring performance.
2. **API26 versus current Tasks API28.** Resolve with exact artifact metadata/native build or explicitly approved support change. No dependency version is claimed integrated.
3. **Approved model acquisition pending.** User approval required before any weights, even the small face landmark bundle. Record official URL/version/size/hash/license before installation. No MICA/DECA downloads.
4. **Head prior preparation pending.** FLAME2023 Open must be obtained from its official source, licensed/noticed and inspected; its UVs, correspondence and body seam are not prepared assets in this repository.
5. **No authorized test photograph yet.** Do not reuse the existing child photo or search personal folders. Explicit selection/authorization is required before local processing; no uploads at any stage.
6. **Quality is uncertain.** MediaPipe-plus-fitting can estimate proportions but cannot guarantee identity-specific profile/photorealism. If11.1C fails likeness review, report failure; do not rename a generic/customizable head as reconstruction.
7. **Advanced model limits.** MICA/DECA have separate license, face-recognition, conversion and memory issues; switching to them is not an automatic fallback.
8. **Existing network/analytics settings.** Offline feature design does not prove the current whole app is silent. Packaging and SDK initialization need a scoped later audit and offline build validation.

## 7 Milestone handoff

- **Status:**11.1A feasibility complete.11.1B–F not implemented.
- **Files:** new report; small superseded-status notices on the old cloud audit and OpenAPI document. Historical proposal retained.
- **Dependencies added/downloaded:** none. No weights, new SDK, photo, head mesh or fitting code installed.
- **Checks performed:** actual manifest/cache/license/source inspection and authoritative research; SHA256 comparison of all282 production files found zero changes. All seven report sections and required technology coverage passed structural checks. The historical OpenAPI JSON parsed and its superseded marker/report link passed. These are documentation/integrity checks, not a model/runtime test. No neural inference, native integration, new gameplay test or APK build run.
- **Existing results:** Phase10 recorded21 new native checks,23 existing Play Mode checks and57 project checks passed; these were not rerun for this documentation-only milestone and do not validate offline personalization.
- **Unverified:** likeness, geometry fitting, exact task/bundle compatibility, model-package auxiliary licenses, phone time/memory/thermals, storage/cancellation/native lifecycle and offline end-to-end.
- **Android status:** current project remains ARM64/API26. No personalized-avatar APK exists. Previous emulator installation stalled; physical-phone gameplay is still unverified.
- **Manual steps now:** review this proposal. No Unity Inspector changes, downloads, API accounts or configuration commands are needed.
- **Next milestone:**11.1B only after approval. First settle owner phone/API support and present pinned dependency/model download details for approval; then build local picker/measurements prototype.11.1C requires a separately prepared head and visual-quality gate.
- **Approval requirement:** revised prompt says “Milestone11.1A ... Do not modify production code. Stop for approval.” No implementation or weight downloads begin before confirmation.

