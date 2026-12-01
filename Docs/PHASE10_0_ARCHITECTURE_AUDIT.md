# Phase 10.0 — project audit and proposed architecture

Prepared 13 November 2026. **Audit only; architecture approval required before Milestone 10.1.**

The pasted Phase 10 prompt is the current request. Its initial audit/no-production-edits/approval gate takes precedence over the previous authorization to batch Phase 9. No production script, scene, prefab, animation, package or project setting was edited for this audit. The existing generic avatar and both photo modes remain available. No photographs were uploaded, provider accounts created, purchases made, services deployed or signing configuration changed.

## A. Current findings

### Inspected baseline

Read the handoffs and review/checklist documents under `Docs`, the original `C:/Users/asnau/Downloads/CODEX_PROJECT_PLAN.md`, runtime scripts, avatar preparation/import/capture tools, serialized scene/prefab/controller/clips, packages, Android settings and regression harness. Source and serialized assets take precedence over historical documentation.

| Area | Actual implementation | Phase 10 gap |
| --- | --- | --- |
| Engine/platform | Unity 6000.6.8f1, URP 17.6.0, Input System 1.20.1, uGUI 2.6.0; new input backend; ARM64/IL2CPP, minimum API 26, automatic target SDK (existing APK targets 36), landscape | No physical-device performance evidence or agreed minimum phone |
| Round/score | GameSession/GameRoundClock, 45 seconds, round IDs, pause/time-scale ownership, retry events; GameScore/ComboTracker and explicit ScoreTarget | Preserve these owners and first-hit/round guards |
| Projectiles | ProjectileLauncher raycast, fixed impulse, shallow gravity compensation, UI/safe-area/touch filtering; TomatoImpact first collision, lifetime/distance cleanup | Depth changes require real moving-target aim/reachability tests; solver does not predict future target position |
| Physics | Tomato mass 0.2, linear damping 0.1, continuous-dynamic collision setting; target kinematic/interpolated | Do not change projectile tuning as part of movement work |
| Splatter | Four shared patterns, global queue cap 40, clipped photo/frame meshes, direct target-local attachment, stationary room marks; owned resource cleanup | Flat clipping is deliberately separate from avatar impacts |
| Movement | MovingTarget.FixedUpdate calls Rigidbody.MovePosition; X changes, Y/Z remain at start; ArcadeTargetMotion schedules tells/dodges independently of projectiles | Bounds only handle horizontal wall/frustum intersection at one depth; no X/Z planner, ground sampling, obstacles or flying policy |
| Avatar mode | TargetModeController creates one inactive prepared prefab, injects references and reuses it; GenericAvatarDefinition readiness gate | One baked-in definition; no personalized library, downloader or runtime Humanoid preparation |
| Avatar asset | Microsoft Rocketbox Male_Adult_01, MIT notice retained; prepared 2.4 m body, 4,811 vertices, one skinned renderer/three URP materials; imported textures capped at 1024/ASTC 6x6 | Generic asset is not a likeness reconstruction |
| Animation | Idle/Traverse/TelegraphDodge/Dodge/Recover/HitReact; idle reused for Recover; five unique clips; Animator root motion off | No Crouch/Uncrouch, separate run, turn or distinct left/right sidestep clips; traversal playback follows difficulty, not actual velocity |
| Procedural pose | AvatarTarget.LateUpdate rotates visual child horizontally and overwrites upper/lower-arm rotations through nine explicit references | No leg grounding, foot locking or leg pose correction; new animations must not fight the arm override |
| Collision | Root-local head sphere and torso/legs capsules, each explicit scoring marker; no per-bone Rigidbodies | Proxies do not lower/rotate with animated anatomy; particularly unsuitable for a deep crouch |
| Feedback | Four audio voices, bounded UI popups, optional haptics; avatar local transient particles capped at 32 | Keep bounded effects and reduced-motion support |
| Networking | UnityWebRequest modules are available; no game upload/auth/job/storage/preview implementation | Installed Unity AI assistant/inference packages are not a photo-to-avatar service |

### Crouching/floor defect: source cause and measured evidence

The visible duck is the authored **Dodge/TelegraphDodge pose**, not an implemented crouch state.

1. `Assets/Editor/AvatarSetupTools.cs`, both `MakePose` and `RefineBundledPoses`, test `muscle.Contains("LowerLeg Stretch")`. Actual clip bindings are **Left Lower Leg Stretch** and **Right Lower Leg Stretch**. The missing space prevents either test from selecting the knee muscles.
2. In `Prepared/Dodge 1.anim`, both knee curves stay at **0.99991626** through all three keys. The refinement's intended positive delta would also clamp this baseline toward 1, so correcting the spelling alone is insufficient. Hip flexion and ankle compensation are not authored together with knee bending.
3. Refinement copies a constant idle `RootT.y` of **0.9446299** into the pose clips. The previous missing-root-height defect was addressed, but preserving that constant does not maintain foot contact when body posture changes. Humanoid body/retargeting changes can still move the rendered sole downward while the physics root stays fixed.
4. The controller has foot IK disabled; there is no grounding controller. Kinematic avatar proxies provide projectile scoring; they do not physically hold the animated feet above the floor. `applyRootMotion=false` is appropriate and should stay off.
5. Existing visual tooling checks only that the hips do not lose a large amount of root height. It does not test soles against the floor, knee flexion, planted-foot displacement or collision-region alignment. Thus the earlier passing checks did not rule out this defect.

Read-only measurements in the disposable Unity copy sampled **126 poses**: 21 normalized times for each of six states. Floor top is Y=0; avatar root is Y=1.23. The probe uses actual Animator evaluation and baked skinned-mesh vertices transformed into world space.

| State | Lowest sampled mesh Y | Left exposed knee flexion |
| --- | ---: | ---: |
| Idle / Recover | +0.0157 m | approximately 7.07° |
| Traverse | +0.0360 m | approximately 7.07° |
| TelegraphDodge / Dodge | **−0.0327 m** | approximately 7.07° |
| HitReact | **−0.0436 m** | approximately 7.07° |

This establishes actual mesh/floor penetration in sampled poses and the absence of meaningful exposed knee articulation. It does not establish a complete transition/gait diagnosis. Traverse's nearly constant knee measurement also deserves examination when replacing locomotion; walking quality is not certified by this probe. Foot bone pivots are above the soles, so their world Y alone is not a sole-contact test. Full transition, moving, mirrored and front/side visual acceptance remains for 10.1.

Evidence: `Builds/Phase10_Audit/AnimationSamples.json`, `AnimationSummary.json`, disposable `Phase10AuditProbe.cs`, and `Builds/Phase10-Audit.log`. Existing GPU Dodge capture was inspected as historical visual context, not a newly rendered Phase 10 result.

### Arena and rendering

`Assets/_Project/Scenes/GameScene.unity` contains a flat floor centered (0,−0.1,10), scale (12,0.2,20): top Y=0, footprint approximately X ±6 and Z 0–20. Walls are centered X ±6 and back Z=20; ceiling is near Y=5. Main Camera remains **(0,1.7,2), forward +Z, FOV 65°**. PhotoStand remains **(0,1.7,7)**. Room geometry is a suitable starting point; much of its floor is outside the useful gameplay view.

Floor/wall materials are neutral URP materials with smoothness 0.25. There is one warm directional light. Mobile_RPAsset uses render scale 0.8, MSAA 1, one 1024 main shadow map/cascade, shadow distance 50, no soft shadows or additional-light shadows. Decorations and a dedicated avatar preview are absent. Keep this camera and establish the usable arena from it before revising geometry or lighting.

## B. Proposed implementation

### 10.1: grounded animation first

Replace the duck-like pose with a short, deliberately authored Humanoid crouch/recovery that coordinates hips, upper/lower legs and ankles. Keep the root trajectory and floor unchanged. Prefer a quality licensed authored crouch; if none is available, author and bake a conservative pose on the existing rig, then reject it if visual/sole tests fail. A code-generated muscle curve alone is not proof of a convincing crouch.

Resolve muscle bindings through exact validated names, with errors when required bindings are missing. Preserve valid root-height data while authoring the required body/hip changes. Evaluate sole contact throughout entry/hold/exit; consider bounded foot IK only for residual contact errors after the pose is correct. Do not move the entire character up to conceal penetration. Separate crouch from lateral dodge, retain readable tells and hit eligibility, and preserve calm reduced-motion transitions.

Keep three lightweight score proxies on the existing kinematic root. Update their shapes/positions from cached, validated head/torso/leg pose references rather than adding per-bone physics. Convert rendered pose positions into the root's physics pose using the existing interpolation/contact-mapping principles; test fixed-step timing and fast projectiles. Retain collider-local ScoreTarget and one award per tomato.

### 10.2: movement in the ground plane

Extend MovingTarget with an optional grounded movement policy; retain the accepted horizontal policy as the default for photos and as a fallback. **One component remains responsible for Rigidbody.MovePosition.** Add a pure tested ArenaTargetMotion policy only when implementing this milestone, not a competing movement MonoBehaviour.

Start with a provisional authored arena **X [−3,3], Z [6,10.5]**, intersected with floor/wall clearance, camera-safe framing and avatar dimensions. These are proposed tuning values, not verified safe bounds at every aspect ratio. Compute visibility using the complete actor envelope, including height and HUD/safe-area exclusion, at varying depths. Re-evaluate on aspect/safe-area change. Reject or shrink unsafe paths; retain stationary fallback when no valid area fits.

Roam between seeded waypoints; diagonal/depth modes constrain waypoint choice. Curves use bounded control points and continuous velocity/acceleration limits, with swept collision checks for obstacles. Kinematic bodies do not automatically stop at walls: validate destinations and the entire swept segment. Keep Y determined by the floor, prevent any path entering the camera/spawn exclusion zone and verify ballistic reachability. A future flying policy can use an explicit bounded XYZ volume; grounded avatars will not float through that policy.

Reuse the existing projectile-independent dodge schedule, minimum 0.2 s warning and >=3 s cooldown. Plan the sidestep before the warning; discard it if its sweep/framing is unsafe. Never teleport to satisfy a late bound. Drive facing and locomotion from actual accepted velocity, blending idle/walk/run and turn/sidestep clips as assets are validated. Preserve 15/30-second difficulty tiers; change one tuning factor at a time and measure hit rates. No automatic every-shot dodge or predictive aim assist is proposed initially.

### 10.3: carnival arcade treatment

Keep collidable room/floor geometry and camera. Add an `ArcadeDecor` parent with non-colliding, non-raycast-blocking decoration: teal/cream wall panels, coral/mustard trim, a simple Splat sign, overhead pennants and two sparse balloon clusters outside the playable corridor. Use restrained floor bands/dots to indicate depth and a matte stage area under the avatar. Keep dark red hit effects readable against the palette and face lighting neutral.

Use shared opaque URP materials, simple low-poly meshes and static decoration. Keep one shadowed key light initially; use ambient/baked fill or a small unshadowed fill only if face readability needs it. Banners/props must not hide targets or intercept tomato aiming. Compare before/after gameplay-camera captures at multiple landscape aspects. Propose no extra post-processing, many transparent balloons, reflective floor or additional real-time shadow lights.

### 10.4–10.5: prove one personalized avatar before backend work

Evaluate a provider with one explicitly authorized adult reference, first through a private prepared-asset workflow. Compare face/full-body views with the owner's subjective likeness approval; do not use identity search or matching. Demonstrate the same idle/walk/crouch/dodge/hit/score flow and Android load before implementing the service. No existing personal photo is automatically authorized for a new provider upload.

GLB is a candidate data format, not a Humanoid guarantee. Prefer standardized body/skeleton outputs, provider-specific verified bone mapping and a material allowlist. The current Rocketbox Avatar asset cannot simply be assigned to a differently proportioned skeleton. Unity can construct a Humanoid through a HumanDescription, but validity must be checked and retargeting tested. [Unity AvatarBuilder documentation](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/avatarbuilder/buildhumanavatar).

Use one reviewed runtime loader plus a narrow rig adapter. Unity glTFast documents runtime importing, and MetaPerson's loader adds provider-specific Humanoid/material setup. Both are **evaluation candidates**, not installed dependencies or proof of URP 17.6/IL2CPP compatibility. [glTFast runtime import](https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@6.0/manual/ImportRuntime.html), [MetaPerson loader](https://docs.metaperson.avatarsdk.com/business-integration/unity/metaperson_loader/).

Keep game components in an application-owned wrapper; downloaded data supplies visuals/skin/skeleton only. Extend TargetModeController's avatar selection to a validated library entry, leaving GenericAvatarDefinition untouched. Swap only at Ready/Results and preserve the current active target until a candidate finishes validation. Do not load arbitrary downloaded Unity scripts, prefabs, shader code or AssetBundles as player-supplied content.

Proposed initial limits to test: 20 MiB download, 30k vertices/60k triangles, four skinned renderers/materials, 100 bones, four weights/vertex, 1024 textures (2048 face only if measured acceptable), 64 MiB estimated decoded asset memory. These are conservative engineering hypotheses, not measured device budgets. Validate GLB structure/accessors/finite values/skin indices, allocation totals, texture pixel counts and supported extensions before expensive decoding, then enforce runtime limits. Reject external resource URIs, unknown shaders/extensions, animations supplied as executable behavior, malformed rigs and excess resources. Hash and authenticated manifest checks do not replace structural validation. Bound load concurrency to one and dispose failed/evicted resources; generic mode remains usable offline.

### Provider decision matrix — researched 13 November 2026

“Documented” below means the provider publishes the feature; no paid API call or generated likeness/Unity/device test was performed. Prices are advertised USD amounts and need a current quote before purchase.

| Candidate | Inputs, output and animation evidence | Cost/limits | License/privacy gate | Assessment |
| --- | --- | --- | --- | --- |
| **Avatar SDK / MetaPerson** | REST API explicitly documents creation from a photo; full-body MetaPerson pipelines and rigged GLB/glTF/FBX exports; provider Unity loader configures a Humanoid | Advertised Pro $800/month, 1,000 avatars and $0.03 extra; company eligibility limits; advertised 7-day API trial, while API docs require an active paid entitlement for creation | Published policy allows customer-directed retention; obtain applicable API commercial order/DPA, no-training agreement, deletion/backup SLA and permission for the game context | **First POC candidate for the single-photo requirement**, conditional on terms, budget and real likeness/rig tests |
| **Avaturn** | Documented direct API requires frontal **and two side photos**, creates/export avatars; GLB, humanoid/Mixamo workflow; T1 static face vs T2 blendshape tradeoff | Advertised Pro $800/month, 1,000 avatars, $0.15 extra; direct API paid-only | API deletion documented, but precise API commercial license, source retention, training and backup deletion were not verified from accessible policy pages | Good multi-photo alternative; **does not satisfy one-photo flow as documented** |
| **Meshy** | Image-to-3D and separate biped rigging APIs; output is general generated geometry, not a proven personalized standardized head/body | Current API table: image mesh 20 credits, mesh+2K texture 30, rigging 5, animation 3/action; options change costs, USD per credit not verified | Paid-output ownership/private option published, but non-Enterprise input/output training is allowed unless opted out/agreed otherwise. Model retention policy is not a source-photo deletion promise | Do not use ordinary default settings for private likeness uploads; standardized topology and recognizable face unproven |
| **Didimo** | Official privacy/API licensing materials remain available, but current operational photo-avatar API access/export/pricing was not established in this audit | Not verified | Applicable API license, commercial game use and processing agreement would need confirmation | Reserve candidate, not implementation-ready |

Sources for Avatar SDK: [API](https://api.avatarsdk.com/), [pricing](https://avatarsdk.com/pricing-cloud/), [privacy](https://avatarsdk.com/privacy-policy/), [published terms](https://avatarsdk.com/eula/). The linked general terms contain product-specific wording and are not sufficient proof of the necessary API redistribution license. The [loader repository](https://github.com/avatarsdk/metaperson-loader-unity) lists BSD-3-Clause code, Android support and a built-in-pipeline baseline; its license does not license generated avatar content or prove our URP compatibility.

Sources for Avaturn: [required photo fields](https://docs.avaturn.me/docs/integration/api/create-avatar-with-api/), [API availability](https://api.avaturn.me/docs), [pricing](https://avaturn.me/pricing/), [Unity import](https://docs.avaturn.me/docs/importing/unity/), [body/face variants](https://docs.avaturn.me/docs/integration/bodies/). Documentation also warns of missing generation-failure notifications, so backend timeout/reconciliation would be required. Do not substitute Avaturn Live's policy for verified terms for this different API product.

Sources for Meshy: [image API](https://docs.meshy.ai/en/api/image-to-3d), [rigging](https://docs.meshy.ai/en/api/rigging), [API credit costs](https://docs.meshy.ai/en/api/pricing), [terms including training](https://www.meshy.ai/terms-of-use), [asset retention](https://docs.meshy.ai/en/api/asset-retention). Meshy's published API model retention is up to three days for non-Enterprise; this does not establish input-photo, training-copy or backup retention. [Didimo official policy/API-license index](https://privacy.didimo.co/).

**No provider is selected for production.** Our provisional preference is an inference from documented fit. If the authorized POC cannot meet likeness and animation requirements, use a prepared artist-assisted personalized head on a standardized body, disclose its limits, or keep the generic character; do not label that fallback as successful AI likeness generation.

### Proposed backend and player flow — approval only

```mermaid
flowchart LR
  U[Unity creator and private library] --> A[Authenticated FastAPI v1]
  U --> Q[Short-lived private upload grant]
  Q --> S[Quarantine object storage]
  A --> P[(PostgreSQL jobs and ownership)]
  P --> O[Transactional outbox]
  O --> R[Redis job queue]
  R --> W[Isolated worker and validators]
  S --> W
  W --> V[Replaceable generation provider]
  W --> D[Private validated asset storage]
  D --> U
```

Use a managed OIDC identity flow appropriate for a public mobile client (PKCE, no embedded client secret) or an explicitly approved anonymous account/session system. FastAPI checks signed token issuer/audience/expiry and derives ownership server-side. PostgreSQL is authoritative for jobs, assets, quotas, consent-policy version and deletion state; Redis is a delivery queue, not the only job ledger. A transactional outbox avoids committing a job without reliably enqueueing it. Workers claim leased/versioned jobs, retry bounded transient failures and are idempotent. Cancellation/deletion wins against late provider responses. Provider credentials stay in the worker's secret store.

Proposed application endpoints (not invented provider endpoints):

| Endpoint | Contract |
| --- | --- |
| POST /v1/avatars/jobs | Authenticate; authorize eligibility/consent; atomically reserve quota and idempotency key; create job and one bounded short-lived upload grant |
| POST /v1/avatars/jobs/{id}/upload-complete | Owner-only; verify uploaded object/size/checksum and safely decode/re-encode before queueing; idempotent |
| GET /v1/avatars/jobs/{id} | Owner-only actual Queued/Generating/Processing/Validating/Ready/Failed/Cancelled status and safe error code; upload pending is an explicit substage, no fake percentage |
| POST /v1/avatars/jobs/{id}/cancel | Persist cancellation intent, revoke grants, stop local work, request provider cancellation/deletion, reconcile late completion |
| GET /v1/avatars/{id} | Owner-only manifest and short-lived download grant; never grant access using ID alone |
| DELETE /v1/avatars/{id} | Immediately revoke access; durable asynchronous deletion across object versions/provider/cache, with honest pending status and retries |

A list/library endpoint and deletion-receipt status will also be needed; specify them with the approved API contract. Use indistinguishable unauthorized/not-found responses for foreign objects, owner-qualified database queries and authorization tests for every route. Validate webhook signatures/timestamps and replay IDs. Fetch provider assets only from approved HTTPS hosts, with redirect/SSRF controls. Never log photographs, image bodies, tokens or signed storage URLs.

Suggested upload policy: JPEG/PNG only initially, <=8 MiB and <=16 megapixels; inspect file signature and decoded dimensions, limit decode CPU/memory, reject corrupt/animated/multi-page images, strip metadata by re-encoding. Picker MIME alone is insufficient. Enforce limits in the upload grant and again server-side. Quarantine has no public ACL; private storage uses encryption at rest and least-privilege service identities. Rate-limit by authenticated owner plus abuse-aware network limits; atomically cap concurrent jobs and daily generation/spend quota. Initial mock-backed tests require no live provider or paid service.

**Proposed retention, subject to provider contract and approval:** local preview stays local until explicit upload; discard local source cache after cancellation/upload or app recovery policy. Expire abandoned server uploads within one hour. Delete source images as soon as processing no longer needs them and enforce a maximum 24-hour source TTL; fail the pipeline if the provider cannot honor the disclosed policy. Remove unaccepted generated outputs after 24 hours. Keep accepted avatars private until deletion/account removal under a disclosed inactivity policy. Revoke deleted assets immediately and purge primary copies within a proposed 24 hours; provider confirmations and backup expiry must be separately tracked and disclosed. Propose backups containing generated assets only, <=30-day expiry, with deletion tombstones replayed after restoration. These are design targets, not implemented guarantees or provider promises. Failed/cancelled jobs use the same cleanup path; late results are deleted, not resurrected.

Start the personalized-avatar pilot with authorized adults only. Do not infer age/identity from the face or treat self-attestation as proof. Define intended player ages/regions and obtain the appropriate policy/consent review before uploads are enabled. If children or photographs of minors are to be supported, design and approve a verifiable parent/guardian flow first; otherwise that flow stays disabled. Collect minimal evidence, not unnecessary identity documents. Include an accessible likeness-abuse report/takedown route, authenticated deletion, documented human review and revocation of reported assets. No public gallery, identity search or training permission is included. Provider contracts must cover private processing, no training, subprocessors, location, retention and deletion. Technical controls alone do not establish legal compliance.

Later Unity UI extends the existing uGUI menu only at Ready/Results: Avatar Creator → system picker → local photo preview/clear permission disclosure → explicit upload → actual job state/cancel/retry → private 3D viewport → accept/regenerate/delete. Rotate/zoom controls must consume input and never throw tomatoes. Regenerate creates an explicit new quota-consuming job; it must not silently re-upload a deleted source. Store short-lived access tokens appropriately, keep provider keys out of PlayerPrefs/APK, expire cache manifests, and handle offline/background/restart recovery.

Android's system picker grants access to selected items without broad library permission; the documented Activity contract falls back to ACTION_OPEN_DOCUMENT when unavailable. Evaluate a minimal native bridge compatible with Unity's actual activity and API 26 minimum, using cancellable content-URI reads and decode limits. No picker dependency is installed during this audit. [Android photo picker documentation](https://developer.android.com/training/data-storage/shared/photo-picker).

## C. Files to modify after approval

Paths below describe proposed scope, not changes already made. New components will be created only when justified by the milestone.

| Milestone | Exact existing files / proposed new paths |
| --- | --- |
| 10.1 | `Assets/Editor/AvatarSetupTools.cs`; `Assets/Scripts/AvatarTarget.cs`, `AvatarHitRegion.cs`; `Assets/_Project/Avatars/Prepared/GenericAvatar 1/Avatar.controller`, `AvatarTarget.prefab`; owned `Prepared/Dodge 1.anim`, `Telegraph 1.anim`, `HitReact 1.anim`; new owned crouch/recovery clips under `Assets/_Project/Avatars/Prepared/`; `Assets/Editor/AvatarVisualChecks.cs`, `SplatPlayModeSmoke.cs`, `SplatProjectTools.cs`; `Tests/GameplayChecks.cs` |
| 10.2 | `Assets/Scripts/MovingTarget.cs`, `ArcadeTargetMotion.cs`, `AvatarTarget.cs`, `RoundUI.cs`; new `Assets/Scripts/ArenaTargetMotion.cs`; `GameScene.unity` references/tuning; tests above |
| 10.3 | `Assets/_Project/Scenes/GameScene.unity`; new shared materials/meshes under `Assets/_Project/Art/ArcadeArena/`; existing floor/wall materials only if approved visual scope requires it |
| 10.4–10.5 | Feasibility evidence docs; one authorized prepared asset outside public/source-photo history; `AvatarTargetDefinition.cs`, `TargetModeController.cs`, `AvatarTarget.cs`; candidate `RuntimeAvatarLoader.cs`, `AvatarRigAdapter.cs`, `AvatarLibrary.cs`; `Packages/manifest.json`/lock only for the approved proven loader |
| 10.6 | New `Backend/` project: `app/main.py`, `api/v1/avatars.py`, `auth.py`, `models.py`, `workers.py`, `providers/base.py`, `providers/mock.py`, `storage.py`, `validation.py`, migrations and tests; exact file split refined when implementation begins |
| 10.7–10.8 | `RoundUI.cs`, `TargetModeController.cs`; justified creator/picker/client/library files in `Assets/Scripts/AvatarCreator/`; native Android bridge under `Assets/Plugins/Android/`; dedicated preview assets under `Assets/_Project/Avatars/Preview/`; no duplicate round/score systems |
| 10.9–10.10 | Integration/security/device tests and QA docs; optimize only measured bottlenecks; no production signing/publishing changes |

Original FBX/texture binaries, Rocketbox license notices, projectile physics and unrelated dirty files stay outside the planned animation fix. Preserve GUIDs and `.meta` files for existing assets. If a change needs new source animation, record its license before import.

## D. Architecture decisions

Keep GameSession as the lifecycle owner, GameScore as the award owner and TomatoImpact's first-hit/round identity rules intact. Retain one physics actuator and visual-child animation with root motion off. Use local policies before introducing a navigation dependency; this arena does not currently need NavMesh agents. Keep photos on accepted horizontal movement while proving avatar X/Z behavior. Share the bounded target hit effects and generic fallback. Use standardized rigged outputs rather than arbitrary AI meshes.

Introduce the network/backend boundary only after the personalized runtime POC passes. PostgreSQL plus private storage and queued workers is justified by durable ownership/deletion and long-running jobs, but is not necessary for 10.1–10.3. Do not add empty network classes or an enabled upload button while the service is unavailable.

## E. Risks and approval decisions

- Root-height preservation does not prove grounding; authored motion and retargeting can fail differently across rigs. Bone exposure/import optimization must be checked against the actual skinned skeleton, especially given the weak existing walk articulation.
- The preparation tool's direct refinement ownership guard accepts its `Generated` folder, while the currently referenced copied clips live in `Prepared`. The 10.1 tool change must safely recognize the exact owned prepared assets; blindly invoking refinement or rebuilding a new avatar is not the proposed fix.
- Fixed root hitboxes can score invisible space during crouch; pose-following proxies require physics/render timing tests and may still be approximate around limbs.
- Depth increases target angular-size variation and can make misses less readable. Keep speed/distance conservative, test reachable collision space, and preserve camera framing initially.
- No provider has passed authorized likeness, rig, commercial-game-license, privacy or Android-output acceptance. Provider claims and public demos are insufficient to close that gate. No subscription or automatic upload is authorized.
- The provisional runtime/security limits and performance goals require a representative phone. Proposed starting goal: stable 30 FPS on the agreed minimum phone, then evaluate 60 FPS on better devices; record CPU/GPU percentiles, GC, animation/physics time, draw calls, texture/asset memory, download size and a 20+ round thermal session. This is a proposed target, not achieved performance.
- Existing AI/IAP packages and BILLING permission remain unrelated pre-existing release-review items; do not remove them as an audit side effect.
- Distribution regions/player ages, provider budget, licensed crouch/locomotion quality, processing contract and an explicitly authorized adult POC subject must be decided before the relevant later gate. They do not prevent starting a local approved crouch fix.

## F. Implementation performed for 10.0

Created this report only under `Docs`. Created diagnostic output under `Builds/Phase10_Audit` and a temporary Editor probe only inside the pre-existing disposable native project at `Builds/Phase9_Remainder/NativeProject/Assets/Editor/Phase10AuditProbe.cs`. The probe opens/evaluates the copied scene without saving production assets. It samples named Animator states and mesh/bone positions; it does not fix animation. No backend, creator interface or new gameplay behavior was implemented. Git changes were not staged/reset/stashed/committed.

## G. Verification

| Check | Actual result in this audit | Limit |
| --- | --- | --- |
| Runtime compilation, Editor + Android branches; Editor tool compilation | Passed via `Tests/RunChecks.ps1` | Assembly compilation does not establish installed Android behavior |
| Existing source/helper/asset regression | **1,132,324 assertions passed** | Suite lacks crouch sole/knee acceptance; passing result coexists with the measured defect |
| Native sampled animation | **126 poses sampled successfully**, valid Humanoid; native process exits 0 | Grounding acceptance **fails** in dodge/tell/hit samples; samples exclude full transitions and moving/mirrored playback |
| Existing isolated Unity Play Mode regression | **19 passed, zero test errors**, fresh report timestamp `2026-11-13T17:34:46.1373678Z` | Physics/transforms/scoring/cleanup; not visual, audio, mobile input or motion-quality signoff |
| Native preview references | Prior Phase 9 report: **56 passed** | Historical evidence, not rerun as a fresh 10.0 preview validation |
| Console/log review | Probe log has no exception/compiler-error matches; smoke log contains a UnityEditor.Search.SearchDatabase startup indexing exception, separate from the 19 passing gameplay checks | No gameplay-script exception identified; the Editor is not exception/warning-free, and the indexing issue remains recorded rather than silently counted as a pass |
| Device/build | No new APK, provider execution or Android device test in this audit | Previous development APK remains the Phase 9 build |

Evidence is in `Builds/Phase10_Audit/Checks.json`, `NativePlayModeSmoke.json`, `AnimationSamples.json`, `AnimationSummary.json`, `ProductionHashes.json`, `ProductionVerification.json`, and `GitStatus.txt`; logs are `Builds/Phase10-Audit.log` and `Builds/Phase10-PlayMode.log`. All **245** snapshotted production files under Assets/Packages/ProjectSettings remained byte-for-byte unchanged, with no additions/deletions in those trees. Historical reports remain separate from fresh audit evidence.

## H. Manual testing of the current defect

1. Open the existing project in Unity **6000.6.8f1**, leave Play Mode and let imports finish. Open `Assets/_Project/Scenes/GameScene.unity`. Do not change the floor, camera or avatar Y position.
2. Enter Play Mode, dismiss Help, choose **Target: Avatar**, and Start. The runtime AvatarTarget is created by mode selection; it will not be a saved scene object before then.
3. In Hierarchy select AvatarTarget and expand its Visual/model hierarchy. Open **Window → Animation → Animator** for its Animator. Watch TelegraphDodge/Dodge and hit reactions; there is no Crouch state yet.
4. At a dodge/tell, use the Unity Editor toolbar Pause, then inspect feet in Scene view from front and side. Keep the game paused and use Step to advance frames. Record shoe/floor intersection and knee bend; do not save Play Mode pose edits. A camera-facing screenshot alone may hide the soles.
5. Enable collider Gizmos and inspect HeadHitbox/BodyHitbox/LegsHitbox while the visible pose changes. They currently remain fixed relative to the root. Test an ordinary head/body/leg tomato hit and verify one award per throw.
6. Resume and test the game's Pause/Resume, a completed 45-second round and Retry, both photo modes, attached photo marks, stationary room marks, and 40 persistent-mark limit. Repeat with Reduced motion. Inspect Console separately from the expected demonstrated grounding failure.

**Inspector baseline, unchanged:** root Rigidbody kinematic/use gravity off/interpolate; Animator root motion off; photo position (0,1.7,7); runtime avatar root Y=1.23; camera (0,1.7,2)/65°; tell 0.25 s, dodge distance 0.7 m/duration 0.35 s, cooldown 3 s; movement speed 1.5 and multipliers 1.35/1.7. Do not tune these to hide the defect.

10.1's proposed new acceptance tests: sample soles throughout entry/hold/exit and mirrored transitions against the real floor (initial tolerance 1 cm), demonstrate visibly increased knee flexion with appropriate hip/ankle response, test planted-foot horizontal drift, verify all three hit regions follow the visible crouch and score once, test moving/stationary/pause/retry/reduced-motion, and compare front/side/gameplay captures. Numerical thresholds supplement subjective animation review.

## I. Dependency-aware roadmap and next approval

| Milestone | Dependency and exit gate |
| --- | --- |
| **10.0 audit** | Report delivered; production untouched; **await architecture approval** |
| **10.1 crouch** | Approval → fix pose/bindings/grounding and proxy alignment → native sampled, transition, collision and user visual acceptance |
| **10.2 X/Z movement** | Grounded animation → bounded paths, velocity animation, safe fair dodges → visibility/sweep/reset/hit tests and gameplay acceptance |
| **10.3 arena** | Stable playable corridor → decorative redesign → multi-aspect visual review and measured device comparison |
| **10.4 generation feasibility** | Research in this report is preliminary; confirm applicable terms/budget/privacy, obtain authorized reference and evaluate real samples → documented candidate decision |
| **10.5 runtime personalized POC** | One prepared personalized output and reviewed loader → recognizable/rigged/animated/scoring Android proof; **full backend remains gated until this passes** |
| **10.6 backend** | POC accepted + backend/provider/data-policy approval → mock-first authenticated jobs/storage/validation/deletion, then separately approved live adapter |
| **10.7 upload UI** | Approved API/auth/policy → Android picker, preview/authorization, upload, truthful status, cancellation and network/lifecycle failures |
| **10.8 preview/activation** | Validated runtime assets → bounded rotate/zoom viewport, accept/regenerate/delete, private library and generic fallback |
| **10.9 end-to-end** | Real authorized pipeline → ownership, failure/retry/cancel/delete/late-result tests and actual likeness/animation acceptance |
| **10.10 Android QA** | Minimum phone/budgets agreed → profile repeated rounds/loading/background/thermal behavior, resolve measured bottlenecks; release signing/publishing requires separate approval |

Approve the local animation/movement/arena direction and staged personalized-avatar architecture before 10.1. Approval to begin 10.1 does not authorize a provider subscription, photo upload, backend deployment or production release. Provider commitment and the backend remain separate later decisions after proof of concept.
