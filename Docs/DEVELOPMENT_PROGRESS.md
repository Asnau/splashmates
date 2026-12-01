# Splat! / SplashMates development progress

## Phase 11 offline landmark prototype

22 November2026: user approved11.1B and the pinned offline model/SDK downloads; test phone identified as S24 FE. Added Android system selection, local permission/preview, bounded orientation-aware decoding and real MediaPipe CPU landmark inference, integrated into the existing Creator. No personalized3D head or cloud pipeline. Final Unity build and APK verification passed; package has no internet or broad-gallery permission and includes the exact uncompressed model. Checks:1,867,582 existing assertions,26 new C# checks,70 Java image-rule checks,11 native UI checks,21 arena checks,23 gameplay checks and57 project checks passed. Initial disk/memory build failures were resolved and retained in logs. Physical-phone inference/airplane-mode/performance acceptance remains pending. See [Phase11.1B handoff](PHASE11_1B_OFFLINE_LANDMARKS.md) for the new APK, exact files, limitations and phone steps.11.1C–F are not implemented.

## Phase 10 offline batch completed

22 November 2026: implemented grounded X/Z movement with four path patterns and conservative obstacle/camera/floor checks, velocity-facing and stepping, arcade room artwork/lighting, and an offline Avatar Creator with real orbit/zoom/face/full-body preview and selection. User deferred personalized assets/services. Verification: 1,867,582 source/helper/asset assertions, 21 new native offline checks, 23 existing Play Mode checks, 57 native project checks, actual UI/arena captures, successful Android build and final package/signature/license verification. Final debug APK is 111,126,923 bytes. Emulator transfer completed but installation stalled; no emulator gameplay or physical-phone pass is claimed. See [PHASE10_OFFLINE_HANDOFF.md](PHASE10_OFFLINE_HANDOFF.md) for exact files, artifact digest, Inspector settings and testing steps.


## Phase 10.1 crouch and grounding

Implemented 21 November 2026 after architecture approval. Coordinated hip/knee/ankle posing keeps the physics root fixed, and the existing three hit proxies follow the animated body. Final checks: 1,132,339 source/helper/asset assertions, 305 native sampled poses, 120 accumulation frames, 57 native preview checks and 23 isolated Play Mode checks passed. Knee flexion measured 75.93 degrees, hips lower 0.21995 m, lowest sampled mesh point remains 0.015709 m above floor, maximum ankle drift 0.006600 m. A real Play Mode side view was inspected. User animation-quality approval and physical Android QA remain pending; no new APK was built. See [PHASE10_1_CROUCH_HANDOFF.md](PHASE10_1_CROUCH_HANDOFF.md) for exact files, Inspector values, evidence and Unity testing steps.


Status reflects code inspection, compilation checks, and explicit user reports separately.

## Phase 9 remainder — current work

User confirmed Phase 9.1 works in PC Play Mode and authorized the rest together. Dynamic traversal/dodges/difficulty, explicit target modes and a licensed generic Humanoid avatar are implemented. **1,132,324 source/helper/asset assertions passed**, **56 native preview checks passed**, and the final isolated Play Mode run passed **19 checks**, including a real hit during a dodge, correct visual-facing and relaxed-arm contracts. Five GPU pose captures caught and corrected root-height/floor/arm issues; user motion-quality approval remains pending. The final development APK built successfully and passed packaged metadata, debug signature and bundled-license verification (110,926,015 bytes); installation/device testing remains pending. Duplicate photo collider was disabled only after actual remaining-collider collision/scoring tests passed. See [PHASE9_REMAINDER_HANDOFF.md](PHASE9_REMAINDER_HANDOFF.md) for the complete scope and evidence. Physical-device QA remains pending; earlier “licensing blocks all native validation” statements are historical.

## Phase 9.1 current status — 13 November 2026

Moving PhotoStand is implemented with a kinematic interpolated Rigidbody, bounded horizontal traversal, round reset, pause/results gating and direct target-local splatter attachment. **44,577 source/helper/asset assertions passed** and runtime/Editor tools compiled. Both original photo colliders remain enabled pending native collision/scoring verification. Unity licensing blocks native/Play Mode validation; the earlier native report and APK predate Phase 9.1. No Milestone 9.2 work was performed. See [PHASE9_1_HANDOFF.md](PHASE9_1_HANDOFF.md) for exact files, configuration, test evidence and Play Mode steps. Older sections below describe earlier milestones.

For a consolidated account of all completed work and remaining analysis items, start with [PROJECT_REVIEW.md](PROJECT_REVIEW.md).

## Latest batch handoff

See [FINAL_HANDOFF.md](FINAL_HANDOFF.md) for the consolidated implementation, file list, build instructions and current limitations, and [QA_CHECKLIST.md](QA_CHECKLIST.md) for precise Editor/phone verification steps. Historical entries below retain the evidence available at their original stage; the latest table and handoff take precedence for current status.

The user authorized all remaining first-release work together. No stop-after-each-task confirmation was required for this batch. The implementation is complete; physical-device signoff and production release gates are not complete.

| Task | Status | Evidence / remaining checks |
| --- | --- | --- |
| 0.1 Project inventory | Verified | Read-only inspection: Unity 6000.6.8f1, URP 17.6.0, Input System 1.20.1, input backends originally both enabled (now New Input System only), Android build profile, Mobile rendering pipeline. Existing Git changes left untouched. |
| 0.2 Compare baseline scripts and links | Verified | Inspected launcher, impact, splatter code, scene references, and projectile prefab. Prefab is under Assets/_Project/Prefabs/Projectiles. |
| 0.3 Editor Console and runtime references | Partly verified | Compilation, saved-scene missing-script/reference checks, native preview checks and actual Android build passed. Full final-batch Play Mode/phone Console validation remains pending. |
| 0.4 Baseline smoke test | In progress | User confirmed throwing with splatter and 40-splatter cap in PC Play Mode. Surface-by-surface checks and Console review remain pending. |
| 1.1 SplatterContainer | Verified | User screenshot shows generated splatters grouped beneath the identity-transform container. |
| 1.2 Bounded pattern variation | Verified | Four reusable textures/materials; user confirmed separate material assignments and subsequently approved appearance in PC Play Mode. Compilation and selection-index checks passed. Android performance remains unprofiled. |
| 1.3 Shape refinement | Verified | User approved the smaller irregular body, clustered droplets, and restrained trails in PC Play Mode. |
| 1.4 Color readability | Verified | Corrected opacity mapping, then added restrained red/brown color and thickness variation. User said it looks good now. |
| 1.5 Placement refinement | Verified | User confirmed placement works as expected after the box-edge normal correction and explicit photo bounds. PC containment checks passed by user report; Android profiling remains pending. |
| 1.6 Full resource lifecycle cleanup | In progress | Implementation compiled; user confirmed the supplied PC Play Mode cleanup checks work as expected, including container deletion/recreation and repeated sessions. Scene unloading and measured memory stability remain unverified. |
| 2.1 Configurable throw cooldown | Verified | User confirmed the supplied cooldown checks work as expected in PC Play Mode. Default 0.15 seconds; 0 disables throttling. Unity C# 9 compilation passed. |
| 2.2 Aiming accuracy | Verified | User reported completion of the supplied PC Play Mode checks. Default-on shallow-arc compensation is switchable in the Inspector. Unity C# 9 compilation and 14 trajectory cases passed; Android accuracy/device testing remains pending. |
| 2.3 Missed-projectile cleanup | Verified | User confirmed completion of the detailed PC Play Mode lifetime/distance cleanup and normal-impact checklist. Defaults are 8 gameplay seconds and 60 m from spawn; both exposed on prefab. All gameplay scripts compiled together. Android long-session profiling remains pending. |
| 3.1 Scoring rules | Verified | User confirmed photo-only scoring works in PC Play Mode. Base award is 10 points, configurable on ScoreTarget; non-photo hits earn nothing. |
| 3.2 Target scoring | Verified | User confirmed the scoring/reset checklist works. GameScore on Gameplay, ScoreTarget on PhotoSurface, guarded first-impact notification from TomatoImpact. Android tests remain pending. |
| 3.3 Combo/streak rules | Verified | User confirmed the supplied combo checklist works in PC Play Mode. Defaults: 3-second inter-hit window, 3 hits per multiplier tier, maximum x3. Miss/timeout/reset behavior accepted by user report; Android checks pending. |
| 3.4 Timed round flow | Verified | User confirmed the 45-second round checklist works as expected in PC Play Mode, including Start, HUD, Results cutoff, and Retry resets. Compilation and clock/combos tests passed; Android device/layout/performance checks remain pending. |
| 4.1 Throw and impact audio | Verified | User confirmed audio works as expected in PC Play Mode. Three replaceable synthetic clips, four reusable voices, Inspector settings, and round gates accepted. Android latency/device listening remains pending. |
| 4.2 Restrained hit feedback | Verified | User confirmed the photo brightness pulse works as expected in PC Play Mode. Defaults: 0.14 seconds, 25% boost; appearance/restore accepted by user report. Android rendering remains pending. |
| 4.3 Score popups and combo feedback | Verified | User confirmed popup/combination feedback works as expected in PC Play Mode. Six reused labels, bounded placement, HUD tier emphasis, and round clearing accepted. Android readability/profiling remains pending. |
| 4.4 Sound/vibration preferences | Partly verified | User confirmed PC toggle/audio/persistence checks. Defaults: sound on, vibration off. Final APK VIBRATE permission verified; physical Android haptics remain pending. |
| 5.1 Pause/resume and basic menu flow | Verified | User confirmed supplied PC Pause/Resume checks work as expected, including frozen timer/physics, settings, Escape, and normal restart. Native app background/device Back checks remain pending. |
| 5.2 Score/time/combo HUD | Verified | Existing HUD was implemented during Tasks 3.4/4.3/5.1 and accepted through user PC round/combo/pause checks. No duplicate HUD added; Android screen/accessibility/device checks remain pending. |
| 5.3 First-play tutorial | Verified | User confirmed the supplied tutorial/menu/persistence checks were completed in PC Play Mode. First-view dismissal, Help replay, and preserved round state accepted; physical Android checks remain pending. |
| 5.4 Responsive UI and input blocking | Verified on PC | User confirmed completion and testing. Batch expansion with volume/reduced-motion controls compiled and bounds-tested; updated rendered UI and Android checks remain pending. |
| 6.1-6.3 Android input/configuration | Implemented | Installed Input System handles mouse/touch, gesture/UI filtering and Back navigation. Existing landscape orientation retained. Physical-device checks pending. |
| 6.4 Android player | Build verified; device pending | Actual Unity Android development APK succeeded. Packaged ID, minimum API 26, target 36, ARM64, VIBRATE and debug signature verified. No phone connected; installed gameplay remains unverified. |
| 7.1-7.5 Performance/resilience | Partly verified | Native texture measurements, startup preparation, shared resources, bulk upload and Android compilation checked. Physical-device frame time, sustained memory and logs remain unverified; no speculative quality tuning. |
| 8.1-8.4 QA/accessibility/review | Implemented; device/owner checks pending | Regression runner: 1,360 passing assertions. Native Unity preview: 34 checks, no errors. APK metadata/signature checks passed. Persistent reduced motion/master volume and QA checklist added. Existing IAP contributes BILLING; owner dependency/icon/license review pending. |
| 8.5 Production release | Pending release gates | Development APK only; device signoff, owner artwork/license review, production signing and release approval outstanding. |
| Optional extensions / future backlog | Deferred as planned | Variable strength, pooling without measured need, moving targets, rooms, cosmetics, analytics and leaderboards are not first-release prerequisites. |

## Task 1.2 implementation

- Changed Assets/Scripts/TomatoSplatterEffect.cs only for gameplay code.
- Preserved collision behavior, projectile physics, darker colors, impact sizing, hierarchy parenting, and the 40-splatter cap.
- Generate four patterns once on first impact; subsequent impacts reuse shared materials instead of generating new textures/materials.
- No scene/prefab changes or new dependencies.
- GPU pixel storage: 4 x 256 x 256 x 4 bytes = 1 MiB, excluding Unity object overhead. CPU pixel copies are discarded after upload.
- Shader lookup failure now returns before spawning a splatter with a missing material.

## Verification performed

- Compiled TomatoSplatterEffect.cs against the installed Unity 6000.6.8f1 Core, Physics, Mathematics, and netstandard reference assemblies successfully.
- Checked all four previous pattern indices and each allowed selection offset: results stay within 0–3, never repeat the previous pattern, and reach all other patterns.
- Unity Play Mode, Android builds, visual checks, and profiling have not been run by the assistant.

## Task 1.2 manual test

1. Open Assets/_Project/Scenes/GameScene.unity and restart Play Mode.
2. Throw 10–15 tomatoes at separated spots on the photo and walls. Look for different droplet arrangements, beyond rotation and size changes.
3. Select splatter children inside SplatterContainer. Renderer shared material names should range from M_TomatoSplatter_1 through M_TomatoSplatter_4. Consecutive impacts should use different material names.
4. Throw more than 40 times. Confirm only 40 children remain after destruction completes and that no additional pattern materials are created.
5. Confirm colors, sizing, projectile behavior, and impact placement remain familiar. Check the Console for errors.
6. Note any pause on the first impact: four textures now generate there rather than one. Device profiling and moving generation to a loading stage remain future work if needed.

Known limitation: a fixed set of four patterns intentionally repeats during longer sessions. Complete resource cleanup across scene reloads is still pending Task 1.6.

## Task 1.2 follow-up: missing material report

- User screenshot shows a TomatoSplatter Mesh Renderer with None (Material); variation remains unverified.
- Inspected ProjectSettings/EditorSettings.asset: Domain Reload is disabled. This makes surviving static arrays with destroyed Unity objects a possible cause; the screenshot does not establish the cause.
- Updated TomatoSplatterEffect.cs to validate each cached material and its base texture before creating a splatter. Missing entries are regenerated; valid entries are reused. This also recovers a partially initialized cache.
- Recompiled successfully against installed Unity 6 assemblies. Runtime recovery has not been tested inside Unity.
- Retest with newly generated splatters after restarting Play Mode, then stop/start Play Mode again and repeat. Check assigned material names and Console errors. Existing objects with missing materials are not retroactively repaired by this change.
- User subsequently confirmed separate M_TomatoSplatter_1 through M_TomatoSplatter_4 assignments in Play Mode. Material assignment is verified by user report; visual pattern approval, repeated-session resilience, and performance remain unverified.

## Single-hit readability adjustment (Tasks 1.3/1.4, implemented—unverified)

- User reported individual hits were barely visible and required overlapping impacts.
- Increased main blob radius from 0.24–0.32 to 0.32–0.38 texture units. Outer quad dimensions and impact sizing are unchanged. The earlier assertion that the centers were already opaque was incorrect; see the opacity correction below.
- Changed the first SmoothStep argument from 0.88 to 0.94, mistakenly treating it as an edge threshold. This reduced maximum opacity from 12% to 6%; this change has been superseded by the correction below.
- Darkened center red from 0.65 to 0.52 and edge red from 0.26 to 0.20, with corresponding green/blue adjustments.
- Compilation against installed Unity 6 assemblies passed. No extra textures, materials, dependencies, or scene changes.
- Visibility is not verified. Restart Play Mode after compilation and compare single, separated hits on photo and wall. If still faint, inspect a Game-view screenshot and Console before further visual tuning; actual runtime rendering/placement may require investigation.

## Opacity formula correction (implemented—unverified in Play Mode)

- User Game-view screenshot confirmed many splatters under SplatterContainer with almost no visible photo marks. Hierarchy organization is now verified by screenshot.
- Identified a mathematical error present in the original generator: Unity Mathf.SmoothStep interpolates between from/to; it does not remap between edge thresholds. The expression 1 - SmoothStep(0.94, 1, distance) produced at most 0.06 alpha, including at the center. The earlier 0.88 version produced at most 0.12.
- Replaced it with edgeFade = InverseLerp(0.88, 1, distance), then alpha = 1 - SmoothStep(0, 1, edgeFade). Center opacity is now 1, the outer edge fades, and exterior opacity is 0. No other gameplay code changed in this correction.
- Compiled the splatter script successfully against installed Unity 6000.6.8f1 assemblies.
- Extracted the corrected expression from the actual source into a temporary executable and ran it with Unity's installed Mathf implementation using the bundled .NET runtime. Passed core/edge/exterior assertions and 1201 samples for bounded, monotonically decreasing opacity. Confirmed the previous formula returned 0.060000002 at the center.
- Unity Game-view appearance is still unverified. Stop Play Mode, allow compilation, restart, and throw one tomato at a clean part of the photo. Check that a single hit creates a solid mark. Evaluate shape only after opacity is verified; no claim of realistic appearance yet.

## Organic shape and restrained color pass (Tasks 1.3/1.4, implemented—unverified)

- User confirmed the opacity fix improved visibility; screenshot showed overly solid red disks and needle-like streaks. Visual approval is still pending.
- Changed only Assets/Scripts/TomatoSplatterEffect.cs for runtime code. Reduced main radius from 0.32–0.38 to 0.22–0.28; added slight asymmetry and five overlapping body lobes. Small outer droplets now use shorter outward trails.
- Baked Perlin variation into boundaries, red/brown color, and thickness. Dense areas use 65–90% alpha before edge fading, rather than uniformly opaque red. This is an intentional reduction after fixing the former 6% opacity bug.
- Preserved the corrected InverseLerp/SmoothStep mapping, with a softer edge from 0.80 to 1 normalized distance. Baked rotation axes once per pattern to avoid trigonometry per pixel.
- Four shared patterns, texture dimensions, collider behavior, projectile physics, impact sizing, and 40-splatter cap unchanged. Added noise calculations occur only during pattern generation; first-hit generation cost remains unprofiled.
- Unity 6 assembly compilation passed. Updated source-expression opacity tests passed core/midpoint/exterior and 1201 monotonic samples. No Unity visual or Android profiling test performed by assistant.
- Verify after stopping Play Mode and compiling: compare single separated photo/wall hits, then several overlapping hits. Check for smaller irregular marks, color variation, restrained trails, and readable photo detail through thinner sauce. This remains a flat procedural quad effect; it does not simulate liquid flow or surface wrapping.

## Task 1.6: generated resource ownership and cleanup

- User approved the organic shape/color pass before this task.
- Updated Assets/Scripts/TomatoSplatterEffect.cs to track its four generated textures explicitly, bind texture/material arrays to the runtime container, and clear its queue, cached arrays, container references, and previous pattern index on container destruction. Retired textures are also destroyed when invalid cache entries are rebuilt.
- Added Assets/Scripts/SplatterContainerCleanup.cs and its .meta. The component attaches automatically to SplatterContainer. It owns only generated resources, destroys them on teardown, and retains serialized ownership references through Editor script reloads. It uses deferred destruction during play and immediate destruction for its owned resources outside play.
- Container children are removed by Unity; any tracked splatters manually detached from the container during play are also removed. An older container's callback cannot reset a newer container's static cache.
- No scene/prefab edits, dependencies, rendering changes, physics changes, or limit changes.
- Verification performed: both changed/new runtime scripts compiled together successfully against installed Unity 6000.6.8f1 assemblies. Lifecycle callbacks and memory behavior have not been exercised in Unity by the assistant.

### Unity verification for Task 1.6

1. Stop Play Mode and allow both scripts to import and compile. Enter Play Mode and throw several tomatoes.
2. Select SplatterContainer; confirm Splatter Container Cleanup is attached automatically and splatters retain their approved appearance.
3. During Play Mode only, delete the runtime SplatterContainer from the Hierarchy. Confirm its marks disappear and Console shows no exceptions.
4. Throw again. Confirm a fresh container and splatters appear, with one of the four materials assigned.
5. Stop and start Play Mode three times, throwing in each session. Check for missing materials, exceptions, and unexpected extra containers. Recheck the 40-splatter cap.
6. When a scene-loading flow is available, unload/reload GameScene and repeat. Confirm resources do not grow across repeated sessions with Unity's memory profiler; memory stability is not claimed from compilation alone.

Task 1.5 remains pending for targeted frame-edge/corner checks. Flat quads do not wrap around frame corners; this task does not alter placement or collision behavior. Recompiling scripts while actively playing can still reset the static queue; use stop/compile/start for normal verification.

- Task 1.6 user verification: user reported "done and working as expected" after the container deletion/recreation and repeated Play Mode checklist. PC runtime cleanup checks are verified by user report. Actual scene-unload and Android memory profiling checks remain pending.

## Task 1.5: placement at rectangular surface edges

- Inspected actual frame box dimensions (side pieces 0.1 units wide), photo quad mesh colliders, impact callback, and current normal offset. Previously every hit rendered a full quad regardless of surface boundaries.
- Assets/Scripts/TomatoImpact.cs now passes the struck collider to the visual effect; first-impact guard, impact strength, collision handling, and projectile destruction are unchanged.
- Assets/Scripts/TomatoSplatterEffect.cs accepts an optional surface collider, reduces the normal offset from 0.015 to 0.003 units, and substitutes clipped geometry only for supported edge hits. Existing three-argument source calls remain compatible.
- Added Assets/Scripts/SplatterPlacement.cs plus .meta: clips the stamp polygon to the struck BoxCollider face or verified four-corner, planar rectangular MeshCollider. Retains interpolated UVs and impact location rather than shrinking/stretching the texture. Unclipped hits retain the shared Quad mesh. Bounds are evaluated in collider-local coordinates before the visual surface offset.
- Added Assets/Scripts/SplatterMeshCleanup.cs plus .meta: only clipped splatters own a generated mesh, released when the splatter is destroyed by the cap, container deletion, or normal scene teardown. Shared primitive meshes are never destroyed by this component.
- No scenes, prefabs, materials, texture generation, physics settings, or scoring/input behavior changed. Appearance changes are limited to boundary clipping and the smaller surface offset.
- Compiled all five relevant scripts together using Unity's bundled Roslyn C# 9 compiler and Unity 6000.6.8f1 reference assemblies successfully.
- Ran seven numerical tests against the actual compiled private clipping method, using installed Unity vector interpolation: interior, single edge, corner, thin frame, no overlap, exact boundary, and rotated stamp. All passed expected area, vertex count, bounds containment, and UV interpolation assertions. Temporary harness is under Temp and adds no game dependency.
- Actual collider integration, rendered mesh winding/UV appearance, destruction callbacks, and Android frame time still need Unity verification.

### Unity verification for Task 1.5

1. Stop Play Mode, allow new scripts to import/compile, and restart GameScene.
2. Hit the photo center and a broad wall. Confirm approved pattern, size, color, and variation remain familiar.
3. Hit close to all four photo edges and frame corners. Confirm splatters stop at the struck rectangular face and do not float across gaps. Frame hits can leave narrow strips because only the narrow face is coated.
4. Hit side/top faces of the frame and the wall/floor junction. Check alignment and visibility from the Game and Scene views. Watch for flickering or marks hidden by the surface after the offset reduction.
5. On edge hits, inspect Mesh Filter for TomatoSplatter_Clipped and the automatically added Splatter Mesh Cleanup component. Interior hits should retain Quad.
6. Make over 40 impacts including edge hits, then delete the runtime container and throw again. Verify the cap and regeneration still work, and check the Console for errors. Repeat stop/start Play Mode.

Limitations: this clips flat stamps; it does not wrap sauce onto neighboring faces. Spheres, curved meshes, nonrectangular meshes, unreadable meshes, and blended corner normals use the previous unclipped quad approach with the new offset. No claim of universal decal support or measured Android performance.

## Task 1.5 follow-up: image edges bypassing clipping

- User confirmed border clipping works but provided a screenshot showing image splatters extending past the photo. Photo clipping is not yet verified.
- Inspected scene: PhotoSurface uses Unity's built-in Quad (mesh fileID 10210) for its renderer and MeshColliders. The original MeshCollider eligibility path rejected meshes on readability/vertex-count/padded-bounds checks before clipping. Unlike BoxCollider borders, this was a silent full-quad fallback. The exact runtime rejection condition has not been captured in Unity.
- Changed only Assets/Scripts/SplatterPlacement.cs for runtime code: recognize the actual built-in Quad resource by reference and use its known 1x1 XY geometry bounds. This bypasses mesh metadata restrictions for this known shape without depending on the object name or changing collision geometry.
- Readable custom four-corner meshes now derive bounds from vertices, so padded render bounds cannot cause a flat rectangle to be rejected. Nonrectangular/nonplanar geometry still falls back safely.
- Existing working frame BoxCollider path, UV interpolation, textures, cleanup, offset, and 40-splatter cap are unchanged. No scene or prefab modifications.
- All five relevant scripts compiled together successfully with Unity's bundled C# 9 compiler. Ran the seven existing clipping cases plus photo-rectangle bounds eligibility and nonrectangular/nonplanar rejection checks against actual compiled methods; all passed. Native collider dispatch and built-in resource identity still need a Play Mode check.
- Retest after stop/compile/start, using fresh hits near the photo's top/right/bottom/left edges and corners. Old splatters are not retroactively clipped. Select a fresh photo-edge mark: Mesh Filter should show TomatoSplatter_Clipped. Recheck a frame-border hit as a regression check and review the Console.

## Task 1.5 follow-up: diagonal mesh-edge contact normals

- User reiterated that border clipping works but PhotoSurface clipping still fails. Runtime photo clipping remains unverified; the previous resource-identification fix alone did not cover all rejection paths.
- Found an earlier gate that rejected any collider normal not aligned to a local axis before reaching the mesh/Quad path. Sphere collisions near a mesh edge can produce diagonal normals, which would silently bypass clipping even for a recognized photo Quad.
- Updated SplatterPlacement.cs so rectangular mesh planes and their bounds derive from geometry independently of contact-normal axis alignment. Kept the BoxCollider path's behavior intact.
- Updated TomatoSplatterEffect.cs to resolve rectangular mesh-hit normals onto the actual surface plane before calculating stamp orientation and offset. Face sign follows the impact normal; exactly tangential contacts default to the negative mesh-axis direction. Uses inverse-transpose normal transformation for scaling.
- Projectile collision response, materials/textures, queue limit, and scene assets unchanged.
- All relevant scripts compiled successfully with Unity's installed C# 9 compiler. Existing clipping/rectangle tests passed, plus five compiled-method normal-orientation cases (face, horizontal/vertical diagonal edge, tangent, rear-facing).
- This confirms mathematical behavior, not the user's runtime contact normals or final rendering. Retest fresh hits at all photo edges/corners after stop/compile/start; verify TomatoSplatter_Clipped is assigned on edge hits and inspect the Console. Previous marks are not retroactively changed.

## Task 1.5 follow-up: explicit photo bounds and runtime diagnostic

- A further user screenshot still shows photo splatters extending outside the frame. Previous numerical tests did not validate native collider dispatch; no photo-containment fix is considered verified.
- Added Assets/Scripts/RectangularSplatterSurface.cs and .meta with explicit local XY center (0,0) and size (1,1), matching the actual unit Quad. Applied it to the existing PhotoSurface in Assets/_Project/Scenes/GameScene.unity with an additive component reference. Existing renderers, two MeshColliders, photo material, transforms, and frame objects are preserved.
- Updated SplatterPlacement.cs to prioritize this component for face bounds and normal resolution, before all mesh identity/readability and contact-angle checks. Both colliders on the same PhotoSurface use the same visual bounds.
- Updated TomatoSplatterEffect.cs to emit one Editor-only photo placement diagnostic per container lifetime. It reports whether explicit bounds were found and whether custom clipped geometry was produced. No diagnostic logging is compiled into player calls.
- Verification: Editor and non-Editor C# 9 compilation passed; actual-method clipping/rectangle/normal tests passed; scene object IDs remain unique and the new component reference/script GUID links were checked. Final rendered behavior is pending.
- Manual verification requires stopping Play Mode and reloading GameScene so the new scene component is loaded. Inspect PhotoSurface for Rectangular Splatter Surface (Local Center 0,0; Local Size 1,1), then hit near an image edge. Console should report explicit bounds=True; edge geometry should be TomatoSplatter_Clipped. If not, provide that diagnostic and the fresh splatter's Mesh Filter Inspector rather than another round of blind visual adjustments.

## Task 1.5 follow-up: identify frame-edge impacts from runtime evidence

- User's latest screenshot confirms Rectangular Splatter Surface is installed with correct 1x1 bounds. Visible Console entries identify hits on Frame_Left/Frame_Right, while the Game view shows overhanging marks. Local Editor log tail likewise contains these frame hits. These marks cannot be diagnosed as PhotoSurface impacts from appearance alone.
- Found the BoxCollider path still rejected diagonal contact normals using the 0.999 alignment gate, and box normals were not resolved onto faces. This left border/corner contacts able to render an unclipped quad despite photo-only fixes.
- Updated SplatterPlacement.cs: resolve box contacts onto their dominant face and always clip supported box-face geometry, including diagonal edge contacts. Ordinary face hits choose the same axis as before. No physics/contact data is modified.
- Updated TomatoSplatterEffect.cs only to use the expanded Editor-only diagnostic and clarify the placement comment. Diagnostic now reports one frame placement as well as one photo placement per container, so actual collider source and clipping result are observable.
- All runtime scripts compiled with Unity C# 9. Existing geometry/normal checks passed, plus five box-face axis cases (front, left, top, bottom, diagonal).
- Manual retest: stop/compile/start, hit Frame_Top, Frame_Left, and Frame_Right near their outer edges, then hit the photo interior and edges. Confirm the impact log identifies the intended collider. First frame diagnostic should show TomatoSplatter_Clipped; photo diagnostic should show explicit bounds=True. Look for containment in the Game view and verify a fresh edge mesh in the Inspector. Rendered containment remains pending user confirmation.

- User subsequently confirmed "good now working as expected." Task 1.5 frame/photo placement is verified in PC Play Mode by user report. No Android device test or profiling is implied.

## Task 2.1: configurable throw cooldown

- Changed Assets/Scripts/ProjectileLauncher.cs only for runtime code. Added serialized Throw Cooldown in seconds with a 0.15 default, nonnegative Inspector constraint, and tooltip. Existing serialized field names and scene references remain intact; no scene/prefab edits.
- Checks a double-precision Time.timeAsDouble deadline before raycasting or spawning. Starts the cooldown only after Instantiate succeeds; missing-reference returns do not consume it. Clicks during cooldown are ignored rather than queued. Setting the cooldown to 0 restores unrestricted click throwing immediately.
- Uses gameplay time, so the remaining cooldown follows Time.timeScale. First throw is available immediately. Mouse button-down behavior, aiming, spawn position, impulse strength, physics, and splatter logic are unchanged. No coroutine, per-frame timer allocation, or dependency added.
- Compiled ProjectileLauncher.cs successfully using Unity's bundled Roslyn C# 9 compiler and installed Unity 6000.6.8f1 Core/Physics/InputLegacy/Mathematics reference assemblies. Actual input timing remains unverified in Play Mode.
- Manual test: stop/compile/start GameScene. Select Camera/Main Camera, locate Projectile Launcher, and temporarily set Throw Cooldown to 1 second. Click rapidly: first click throws immediately, clicks before one second are ignored, and a fresh click after the deadline throws. Holding the mouse should still not auto-fire. Change to 0 during play and verify rapid separate clicks all throw. Return to 0.15; check aiming, splatters, clipping, and Console errors. Play Mode Inspector edits normally revert when play stops; set the preferred value outside play to keep it.
- User verification: "done and working as expected." Task 2.1 is verified in PC Play Mode by user report; no Android input timing test is implied.

## Task 2.2: aiming audit (no gameplay code changes yet)

- Current ray selects a clicked world point, but initial impulse direction points straight at that point without gravity compensation. Launcher force is 12 N-s, prefab mass 0.2 kg (nominal 60 m/s initial speed), gravity is 9.81 m/s², linear damping 0.1, and fixed timestep 0.02 seconds.
- Current camera is at z=2, target at z=7, spawn offset 0.7: center-photo travel is approximately 4.3 units. Idealized gravity drop is approximately 2.52 cm there, 13.63 cm at 10 m, and 122.63 cm at 30 m, ignoring damping and collision radius. These are estimates, not measured Unity impact results.
- Sphere radius is 0.5 local units with prefab scale 0.35 (world radius 0.175). This can hit a frame before the center trajectory reaches the photo near an edge; gravity compensation cannot eliminate such physical obstruction without changing collision behavior.
- Asked user to choose cursor-accurate compensation versus preserving the existing arc before implementing behavior changes, consistent with the project plan's explicit choice requirement. No settings, scenes, projectile physics, or launcher behavior changed during this audit.

## Task 2.2: mobile-friendly gravity-compensated aim

- User delegated the arc/cursor decision: "make wise decision keeping mobile users in mind." Chose default-on compensation so the selected point is a practical aiming reference without requiring players to learn gravity holdover. Keeps a shallow physical arc; it does not teleport projectiles or force hits.
- Updated Assets/Scripts/ProjectileLauncher.cs with Compensate For Gravity (default true). After spawning, calculate launch speed from the actual Rigidbody mass and existing impulse. Apply a compensated direction only for positive force, gravity-enabled bodies, and a reachable target; otherwise preserve the original direction. Unchecking the toggle restores original aiming. Cooldown, ray target selection, spawn point, impulse magnitude, collision handling, and splatters unchanged.
- Added Assets/Scripts/ProjectileAim.cs and .meta. Allocation-free fixed-speed ballistic solver supports arbitrary constant gravity, selects the shortest flight-time/shallow solution, handles zero gravity, rejects unreachable/degenerate targets, and uses a stable quadratic expression for short fast throws.
- Compilation passed with Unity's installed Roslyn C# 9 compiler and Core/Physics/InputLegacy/Mathematics assemblies. Ran actual compiled solver against 14 cases: current photo, off-center photo, floor, 30 m, close, vertical up/down, sideways gravity, zero gravity, near maximum range, unreachable, zero/negative speed, and zero displacement. Reachable cases passed reconstructed impact-position and unit-direction checks; equal-height cases checked shallow-arc flight time. Temporary harness under Temp adds no game dependency.
- Limitations: solver models continuous gravity without linear damping or PhysX fixed-step integration. It improves gravity holdover but cannot guarantee exact pixel hits. Current damping is 0.1; actual error and feel need Unity testing. Sphere radius and occluding frame pieces can cause earlier physical collisions. Android touch input and device validation remain later tasks; this task preserves existing mouse input.

### Unity verification for Task 2.2

1. Stop Play Mode, allow scripts to compile, then start GameScene. Main Camera's Projectile Launcher should show Compensate For Gravity enabled.
2. Click the photo center and separated interior points at the upper/lower/left/right areas. Compare pointer location with fresh impact centers; avoid the frame for the first pass.
3. Toggle compensation off/on and compare the same points. The off state should reproduce the old gravity drop; on should aim slightly higher initially.
4. In Play Mode only, move the camera farther from the target while keeping it pointed at the photo and repeat. Also test floor and wall targets at different screen positions.
5. Recheck rapid-click cooldown, frame-edge clipping, splatter appearance, 40-mark cap, and Console errors. Holding the mouse should not auto-fire.
6. Report any consistent impact offset or unexpectedly high arc before the next task. Accuracy is not marked Verified until user playtesting confirms acceptable behavior.

- User verification: user replied "done" after the Task 2.2 Play Mode checklist, with no issue reported. Recorded as PC Play Mode acceptance by user report; this does not imply measured pixel accuracy, Android testing, or profiling.

## Task 2.3: missed-projectile cleanup

- Updated Assets/Scripts/TomatoImpact.cs with Max Lifetime (default 8 seconds, minimum 0.1) and Max Travel Distance (default 60 metres, 0 disables the distance check). Lifetime always remains enabled as a final safety net.
- Added these two serialized values to the existing TomatoProjectile prefab under Assets/_Project/Prefabs/Projectiles. Existing component references, Rigidbody, collider, material, and scale are untouched. No new component or package.
- OnEnable records gameplay time and world spawn position and resets the impact guard. Update compares elapsed time and squared straight-line displacement from spawn; no coroutine, square root, timer object, or per-frame allocation. Distance is not total path length or a fixed room boundary, so it works when the room moves.
- On expiry, marks the projectile as handled before deferred Destroy. This avoids a fake splatter or subsequent hit processing for an expired projectile. Existing first-impact contact, strength, splatter creation, clipping, and destruction code unchanged.
- Lifetime follows gameplay time, so it pauses when timeScale is 0. Limits can be adjusted on live test instances. The default 60 m bound is beyond the launcher's 30 m aim range.
- Verification: all runtime scripts under Assets/Scripts compiled together using Unity's installed Roslyn C# 9 compiler and reference assemblies. The existing external-compiler warning about the Inspector-assigned projectilePrefab remains; its scene reference is preserved. No Unity runtime cleanup test performed by assistant.

### Unity verification for Task 2.3

1. Stop Play Mode and allow imports/compilation. Inspect TomatoProjectile prefab's Tomato Impact component: Max Lifetime 8, Max Travel Distance 60.
2. Start GameScene and throw at the photo/walls. Confirm immediate tomato removal, one splatter per hit, compensated aiming, cooldown, and clipping remain normal.
3. Test lifetime without altering scene assets: pause the Editor while in Play Mode, drag a TomatoProjectile prefab instance into the Hierarchy, select that test instance, disable its SphereCollider and Rigidbody Use Gravity, set Max Lifetime to 2 and Max Travel Distance to 0. Unpause. The stationary test tomato should disappear after approximately 2 gameplay seconds with no splatter.
4. Test distance: pause again, create another test instance, disable its collider and gravity, set Max Lifetime to 30 and Max Travel Distance to 2. Unpause, then move that instance over 2 metres from its initial position via Transform. It should disappear on the next Update without a splatter.
5. Check the Console, stop Play Mode to discard test instances/overrides, and confirm the original prefab still has the intended default values. If desired, choose persistent limits on the prefab outside Play Mode.

Runtime verification and Android long-session profiling remain pending; compilation alone does not demonstrate timer behavior or measured memory stability.

- Subsequent user verification: user replied "done and tested" after the expanded step-by-step Play Mode instructions for lifetime expiry, distance cleanup, and normal impacts. Task 2.3 is verified in PC Play Mode by user report. Android long-session profiling remains pending.

## Tasks 3.1/3.2: photo-only scoring

- User requested implementation after the proposal that photo hits earn points and frame/room hits do not. Default award chosen as 10 points, configurable rather than fixed in projectile code. No bullseye zones, penalties, combos, round timer, or HUD introduced in this step.
- Added Assets/Scripts/GameScore.cs and .meta: a scene-scoped total, read-only CurrentScore property, ScoreChanged event for later UI integration, AddPoints ignoring nonpositive awards, and ResetScore (also available from the component context menu). Awake resets the total for a new scene instance. Running total is visible as Current Score in the Inspector; successful awards log to the Editor Console only.
- Added Assets/Scripts/ScoreTarget.cs and .meta: explicit score-manager reference and Points Per Hit. Disabled target/manager or missing manager produces no award. No global/static score state, name-based target detection, ancestor searches, or scene-wide scans.
- Updated Assets/Scripts/TomatoImpact.cs: following the existing first-impact guard, notify a ScoreTarget only on the exact struck collider's GameObject, before splatter generation. This keeps score independent of VFX while preventing duplicate awards from multiple contact callbacks. Expiry code does not notify targets.
- Updated Assets/_Project/Scenes/GameScene.unity additively: GameScore on existing Gameplay, initialized to 0; ScoreTarget on PhotoSurface only, wired directly to Gameplay's GameScore with 10 points. Existing photo collider duplicates, explicit clipping component, frame, transforms, assets, and physics remain unchanged.
- Verification performed: all Assets/Scripts runtime code compiled together using Unity's bundled C# 9 compiler with UNITY_EDITOR enabled; scene IDs checked for duplicates, exactly one scoring target confirmed, and target-to-manager object references validated. Existing external-compiler warnings for Inspector-assigned references are expected; scene links are present. No Unity runtime scoring test performed by assistant.

### Unity verification for scoring

1. Stop Play Mode. Let scripts import/compile, then reopen Assets/_Project/Scenes/GameScene.unity so additive scene components load. Accept a scene reload if Unity offers it, preserving any unrelated unsaved work first.
2. Select Gameplay in the Hierarchy. Confirm Game Score component exists with Current Score 0. Select PhotoStand > PhotoSurface and confirm Score Target has Score Manager pointing to Gameplay and Points Per Hit 10.
3. Press Play, select Gameplay again, then click inside the Game view on the photo center. Confirm Console says Tomato hit: PhotoSurface, and score becomes 10. Repeat twice: total should reach 30, one award per tomato.
4. Throw at a frame border, wall, floor, or PhotoBacking. Confirm the impact log identifies the intended non-photo object and score stays unchanged, while normal splatters still appear.
5. On Gameplay's Game Score component, open its three-dot context menu and choose Reset Score. Confirm total returns to 0 and another photo hit adds 10.
6. Stop/start Play Mode and confirm score starts at 0. Review Console for errors and recheck cooldown, compensated aim, clipping, and projectile cleanup.

This remains a sandbox score counter. Round start/end restrictions, HUD, combos, and device tests are future work. Scoring is not Verified until user reports these runtime checks pass.

- Subsequent user verification: "its working lets implement next step." Recorded Tasks 3.1/3.2 as verified by PC Play Mode user report before implementing combos.

## Task 3.3: configurable timed hit streaks

- Added Assets/Scripts/ComboTracker.cs and .meta: serializable non-MonoBehaviour state machine tracks streak, multiplier, and last successful hit time. Deterministic methods accept explicit gameplay time. Hits 1–3 use x1, 4–6 use x2, 7 onward use x3 by default. Timeout is checked both on GameScore Update and on the next hit, including the exact deadline.
- Updated Assets/Scripts/GameScore.cs: Combo Window 3 seconds, Hits Per Multiplier 3, Maximum Multiplier 3; serialized Combo foldout shows Streak/Multiplier. Routes target hits through the multiplier, exposes CurrentStreak/CurrentMultiplier and ComboChanged for future UI, expires idle combos, and provides Reset Combo via component context menu. Reset Score clears score and combo. Existing AddPoints API is preserved for direct awards; photo hits now use RegisterTargetHit.
- Updated Assets/Scripts/ScoreTarget.cs: reports whether a valid active target/manager handled the hit and uses RegisterTargetHit instead of direct AddPoints. Existing points-per-hit value and scene link preserved.
- Updated Assets/Scripts/ProjectileLauncher.cs and GameScene.unity: direct Game Score reference wired to existing Gameplay manager, passed to each spawned TomatoImpact. Avoids scene searches or global static events.
- Updated Assets/Scripts/TomatoImpact.cs: non-scoring impacts and lifetime/distance expiry reset combo on the assigned manager. First-impact/expiry guard prevents duplicate handling; normal score awards, physics, aiming, cooldown, cleanup limits, clipping, and splatter visuals remain intact. Expiry resets do not generate a splatter or subtract points.
- Miss/reset behavior follows impact/expiry order, not throw order. Multiple in-flight projectiles are not retrospectively reordered. Directly dragged test prefabs have no injected manager, so use launcher throws to verify miss resets.
- Verification: all gameplay scripts compiled together with Unity C# 9. Tests invoked the actual compiled ComboTracker for default progression and cumulative points, multiplier cap, exact expiry boundary, idle/repeated reset behavior, next-hit timeout without Update, custom tier/cap, max multiplier 1, and invalid configuration clamps. Launcher scene reference and combo defaults checked. Native projectile event integration and final Inspector state need PC Play Mode verification.

### Unity verification for Task 3.3

1. Stop Play Mode, let compilation finish, and reopen GameScene so the launcher's new Game Score reference loads. Select Main Camera > Projectile Launcher and confirm Game Score points to Gameplay.
2. Press Play, select Gameplay, and expand Game Score > Combo in the Inspector. Initial Current Score is 0, Streak 0, Multiplier 1.
3. Land four separate photo hits, leaving less than 3 seconds between each pair of hits. Verify the impact log says PhotoSurface each time. Expected running scores: 10, 20, 30, 50; fourth hit shows Streak 4 and Multiplier 2.
4. Continue without missing: hits 5 and 6 total 70 and 90; hit 7 totals 120 and shows x3. Further photo hits award 30 each, capped at x3.
5. Stop throwing for over 3 gameplay seconds. Streak should reset to 0 and multiplier to 1, with earned score unchanged. Next photo hit awards 10.
6. Build a streak, then hit a wall/frame/floor. Confirm combo resets immediately while score remains unchanged; next photo hit awards 10. Check a missed launcher projectile's expiry similarly if testing outside the room.
7. Use Game Score's three-dot menu > Reset Score. Score must be 0, Streak 0, Multiplier 1. Check Console errors and normal projectile/splatter behavior.
8. Optional: set Maximum Multiplier to 1 during Play Mode to confirm flat base scoring. Stop Play Mode to discard test overrides.

No round timer, combo popup, HUD, or Android input changes were added. Visual/gameplay timing and device performance remain unverified until playtested.

- Subsequent user verification: "done and working fine." Task 3.3 accepted in PC Play Mode after the combo progression, timeout, miss, and reset checklist. No Android/device profiling implied.

## Task 3.4: 45-second rounds with Start, Results, and Retry

- User selected 45-second timed rounds. Ready blocks throws/awards until Start. Playing runs for 45 gameplay seconds. Results freezes the final score and blocks new throws/awards; Retry starts a fresh round. No pause/resume, settings screen, or additional game mode added.
- Added Assets/Scripts/GameRoundClock.cs (+.meta): testable timestamp-driven Ready/Playing/Results state machine, deadline, remaining-time clamping, duplicate-start protection, and incrementing round ID.
- Added Assets/Scripts/GameSession.cs (+.meta): scene-owned 45-second configuration, final-score snapshot, and start/retry score/combo/splatter reset. Uses Time.timeAsDouble; timeScale 0 pauses the clock.
- Added Assets/Scripts/RoundUI.cs (+.meta): runtime uGUI Canvas, Ready/Results overlay, Start/Retry button, and score/time/combo HUD. Uses installed uGUI 2.6.0 and Input System UI module, Unity's built-in runtime font, CanvasScaler, safe-area anchors, and a reused EventSystem when present. Creates UI once, updates text only on value changes, and owns new UI objects as scene children. This is basic playable-round UI, not completion of the full Phase 5 menu/accessibility work.
- Updated GameScore.cs: optional scene session reference, round-aware award gates, and current round identity. Updated ScoreTarget.cs: requires matching active round before accepting a hit.
- Updated ProjectileLauncher.cs: blocks throwing outside the round and over UI. Existing mouse input, cooldown, aim solver, spawn geometry, and impulse unchanged.
- Updated TomatoImpact.cs: captures launch-round identity via its existing manager initialization. Late/old projectiles cannot score or reset a fresh round's combo and are removed without VFX; collision handling for active-round projectiles remains intact. Round validation checks actual deadline, not only the next GameSession.Update.
- Updated TomatoSplatterEffect.cs: Clear destroys tracked splatter objects, including mesh cleanup callbacks, while retaining the bounded four shared materials/textures for retry. Container and resource teardown remain available for scene destruction.
- Updated GameScene.unity additively: GameSession and RoundUI on existing Gameplay, with references to GameScore; GameScore linked back to GameSession; duration 45. Existing room, photo, colliders, frame, lights, camera, and prefab are preserved. No packages/assets imported.
- Verification performed: all gameplay code compiled with Unity's installed C# 9 compiler for Editor and without UNITY_EDITOR; scene IDs unique, component attachment/script GUIDs and duration checked. Tests executed actual GameRoundClock code for Ready gates, 45-second countdown, exact deadline before Update, duplicate start/end, Results, retry/old-round rejection, minimum duration, and 50 repeated rounds. Current compiled ComboTracker regression checks also passed.
- Not verified: Unity button/event routing, actual HUD layout/font/safe-area presentation, native collision timing, rendered retry cleanup, Android build/performance. External compilation is not a Unity Play Mode or Android build test.

### Unity verification for Task 3.4

1. Stop Play Mode. Let imports/compilation finish, then reopen Assets/_Project/Scenes/GameScene.unity so new scene components load. Preserve unrelated unsaved changes before accepting a reload.
2. Select Gameplay: confirm Game Session has Game Score pointing to Gameplay and Round Duration 45; Round UI has Session and Game Score references. Game Score should have Session pointing to Gameplay's Game Session.
3. Press Play. Ready overlay should show Splat!, 45 seconds, and Start. Clicking away from Start must not throw tomatoes.
4. Click Start. Confirm no tomato is spawned by the button itself. Overlay disappears, HUD starts at 45s with score 0 and x1/streak 0. Throw at the photo; verify points/combos, clipping, cooldown, and physics remain familiar. Click the HUD and confirm no throw.
5. Let timer reach 0 while continuing to throw near the deadline. Results should show a fixed Final score and Retry. Clicking the room should not spawn tomatoes or change the final score. Outstanding projectiles should disappear without adding points.
6. Click Retry. Confirm timer returns to 45s, score/combo reset, previous splatters clear, no button-triggered tomato appears, and new shots score normally. Repeat at least twice.
7. For quick repeated testing, outside Play Mode temporarily set Gameplay > Game Session > Round Duration to 5. Repeat cutoff/retry checks, then restore 45 outside Play Mode.
8. Try portrait and landscape Game-view aspect presets. Confirm buttons/HUD are readable and not clipped, inspect Console for errors, and report screenshots of any UI issue. Physical Android testing remains pending.

The global build scene list still contains bootstrap only, as recorded in the baseline audit. This task wires GameScene's round flow; build startup scene configuration remains pending before Android build validation.

- Subsequent user verification: "good working as expected." Recorded Task 3.4 as verified in PC Play Mode after the round-flow and retry checklist. No physical Android or profiling validation implied.

## Task 4.1: throw and impact sound feedback

- Inspected Assets: no existing WAV/MP3/OGG/AIFF clips. Generated three original short synthetic effects offline rather than importing external audio or adding packages. These are replaceable starting effects, not recorded tomato sounds.
- Added Assets/_Project/Audio/TomatoThrow.wav (0.16 s whoosh), TomatoImpact.wav (0.20 s soft impact), and TomatoPhotoHit.wav (0.24 s wetter/bubbling photo hit), with .meta import settings. All mono 22050 Hz PCM16, preload/decompress-on-load, normalization disabled. Total WAV file size is approximately 26 KiB; no procedural synthesis at runtime.
- Added Assets/Scripts/GameAudio.cs and .meta on existing Gameplay: four reusable 2D AudioSource voices, no per-hit objects or PlayOneShot voice growth. A busy pool replaces a voice instead of expanding. Audio lives on Gameplay so tomato destruction cannot cut off impact feedback. Voices/children are owned by the scene; imported clips remain shared assets.
- Game Audio Inspector settings: Sound Enabled, Master Volume 0.8, Throw Volume 0.8, Impact Volume 0.85, Photo Hit Volume 1, and replaceable clip references. Master volume/mute changes apply to active voices. Disabling the component stops playback. Round gating stops sound at Results and blocks Ready/Results playback.
- Updated ProjectileLauncher.cs: explicit GameAudio scene reference, plays throw sound only following an accepted projectile spawn, passes the manager to TomatoImpact alongside scoring setup.
- Updated TomatoImpact.cs: valid first impact plays the photo-hit effect when a ScoreTarget accepted the hit, otherwise the generic impact. Expired, old-round, rejected, and duplicate impacts never call audio. Physics, score/combo rules, 45-second timing, and approved splatter appearance unchanged.
- Updated GameScene.unity additively: GameAudio on Gameplay, wired to existing GameSession and all three clips; launcher wired to GameAudio. No photo assets, prefab physics, package manifest, or existing UI changed.
- Verification: all gameplay scripts compiled together for Editor and without UNITY_EDITOR against installed Unity 6/UI/Input/Audio assemblies. Validated WAV RIFF sizes, mono PCM16 format, sample rate, nonzero RMS, silent first/last samples, and peak <=0.35. The fixed 4-voice pool and 0.7 per-voice headroom keep the supplied clips below summed peak 1 even at maximum normalized volume settings. Scene IDs unique and all clip GUID/launcher references checked. Replacing clips requires rebalancing their levels; the supplied peak bound does not automatically apply to new audio.
- Listening quality, actual Unity playback/import behavior, mute behavior, voice counts under rapid throws, and Android audio latency/performance have not been tested by assistant. The generator and numerical validation ran offline; they are not a listening test.

### Unity verification for Task 4.1

1. Stop Play Mode, wait for WAV/script imports, then reopen GameScene so the new Game Audio component/reference loads. Select Gameplay > Game Audio: confirm Sound Enabled checked, Master Volume 0.8, and three assigned clips.
2. Check Windows/device volume and ensure Game view's Mute Audio option is off. Press Play, then Start.
3. Throw once at a wall. Listen for a short whoosh followed by the general impact. Hit the photo center; listen for a different wetter impact while score/combos update normally.
4. Select Gameplay > Game Audio during Play Mode. Set Master Volume to 0, throw, and confirm silence. Restore 0.8, then toggle Sound Enabled off/on and confirm playback follows it. Individual clip levels are also adjustable.
5. Throw repeatedly; confirm there are exactly four SFXVoice children under Gameplay, impact audio finishes after tomato destruction, and Console has no exceptions.
6. Wait for Results, click background/UI, and confirm no throw/impact sounds. Retry and verify playback resumes only for accepted throws/impacts in the new round. Old/expired tomatoes should remain silent.
7. Confirm aiming, cooldown, scoring, clipping, and projectile cleanup remain normal. Report whether the synthetic sound character and levels are acceptable before calling the task verified. Stop Play Mode to discard temporary level edits; adjust settings outside play to persist them.

Player-facing sound/vibration settings and preference persistence remain Task 4.4. This step adds Inspector configuration only; Android audio listening tests are still pending.

- Subsequent user verification: "great its working as expected lets implement next." Task 4.1 accepted in PC Play Mode by user report. No Android playback/profiling validation implied.

## Task 4.2: restrained visual response on photo hits

- Added Assets/Scripts/PhotoHitFeedback.cs and .meta: photo-only brightness boost (default 0.25) fades quadratically to the original appearance over 0.14 gameplay seconds. Duration and boost are Inspector-configurable; boost 0 disables the pulse.
- Allocates two MaterialPropertyBlocks once in Awake, captures the prior renderer property block/base color at pulse start, and restores the exact prior block when finished or disabled. If the renderer originally had no block, clears the override on restoration. Does not instantiate a material, edit M_Photo, alter imported photos, move/scale colliders, shake the camera, or add particle systems.
- Repeated hits reuse the original baseline and restart the timer, avoiding accumulated brightness. Pulse stops/restores when the session leaves Playing; alpha stays unchanged. Uses the current shader's _BaseColor property and skips unsupported/missing renderers/materials.
- Updated Assets/Scripts/TomatoImpact.cs to trigger the component only after a valid target hit passes existing first-impact and round guards. Misses, expired/old-round projectiles, and room/frame hits cannot trigger the photo effect.
- Updated GameScene.unity additively: PhotoHitFeedback on existing PhotoSurface, wired to its MeshRenderer and existing GameSession. All geometry, materials/assets, approved splatter generation, physics, score/combo rules, timer, UI, and sounds unchanged.
- Verification performed: all gameplay scripts compiled with Unity's installed C# 9 compiler and runtime assemblies; scene IDs unique; photo component/renderer/session references checked. Actual material-property restoration, visible strength, repeated-hit behavior, and device rendering need Unity verification. No claim of visual approval or profiling from compilation.

### Unity verification for Task 4.2

1. Stop Play Mode, wait for compilation, then reopen GameScene. Select PhotoStand > PhotoSurface. Confirm Photo Hit Feedback exists with Target Renderer = PhotoSurface, Session = Gameplay, Pulse Duration 0.14, Brightness Boost 0.25.
2. Press Play > Start. Hit the photo center once. Confirm a short brightness pulse accompanies the existing photo sound/splatter, then the photo returns to normal.
3. Hit the photo repeatedly. Brightness should stay restrained rather than growing after each hit. Hit frame/walls and confirm the photo does not pulse.
4. For comparison, select PhotoSurface during Play Mode and set Brightness Boost to 0. Hit again: existing sounds, score, and splatters should remain, with no pulse. Restore 0.25 to compare. Temporary Play Mode edits normally revert on stop.
5. Let the round end, then Retry. Confirm no lingering brightness, no new hit response in Results, and normal feedback on valid hits in the new round. Check Console errors.
6. Report whether the pulse is comfortable and noticeable. Persist any preferred duration/boost outside Play Mode. Physical Android rendering/performance checks remain pending.

- Subsequent user verification: "good working as expected lets iplement next." Task 4.2 accepted in PC Play Mode by user report before this step.

## Task 4.3: floating score popups and combo tier feedback

- Updated GameScore.cs with HitScored(points, multiplier, worldPosition) event emitted only by an accepted positive target award. Original score arithmetic, streak rules, round guards, and public AddPoints behavior unchanged. RegisterTargetHit retains source compatibility through an optional position argument.
- Updated ScoreTarget.cs and TomatoImpact.cs to forward the actual contact point along the existing scoring route. No extra points or effects for misses, expiry, duplicate contacts, or rejected old rounds.
- Updated RoundUI.cs: creates six reusable Text/Outline labels under RoundCanvas/SafeArea/ScorePopups at startup. Successful visible photo hits show +10 or multiplied awards such as +20 x2; white base awards and gold combo awards rise/fade over 0.7 gameplay seconds. Pool reuses its oldest slot when full rather than adding objects. Only strings for actual awards are allocated during hit presentation.
- Popup positions convert world contact through the assigned gameplay camera into safe-area UI coordinates. Bounds reserve label width/height, HUD space, and rise travel; animation reclamps after view/aspect changes. Labels ignore raycasts and therefore cannot block aiming or trigger throws.
- HUD combo becomes gold above x1 and briefly scales up by 12% over 0.2 seconds when a tier increases. Miss/timeout/reset returns normal size and color; existing label content remains score-driven.
- Events subscribe after UI creation and unsubscribe on view destruction. Popups and scale effects clear on round changes, score reset, and view disable, preventing stale feedback on Retry/Results. Existing audio, photo pulse, splatter appearance, 45-second rounds, physics, aiming, and cleanup unchanged.
- Updated GameScene.unity only to assign Main Camera to RoundUI and serialize Popup Duration 0.7 and Popup Rise 55. No new scripts/components, textures, fonts, or packages added for this task.
- Verification: all gameplay scripts compiled using Unity's installed C# 9 compiler for Editor during implementation and without UNITY_EDITOR after the final change; popup camera/settings links checked. Ran 30 cases against the actual compiled ClampPopupPosition method across portrait, landscape, narrow views, extreme hit positions, and rise allowances. All kept text within the safe area below the HUD. Native UI projection/events, visual readability, animation, and Android performance remain unverified.

### Unity verification for Task 4.3

1. Stop Play Mode, allow compilation, and reopen GameScene. Select Gameplay > Round UI: Player Camera should reference Main Camera, Popup Duration 0.7, Popup Rise 55.
2. Press Play > Start and hit the photo once. Confirm +10 appears near the hit, moves slightly upward, and fades out. It should match the actual increase in HUD score.
3. Land four photo hits less than 3 seconds apart. Expect +10, +10, +10, then +20 x2, with a short gold combo emphasis on the fourth hit. Hit 7 should show +30 x3. The HUD totals must remain the same as before this feature.
4. Hit a frame/wall and confirm no score popup; the photo must not pulse. Wait out a combo and confirm the combo HUD returns to white x1 and normal size.
5. Make repeated hits and inspect Gameplay > RoundCanvas > SafeArea > ScorePopups: exactly six labels should exist. They should not block further clicks. Try hits near the image edges and different Game-view aspect presets; text should stay inside the view and clear of the HUD.
6. At Results, confirm no leftover popups. Retry and verify feedback starts fresh. Use Reset Score from the Game Score component menu during Play Mode to confirm visible popups clear.
7. Check the Console and report whether popup size, color, motion, and combo emphasis are readable and restrained. Actual Android screen/draw-call/GC checks remain pending.

- Subsequent user verification: "good working as expected lets implement next." Task 4.3 accepted in PC Play Mode by user report before adding settings.

## Task 4.4: persistent Sound and Vibration preferences

- Added Assets/Scripts/GameSettings.cs and .meta: Sound defaults on, Vibration defaults off, loads/saves only Splat.Settings.SoundEnabled and Splat.Settings.VibrationEnabled through PlayerPrefs. Saves on user changes rather than per frame. Applies saved Sound preference to GameAudio at startup. Preferences are per app/platform/device; Editor preferences are not copied to an Android install.
- Updated GameAudio.cs with SetSoundEnabled so disabling Sound immediately stops active voices and prevents future playback while retaining configured master/clip levels. Existing Inspector volume controls remain available; saved player Sound preference is applied on scene startup.
- Updated RoundUI.cs: large 340x120 reference-unit toggle cards below Start/Retry, labeled Sound and Vibration (Android), reused on Ready/Results. Initializes/refreshes without invoking callbacks, avoiding accidental preference writes. Existing UI input blocking prevents toggles throwing tomatoes. Playing HUD/scoring presentation unchanged.
- Added Assets/Scripts/GameHaptics.cs and .meta: opt-in photo-hit vibration only, default 25 ms, 250 ms real-time cooldown. Android JNI initialization is lazy, checks hardware support, uses VibrationEffect on API 26+ with short-duration fallback on earlier supported Android versions. Caches/disposes Java handles and cancels pending vibration on disable/app background. Unsupported/failed hardware becomes a no-op without blocking gameplay; Android failures log once. Editor/other platforms do not vibrate.
- Updated ProjectileLauncher.cs and TomatoImpact.cs to pass an explicit GameHaptics reference and request feedback only after accepted current-round photo hits. Misses, expired/old-round tomatoes, non-photo hits, and Ready/Results cannot start pulses. Existing physics, cooldown, score/combos, audio, photo flash, and splatter logic preserved.
- Added Assets/Editor/AndroidHapticsBuild.cs and metadata (Editor folder recreated solely for this new script; previously deleted HubForceResolve files remain untouched). Android-only IPostGenerateGradleAndroidProject hook adds android.permission.VIBRATE to the generated unityLibrary/src/main/AndroidManifest.xml. Does not replace the project's application, activity, launcher intent, or custom manifests and does not require a plugin/package. No Android build was run.
- Updated GameScene.unity additively: GameSettings and GameHaptics on Gameplay, with settings/audio/session references; RoundUI linked to GameSettings and launcher to GameHaptics. No changes to room/photo assets or projectile prefab physics.
- Verification: final runtime sources compiled for UNITY_EDITOR and Android player conditional branches with installed Unity 6 assemblies. Android Editor build hook compiled against installed Android module/interface. Actual manifest helper passed permission addition, repeated/idempotent merge, existing INTERNET permission preservation, activity/intent/metadata preservation, and invalid-document rejection tests on temporary fixtures. Scene IDs unique and new component GUID/reference links checked.
- Not verified: real PlayerPrefs persistence in Unity, rendered toggle/touch layout, live mute/re-enable through UI, Android Gradle build callback execution, JNI runtime/device support, or haptic feel. C# Android-branch compilation is not an APK build or device test.

### PC Unity verification for Task 4.4

1. Stop Play Mode, wait for scripts to import/compile, then reopen GameScene. On Gameplay confirm Game Settings references Game Audio, Game Haptics references Game Settings/Game Session, and Round UI has Settings assigned.
2. Press Play. The Ready screen should show Sound and Vibration (Android) cards below Start. With no saved preferences, Sound is checked and Vibration unchecked. Toggle clicks must not spawn tomatoes.
3. Turn Sound off, press Start, and hit photo/walls. Confirm all game SFX are silent but gameplay and visual feedback remain normal.
4. Stop/start Play Mode. Confirm Sound is still off. Turn it on in Ready, start a round, and confirm whoosh/general/photo-hit audio returns.
5. Enable Vibration (Android), stop/start Play Mode, and confirm it remains checked. PC should not vibrate or produce Android exceptions. You can turn it back off afterward; it is opt-in by default on a new install.
6. Wait for Results and change either toggle there. Retry and confirm sound choice applies and the toggles/score/timer work normally. Temporary 5-second rounds outside Play Mode can speed this test; restore 45 afterward.
7. Test portrait/landscape Game view and check for clipped/overlapping toggle cards and Console errors. These player preferences persist even though normal Play Mode Inspector overrides do not.

### Later Android verification (pending device/build access)

1. Validate the generated/merged build manifest includes android.permission.VIBRATE exactly once alongside original activity configuration.
2. Install and launch on a supported Android device. New install should have vibration off. Enable it and hit the photo: expect short pulses, at most four per real second. Frame/wall/miss hits should not vibrate.
3. Disable vibration and repeat; no pulses should start. Verify Sound mute/re-enable, app restart persistence, app background handling, Results, and Retry. Unsupported hardware should continue gameplay without vibration.
4. Assess physical comfort, latency, battery/performance, and device logs before calling Android haptics verified. Current build-startup bootstrap configuration and Android input checks remain separate pending tasks.

- Subsequent user verification: "working as expected lets implementnext." PC settings/persistence checks accepted by user report. Physical Android vibration/build checks remain pending, so Task 4.4 stays In progress rather than claiming device verification.

## Task 5.1: Pause/Resume using the existing round menus

- Updated GameRoundClock.cs: appended Paused state, records frozen remaining time, resumes the same round ID/deadline budget, rejects duplicate pause/resume/start operations, and distinguishes current-round ownership from permission to score. Cannot pause an already expired round or resume Ready/Results.
- Updated GameSession.cs: PauseRound stores the prior Time.timeScale and freezes physics/gameplay time; ResumeRound restores that exact value. Only restores time scale when this session owns the pause, including OnDisable during scene teardown/Play Mode exit. Application background pause requests PauseRound; foreground waits for manual Resume. Desktop focus changes do not auto-pause, preserving Editor Inspector testing.
- Updated GameScore.cs and TomatoImpact.cs: paused tomatoes remain owned/current without scoring, expiring, or being deleted. Old/finished round tomatoes still clean up. Collision/throw gates and current-round IDs remain enforced; Resume allows existing trajectories to continue with retained physics velocity.
- Updated RoundUI.cs: HUD Pause button, PC Escape pause/resume with Game view focused, Paused overlay showing score/time remaining, Resume action, and existing persistent Sound/Vibration toggles while paused. HUD regions use proportional anchors to make room for a large pause touch target. HUD height is now 128 reference units; popup bounds reserve that updated space.
- Existing GameAudio session gates silence voices on pause; existing photo-hit visual restores its normal property block when session is not Playing; transient popups clear on state changes. Score and combo remain intact because gameplay time is frozen. No scoring/throw strength/splatter appearance settings changed, no scene edits/dependencies/new production scripts.
- Verification performed: all runtime scripts compiled for Editor and Android conditional branches with Unity's installed C# 9 compiler. Actual clock tests passed original round/retry boundaries and 50 repeated rounds, plus Ready/Results pause gates, frozen remaining time, preserved round/projectile identity, paused scoring rejection, duplicate operations, resumed exact deadline, and 20 repeated pause cycles. Thirty actual popup clamp cases passed with the larger HUD reservation.
- Not verified: native Time.timeScale/physics behavior, UI interaction at timeScale 0, live resume trajectory, stop/unload restoration, or Android app background handling. These require Play Mode/device tests; clock-model tests alone do not establish them.

### Unity verification for Task 5.1

1. Stop Play Mode, wait for compilation, then press Play > Start. No scene reload is required by this task because only existing scripts changed.
2. Click the new Pause button at the right of the HUD (not Unity Editor's toolbar Pause). Confirm Paused overlay shows score, remaining time, Resume, and the settings toggles.
3. Wait at least 5 real seconds. Time remaining and score must stay unchanged, and clicks away from Resume/settings must not throw tomatoes.
4. Change Sound while paused, then click Resume. Confirm timer continues from the stored value, score/streak are retained, new throws work, and sound follows the setting. There should be no tomato spawned by the Resume click.
5. With Game view focused, press Escape to pause and Escape again to resume. Repeat several times. Confirm the timer neither resets to 45 nor jumps forward by paused wall time.
6. Optional in-flight test: temporarily reduce Main Camera > Projectile Launcher > Throw Force to 3 during Play Mode, throw at a distant wall away from the photo, and press Escape immediately. Confirm an in-flight tomato remains in Hierarchy and freezes; Resume should let it continue. Stop Play Mode to discard the temporary force edit.
7. Pause, then stop Play Mode directly. Start Play Mode > Start again and confirm time/physics run normally, demonstrating no stuck timeScale 0. Also test scene unloading while paused when a scene-loading flow is available.
8. Let a round end normally, Retry, and recheck cutoff, combos, audio, settings, feedback, and Console errors. Try portrait/landscape Game view for HUD/Pause layout. Android background/resume and device Back behavior remain future device checks.

- Subsequent user verification: "done and its working as expected lets implement next step." Task 5.1 accepted in PC Play Mode. Task 5.2's existing score/time/combo HUD is covered by the prior accepted round/popup/pause work; no duplicate implementation is required.

## Task 5.3: dismissible first-play instructions and menu Help

- Changed Assets/Scripts/GameSettings.cs: adds only Splat.Settings.TutorialSeen, default false; loads acknowledgment at startup and saves once when tutorial is dismissed. Does not delete/reset other preferences or alter Sound/Vibration values.
- Changed Assets/Scripts/RoundUI.cs: first Ready screen displays How to play until acknowledged. Instructions cover click/tap aiming and throwing, photo-only scoring, combos, Pause/settings, and configured round duration. Desktop says Click; mobile builds say Tap. Dedicated mobile input/device tests remain Phase 6 work.
- Existing central button becomes Got it while viewing instructions. Got it, top-right Close, or Escape dismisses instructions and returns to the same Ready/Paused/Results menu. Dismissal does not start/resume/retry the round; user then chooses the normal action deliberately.
- Added one reusable Help/Close button to the existing menu overlay. Help can reopen instructions from Ready, Paused, or Results without changing round ID, score, remaining time, pause state, or player preferences. In-game HUD remains unchanged; use Pause to access Help during a round. Escape closes Help before handling pause/resume.
- Tutorial uses the existing Canvas/font/text fields and settings controls, with a taller message box and adjusted heading during instructions; restores the original layout on close. No new scenes, assets, components, dependencies, or per-frame tutorial allocations.
- Verification: all runtime sources compiled successfully with Unity's installed C# 9 compiler in Editor and Android conditional branches. Reviewed first-view initialization order and source paths for dismissal, overlay refresh, single-key persistence, and existing round actions. No native PlayerPrefs or rendered UI tests performed by assistant.

### Unity verification for Task 5.3

1. Stop Play Mode, wait for compilation, then press Play. Because the TutorialSeen key is new, How to play should appear automatically before the first round.
2. Read the five instruction lines. Confirm no cropped text or overlap with Got it, Help/Close, or Sound/Vibration controls. Click Got it: normal Start menu should appear, with no tomato spawned and no timer started.
3. Click Start and confirm 45-second gameplay, score, combo, sound, and controls remain normal.
4. Pause, click Help, and read instructions. Click Close/Got it or Escape: return to Paused with unchanged time/score. Only a subsequent Resume/Escape should resume gameplay.
5. From Results, open/close Help and verify final score remains unchanged and Retry still works.
6. Stop/start Play Mode. Instructions must no longer auto-open; normal Start should appear. Help must still reopen them on demand. Sound/Vibration preferences must remain unchanged.
7. Check portrait/landscape Game view and Console errors. Report screenshot if wording/layout is cramped. Real Android touch, safe-area, and persistence validation remain pending.

- Subsequent user verification: "done and tested as well lets implement next." Task 5.3 accepted in PC Play Mode by user report before this task.

## Task 5.4: fit menu content to safe areas and strengthen UI input blocking

- Inspected current UI: safeRoot already tracks Screen.safeArea and HUD uses proportional anchors, but menu child positions/sizes were fixed with no enclosing fit. Launcher relied on EventSystem's cached pointer-over state, which can lag the actual click position depending on update order.
- Updated Assets/Scripts/RoundUI.cs: groups heading/message/action/settings controls under one centered 840x800 MenuContent RectTransform. On screen/safe-area changes, updates anchors, forces canvas layout once to obtain current dimensions, and uniformly scales menu content down only as needed, reserving 16-unit margins per side. No upscaling or per-frame layout forcing. Help stays anchored to the safe-area corner.
- Slightly enlarged body, score/combo, Pause/Help, and settings text while retaining existing visual styles, menu actions, tutorial rules, and control positions. Popup/round/audio/scoring behavior unchanged. Final legibility still requires visual testing, especially at small sizes.
- Updated Assets/Scripts/ProjectileLauncher.cs: captures mouse screen position once and rejects clicks outside Screen.safeArea. Before spawning, uses a fresh EventSystem.RaycastAll at that position with one cached PointerEventData and a reused result list. Blocks GraphicRaycaster UI hits; future PhysicsRaycaster world hits do not automatically block throws. This is a query only and does not dispatch button events. No new input backend or touch-gesture behavior introduced; dedicated touch work remains Phase 6.
- Reuses existing uGUI/Input System references; no new production scripts, assets, scene changes, dependencies, or Inspector-reference migrations. Projectiles' aiming direction, impulse, cooldown, collisions, splatter generation, and round rules are unchanged.
- Verification: final runtime sources compiled with installed Unity C# 9 compiler for Editor and Android conditional branches. Ran 21 actual CalculateMenuScale cases for portrait/landscape/ultrawide/short windows and 0/40/80-pixel inset simulations using the CanvasScaler 0.5 blend model. All scaled the complete content group inside reserved safe bounds without enlarging it. Temporary test harness was recreated after Unity cleared prior Temp files; no app preference or project asset resets were used.
- Not verified: native canvas layout/font wrapping, live GraphicRaycaster filtering, notched-device behavior, Android touch/device performance, or small-text comfort. Numerical group fitting does not prove rendered text readability.

### Unity verification for Task 5.4

1. Stop Play Mode, allow compilation, then press Play. No scene reload is needed by this task because only existing scripts changed.
2. Use the Game view aspect dropdown (currently Free Aspect) to try 9:16 portrait, 16:9 landscape, and a wider landscape preset such as 19.5:9 if available. Resize the Game panel shorter as another check.
3. In each view, open Start, Help, Paused, and Results menus. Confirm heading/instructions, Start/Resume/Retry, and both settings cards fit without clipping or overlap. Help must remain reachable. Check the larger text and report any cropped line.
4. During Playing, click the HUD score, timer, combo, and Pause areas. These UI interactions must not spawn tomatoes. Resume, then click photo/room areas and confirm ordinary aiming/throwing remains normal.
5. Move the mouse from the photo directly onto Pause and click quickly. Repeat after resuming; confirm a UI click does not produce an extra tomato even with a fast pointer move. Score popups should remain nonblocking.
6. Test Help/Close, settings persistence, pause timer retention, Results cutoff, and Retry for regressions; inspect Console for errors.
7. If Unity Device Simulator is already installed, use a notched-phone preset to inspect safe areas; otherwise keep actual notch/gesture-area verification pending for physical Android testing. Do not install extra packages just for this check.

This task does not change the chosen device orientation or claim physical mobile-input validation. Those choices and device tests remain in Phase 6.
