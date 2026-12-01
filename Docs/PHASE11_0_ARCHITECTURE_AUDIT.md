# Phase 11 architecture and feasibility audit

> **Superseded by the fully offline direction.** See [Phase 11.1A offline feasibility](PHASE11_1A_OFFLINE_FEASIBILITY.md). The cloud architecture below is retained as history and must not be implemented for the current request.

Prepared 22 November 2026, Asia/Calcutta. Status: **11.0 audit complete; implementation awaits approval.**

The existing game can plausibly host personalized Humanoid characters after a small binding extension. It cannot currently load or validate downloaded characters. No candidate is approved for production: likeness, this game's animation compatibility, Android loading, redistribution rights and a no-training retention agreement still need proof.

Recommended first evaluation: Avatar SDK MetaPerson, behind a replaceable backend adapter, subject to privacy and commercial approval. Deliver Unity-prepared, platform-specific visual assets rather than arbitrary provider GLBs directly to gameplay. Didimo is a credible alternative, especially for a custom standardized rig. A controlled artist-assisted head/body pipeline is the fallback if neither passes.

This audit creates only this report and [the proposed OpenAPI contract](PHASE11_OPENAPI.json). No production scripts, prefabs, scene, packages, project settings or existing documentation are modified. No photo was uploaded, service activated, infrastructure deployed, account created or asset purchased.

## 1 Findings

### Repository inspection

Read the Phase 10 offline handoff completely, and inspected the project review, Phase 9 remainder handoff, development progress, QA checklist, runtime scripts named in the request, avatar setup/crouch tools, prepared definition/prefab/controller, packages, settings, test runners and recorded verification evidence.

Actual project: Unity 6000.6.8f1, URP 17.6.0, Input System 1.20.1, Android ARM64, 45-second rounds. Source AndroidTargetSdkVersion is **0, automatic**, while the last packaged APK targets API 36; do not confuse that artifact fact with a pinned project setting. Minimum API is 26. No runtime glTF/VRM package or personalized-avatar backend exists in the inspected project.

The workspace has many existing tracked modifications and untracked game files. Read-only Git status required per-command safe-directory configuration and disabling the LFS clean filter, because the sandbox cannot write Git's LFS temporary directory. No global Git configuration, index, commits or pre-existing files were changed.

### Architecture map and integration points

| Existing file or asset | Actual responsibility | Phase 11 implication |
| --- | --- | --- |
| AvatarTargetDefinition.cs | Accepts an inactive prepared prefab, valid Human Avatar/controller, basic pose references, kinematic body, at least three regions and provenance/rights flags. | This is an offline readiness check, not downloaded-model validation. It does not fully validate the leg chain, topology, security or likeness. Preserve the generic definition as fallback. |
| TargetModeController.cs | Instantiates one prepared target, injects session/score/settings/floor before activation, switches only in Ready/Results. | Add an accepted-avatar selection path and safe instance replacement; never swap a live target during Playing/Paused. |
| AvatarTarget.cs | Six-state Humanoid controller, procedural arms/stepping/crouch, explicit bone references, pose-following hit proxies and bounded impact particles. | Bind every required bone and proxy before activation; clear cached poses on replacement. Standardize proportions rather than rewriting its movement. |
| AvatarSetupTools.cs / AvatarCrouchTools.cs | Editor-only import/setup and serialized wiring; crouch preparation includes Rocketbox-specific bone names. | Cannot run these tools on Android. Extract a small provider-neutral binding seam after approval; retain the bundled setup unchanged. |
| AvatarPreviewUI.cs | Clones the definition's visual Animator; owns one 512-square RenderTexture, one camera, one fill light; handles orbit/face/full-body/zoom/cleanup. | Feed validated visual data into the same preview; replace fixed 2.4-m framing assumptions with contract landmarks if necessary. No second preview subsystem. |
| MovingTarget.cs | Sole kinematic Rigidbody actuator, FixedUpdate, floor/frustum/obstacle bounds, pause/reset, photo attachments. Bounds are captured in Awake. | Finish visual/proxy binding while root is inactive, before Awake calculates extents. Do not replace visual geometry after activation without explicit bounds refresh. |
| ArenaTargetMotion.cs / ArcadeTargetMotion.cs | Seeded paths, independent fair dodge schedule, speed caps and difficulty. | Reuse without provider-specific changes. |
| AvatarHitRegion.cs / ScoreTarget / TomatoImpact | Existing per-round, first-impact scoring and avatar hit notification. | Reuse three owned proxies. Never accept provider collision scripts. |
| RoundUI.cs / GameSession.cs | Existing Creator entry, Back routing, UI blocking, 45-second clock, pause/background/retry. | Creator subflows remain modal and restricted to Ready/Results; network progress uses unscaled time. |
| Prepared AvatarTarget.prefab / GenericAvatarDefinition.asset | Inactive root, explicit serialized leg/arm/proxy references, existing licensed controller. | Preserve GUIDs, source assets and licenses; retain as the guaranteed local fallback. |

No existing gameplay requirement needs a new physics authority, different camera, arena rewrite, changed scoring or new persistent avatar splatter system.

## 2 Proposed architecture

### Provider comparison

These are documentation findings as checked on the audit date, not successful generations. No sample likeness has been visually evaluated.

| Criterion | Avatar SDK MetaPerson | Didimo / Popul8 | Reallusion Headshot 3 / Character Creator |
| --- | --- | --- | --- |
| Photo and geometry | Single-photo, rigged full-body/head output and facial blendshapes documented; recognizable-likeness claim is the provider's. | Photo-based animatable characters documented; actual sample required. | Photo-based 3D head shape/refinement on rigged CC characters documented. |
| Rig and animation | Mixamo-compatible rig documented; Unity Humanoid conversion for this project unproven. | Current product offers rig/topology adapters through Enterprise; older geometry specification documents Mecanim/Mixamo compatibility. Do not assume old and new outputs identical. | Animation-ready character workflow; this controller's retargeting remains untested. |
| Formats | FBX, GLB/glTF. | Current technical page: FBX plus maps/data; older specification also lists glTF. Confirm chosen product/version. | CC authoring pipeline and FBX export; validate selected export preset. |
| API | Documented asynchronous REST API. | REST/API generation and headless CLI documented; exact access/product contract requires confirmation. | No supported public hosted photo-generation REST contract verified; desktop authoring candidate. |
| Commercial rights | Subscription/custom terms and redistribution review required. | Paid commercial plans; runtime/custom integrations need Enterprise scoping. | Ordinary content export rights do not automatically authorize an in-game character-generation service; Enterprise inquiry required. |
| Retention and training | Public privacy policy permits image-derived algorithm training. Custom no-training/deletion terms are a release prerequisite. | Public privacy policy includes likeness-data research/machine learning and non-fixed retention. Require specific processor/no-training/deletion terms. | Local authoring can reduce transfers, but any cloud/AI feature's processing and retention must be reviewed; no blanket offline privacy claim. |
| Cost | Pricing page lists Pro $800/month, 1,000 generations, $0.03 extras, eligibility limits; billing selection, access and custom privacy terms require written confirmation. Enterprise quote otherwise. | Pricing page lists monthly Indie EUR29 / Pro EUR39, ten photo/trait generations, EUR10 per extra 100; runtime/custom Enterprise quote. These are not verified hosted-game API economics. | Product page displays CC5+Headshot bundle regular $498 / promotional $329; license and service automation costs additional/unknown. No per-job API price verified. |
| Time and limits | Product page estimates about 40 seconds full-body, not an SLA. API documents 75 requests/min per PlayerUID client mode, 150/min developer mode, separate download bucket and possible account quotas. | No contractual generation latency or numeric hosted API rate limit verified. Obtain before selection. | Authoring time and automation throughput unknown; no API rate limit verified. |
| Likely failures | Photo pose/lighting/hair/glasses/teeth problems, queue/quota/export failures; documented input guidance. | Validation rejection, including minors on current technical page; rig/version and hair/material mismatch require evaluation. | Photo angle/occlusion, manual refinement, export/material mismatch and unavailable service automation. |
| Unity runtime | Native Unity preparation proposed; no plugin or Android proof performed. | Native Unity preparation proposed; Unity/Android marketing support is not this project's device proof. | FBX must be prepared before runtime delivery; no Android proof performed. |

Sources: [Avatar API](https://avatarsdk.com/avatar-api/), [pricing](https://avatarsdk.com/pricing-cloud/), [API documentation](https://api.avatarsdk.com/), [privacy](https://avatarsdk.com/privacy-policy/); [Didimo technical overview](https://didimo.co/technical/), [geometry specification](https://developer.didimo.co/docs/mesh), [pricing](https://didimo.co/pricing/), [privacy](https://privacy.didimo.co/privacy-policy/); [Headshot product](https://www.reallusion.com/character-creator/headshot/), [image workflow](https://www.reallusion.com/character-creator/headshot/photo-to-3d-head.html), [Reallusion licensing FAQ](https://www.reallusion.com/license/content.html).

Provider pages are mutable; earlier search excerpts described Avatar SDK API as Enterprise-only while the directly opened current pricing/API pages list eligible Pro access. Confirm the actual account offer rather than relying on search snippets or assuming the lower tier grants custom privacy terms.

**Decision:** MetaPerson is the first technical candidate, not an approved purchase or privacy endorsement. Didimo is the second candidate. Neither is verified against every requirement. If custom no-training terms, compatible output or acceptable likeness are unavailable, stop real-photo processing. Hybrid alternative: licensed reusable body/rig, artist-reviewed personalized 3D head reconstruction, skin/eye texture bake, licensed hair cards, retopology/skinning and the same Unity validation worker. This is slower/manual and still needs base-asset and service redistribution rights.

### Versioned asset contract proposal

Contract identifier: **splashmates.avatar/1.0**. Limits below are proposed acceptance budgets, not measured Android performance.

| Field | Required contract |
| --- | --- |
| Delivery | Signed JSON manifest plus one LZ4 Unity visual AssetBundle per platform. Android bundles built with 6000.6.8f1 / URP17.6.0 and a pinned processing revision; separate Windows bundle for Editor QA. Reject different build profiles until explicitly compatibility-tested. |
| Provider intermediate | FBX preferred for Unity's controlled import. Provider GLB may be an intermediate only after a verified server conversion. Raw FBX/GLB is never treated as an Android Humanoid prefab. |
| Coordinates | Unity-prepared left-handed coordinates, +Y up, +Z character forward, meters; unit root scale, identity visual rotation. Existing player-facing offset applied by owned assembly. |
| Scale and placement | Normalize standing height to existing 2.4 m. Visual feet at root-local Y=-1.2; floor placement retains about 0.03-m clearance. Reject disproportionate/envelope-incompatible output rather than moving the camera. |
| Skeleton | Canonical unique nodes: Hips > Spine > Chest > Neck > Head; Chest > LeftShoulder > LeftUpperArm > LeftLowerArm > LeftHand and mirrored Right chain; Hips > LeftUpperLeg > LeftLowerLeg > LeftFoot and mirrored Right chain. Optional UpperChest, toes, eyes, jaw/fingers explicitly mapped. Twist/helper bones allowed within the bone cap. Export complete canonical-path to HumanBodyBones map. |
| Bind pose | Approved T-pose, finite transforms/inverse bind matrices, consistent skin bind poses and rest transforms, no negative/nonuniform root scale; normalized weights, maximum four influences/vertex. Skeleton optimization disabled or every required transform explicitly exposed. |
| Humanoid | Imported Avatar must be isValid and isHuman. Mandatory arm, chest, hip, head, upper/lower leg and foot transforms must resolve uniquely. Matching bone names alone is insufficient. |
| Animation | Local approved controller only; Idle/Traverse/TelegraphDodge/Dodge/Recover/HitReact; MotionState integer, DodgeDirection float, MirrorDodge bool. No root motion, provider controllers, animation events or StateMachineBehaviours. Validate retargeted body-height curves and all procedural layers. |
| Geometry and hair | Actual personalized 3D head geometry plus facial textures. Inspect front/three-quarter/profile and wireframe; whole-photo overlays fail. Hair cards/mesh only, no simulated strands or physics scripts. |
| Rendering | At most 30,000 triangles, 40,000 vertices, four renderers, six material slots, 128 skin bones total, eight textures at <=1024 each. Owned URP material templates only; merge/atlas as needed. No supplied shaders or shader graphs. |
| Memory | <=32 MiB download, <=128 MiB expanded package estimate, <=64 MiB additional steady resident memory and <=128 MiB load-time increase. Peak includes old/new model coexistence and preview. Android ASTC6x6 texture variant plus tested ETC2 fallback where needed. Reject if either structural or measured budget fails. |
| Landmarks and hits | Manifest landmarks for head/chest/hips/feet and visual bounds. Owned head sphere/body and legs capsules fitted to normalized skeleton, then driven by existing cached poses. No provider colliders/Rigidbodies. Verify head/body/leg scoring during crouch and dodge. |
| Integrity and trust | Owner-authorized manifest; SHA256 and exact byte length; signature over canonical manifest bytes with key ID, platform, app/contract version, asset revision and digest. Public verification key in app, signing key server-only. Hash alone is not authenticity. |
| Provenance | Provider/pipeline/model revision, permitted-use/license reference, processing version, source authorization/notice version and restricted consent-record reference. Never include the photograph, face embedding, provider secret or source URL in manifest. |
| Errors | UnsupportedContract, WrongPlatform, IntegrityFailed, UntrustedSigner, TooLarge, RigInvalid, MissingBone, MaterialUnsupported, BudgetExceeded, Deleted, NetworkUnavailable. Localized safe messages; delete partial data and retain selected valid avatar or generic fallback. |

### Rig loading and animation binding feasibility

Unity documents runtime [AvatarBuilder.BuildHumanAvatar](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AvatarBuilder.BuildHumanAvatar.html), but it needs an appropriate HumanDescription and valid hierarchy. Its existence does not prove a chosen GLB loader, bind pose or animation compatibility.

Proposed simpler delivery uses Unity's existing [AssetBundle APIs](https://docs.unity3d.com/6000.0/Documentation/Manual/AssetBundlesIntro.html), already available in this project:

1. A restricted worker accepts only bounded model/image inputs, strips external references and reconstructs an owned visual hierarchy.
2. A pinned Unity Editor worker imports the standardized FBX, configures its Humanoid map/T-pose, imports texture settings and runs rig/retarget/pose checks. Dedicated build-worker licensing is a prerequisite.
3. It builds a visual-only prefab with Animator, exposed transforms, meshes, skinning, approved materials and the imported Avatar. Controller, gameplay scripts, cameras, lights, particle systems, events and colliders are excluded. Inspect every dependency before signing.
4. Android verifies manifest signature/profile/digest/length before AssetBundle parsing, loads asynchronously from a private bounded cache and validates the instantiated visual while inactive.
5. Owned code clones the generic gameplay wrapper inactive, removes its visual, attaches the validated visual, assigns the local controller, binds all bones and owned hit proxies, injects existing movement/session references, then activates. Caches must initialize afresh; never mutate the generic asset.
6. The same accepted visual handle supplies the existing preview. Reference counting keeps textures/meshes alive until both preview and gameplay release them; unload only afterward.
7. Replacement is atomic at Ready/Results. Failure leaves the old valid selection or generic available.

AssetBundles cannot deliver new managed assemblies, but serialized components can invoke existing behavior and malformed assets can attack native parsers. Therefore worker reconstruction, component/dependency allowlists, pinned tooling, isolated processing and trusted signed output are necessary. A post-load component scan alone is insufficient security.

This workflow is **proposed, not proven for personalized output**. Milestone 11.1 must package and load one real generated sample on Android, not merely import FBX in the Editor. If this fails, revisit the delivery choice before 11.2. A runtime glTF/VRM loader is an alternative only after a separate Unity6/URP/IL2CPP/rig proof; no such dependency is approved now.

## 3 Exact files to modify

**This milestone:** add only Docs/PHASE11_0_ARCHITECTURE_AUDIT.md and Docs/PHASE11_OPENAPI.json.

**Proposed after approval, not applied:**

| Files | Narrow change |
| --- | --- |
| Assets/Scripts/AvatarPreviewUI.cs | Add creator subflow/photo consent/status and validated visual input, reuse existing preview resources. |
| Assets/Scripts/AvatarTarget.cs | Add provider-neutral inactive binding/reset method for all pose bones/proxies; preserve animation and hit logic. |
| Assets/Scripts/TargetModeController.cs | Add accepted selection and guarded replacement with generic fallback. |
| Assets/Scripts/AvatarTargetDefinition.cs | Preserve offline definition; expose reusable rig readiness without confusing runtime provenance/authorization with a bool. |
| Assets/Scripts/RoundUI.cs | Route Creator Back/cancel and keep menu/UI blocking. |
| New Assets/Scripts/PersonalizedAvatars/AvatarGenerationClient.cs, AvatarGenerationContracts.cs | Authenticated job requests, real states, timeout/cancellation and structured errors; no provider keys. |
| New AvatarAssetLoader.cs, AvatarLibrary.cs in that directory | Bounded integrity-checked downloads, validation, resource handles and local accepted selection/deletion. Keep pure validators in the contracts file unless complexity justifies separation. |
| New AndroidPhotoPicker.cs plus Assets/Plugins/Android/SplashMatesPhotoPicker.androidlib/ | Minimal native system-selection bridge; exact Gradle/manifest changes reviewed in 11.4. |
| New Assets/Editor/PersonalizedAvatarBuildTools.cs and worker template | Controlled Humanoid import, normalized materials, stripped visual export and reports. Reuse owned setup logic without invoking the Rocketbox-specific refinement on other models. |
| New Tests/PersonalizedAvatarChecks.cs and Assets/Editor/PersonalizedAvatarChecks.cs; existing test runners | Contract, rig, lifecycle and native regression coverage. |
| New Backend/ directory | FastAPI application, auth/storage/provider interfaces, migrations, outbox/tasks, mock provider, tests and local-only configuration examples. No credentials or deployment. |

All new Unity assets receive .meta files. Preserve all existing GUIDs. MovingTarget, ArenaTargetMotion, ArcadeTargetMotion, AvatarHitRegion, GameSession, projectile/splatter/score/audio/haptic scripts, camera/arena scene, packages and generic prefab should need no behavioral changes. Any necessary exception must be justified by a failing test.

## 4 Dependencies and prerequisites

11.1 requires explicit audit approval, one authorized adult reference photo supplied for the chosen workflow, verified provider evaluation access, approved remote-processing/no-training/retention terms and usage rights, an authorized generation budget, licensed Unity worker access and an Android phone for loading QA. None is inferred from the prior generic-avatar permission.

No suitable photo or provider credentials are available in the inspected project. Do not search the PC for personal photos, reuse the existing child photograph or upload it as a sample. If these prerequisites remain absent, stop 11.1 and report them; generic or mock output cannot satisfy it.

11.3 additionally needs an agreed guest/account policy, host region, retention policy and intended markets. Local Docker/storage substitutes may be used for tests after implementation approval; that does not authorize deployment. Pin and review actual package versions at implementation time.

## 5 Implementation details proposed for later milestones

### Backend and API

FastAPI, PostgreSQL, private S3-compatible object storage, Celery with a durable RabbitMQ broker, and a PostgreSQL outbox/reconciliation loop. Redis can serve bounded rate counters; it is not the sole job record. Mock and real adapters share submit/poll/cancel/delete capabilities and declare limitations. Mock mode must visibly identify its result as generic test data.

Authenticate registered users through a suitable OIDC flow with PKCE, or issue short-lived guest access tokens plus rotating refresh credentials. Guest tokens establish a server-owned principal; UUID job IDs do not authenticate. Store refresh credentials through Android Keystore-backed storage, not PlayerPrefs. Lost guest credentials can mean lost access; disclose this until account recovery exists. No device identifier or app-embedded shared secret is sufficient identity.

[OpenAPI proposal](PHASE11_OPENAPI.json) defines session bootstrap/refresh, job create/upload-complete/status/cancel, avatar list/get/accept/delete/download ticket and private abuse reports. No deployed base URL exists. Global Bearer authentication applies except session bootstrap/refresh; every resource query constrains owner_id to the authenticated principal, returning 404 for another owner's resource. Apply least-privilege database roles and optionally forced row-level security as defense in depth.

State path:
Created -> AwaitingUpload -> Queued -> Generating -> Processing -> Validating -> Ready.
Created/AwaitingUpload/Queued/Generating/Processing/Validating may become Failed, Cancelled or Expired. Terminal states never transition to Ready. Cancellation commits before acknowledging; a late provider completion is discarded and cleaned up. Ready result cancellation returns conflict; use avatar deletion instead. Acceptance is a separate avatar lifecycle, not another generation state.

Proposed defaults: one active job/principal, three new jobs/day, five accepted avatars, 60 status reads/minute, five guest bootstraps/hour/IP with abuse controls. Require owner-scoped Idempotency-Key for mutations, bind it to request digest and retain it 24 hours; conflicts return 409. Reserve quota atomically before dispatch. Regeneration starts a new charged/quota-counted job and needs a fresh authorized photo when the old one has been deleted.

Upload: <=10 MiB JPEG/PNG, <=20 megapixels and <=8192 pixels per side. Check actual magic/decode/dimensions, not filename/MIME alone; reject animated/corrupt/truncated input, decompression bombs and unsupported HEIC unless explicitly safely transcoded. Orient/downsample to <=2048 pixels, remove EXIF/GPS, re-encode and preview the exact sanitized image before upload. Original gallery file remains untouched. Server repeats validation in isolation and binds a verified immutable object version/checksum before queueing to prevent upload-overwrite races.

Short-lived upload tickets expire after five minutes, constrain key/type/checksum/size and do not expose storage credentials. For S3-compatible size enforcement use a signed POST policy, not an unconstrained PUT assumption. Backend copies the validated version into a worker-only private location. Signed URLs are bearer capabilities, must never enter logs and may remain usable until expiry unless the object/policy is revoked.

Workers use leases, transactional compare-and-set state/version updates and bounded delivery retries. Acknowledge after durable state changes; reconcile expired leases/outbox messages. Retry transient GET/storage failures with jitter/Retry-After. Never blindly repeat a timed-out paid generation submission: reconcile the saved provider idempotency key/request ID or stop for investigation. Proposed deadlines: upload 10 minutes, active generation 15 minutes, full job 30 minutes, with provider-specific tuning after measurement.

Process models without shell interpolation or provider-supplied commands; reject path traversal, symlinks, unsafe archives, external texture/network references and unexpected file types. Unprivileged ephemeral workers, no general egress, CPU/RAM/disk/time limits, fresh workspace and patched decoders. Signing credentials belong to a separate trusted publishing service, not the untrusted parser process.

Use structured errors: code, safe message, retryable, request_id. Never return raw provider errors, storage paths, credentials or sensitive URLs. Audit actor/action/job/state/time and consent revision; no image bytes, image fingerprints intended for identification, EXIF, access tokens or facial embeddings in logs/analytics.

Technical references: [FastAPI token validation](https://fastapi.tiangolo.com/tutorial/security/oauth2-jwt/), [Celery task acknowledgement and idempotency](https://docs.celeryq.dev/en/stable/userguide/tasks.html), [S3 presigned access](https://docs.aws.amazon.com/AmazonS3/latest/userguide/using-presigned-url.html), [PostgreSQL row security](https://www.postgresql.org/docs/current/ddl-rowsecurity.html). These technologies do not implement the above controls automatically.

### Creator flow

Keep offline Full body, Face, orbit, zoom, Use avatar and Back. Add Create personalized avatar -> system picker -> sanitized local image -> clear processing/privacy/authorization screen -> explicit Upload and generate. No upload or provider contact occurs from merely opening Creator or selecting a file.

Copy: “Your photo will be processed remotely to create a 3D character. Likeness quality can vary.” Separate required permission to use the subject's likeness from remote-processing consent. Identify the actual provider, retention, deletion and support route. No prechecked authorization.

Use Android's [system photo picker](https://developer.android.com/training/data-storage/shared/photopicker), detecting availability rather than assuming API26 has the API33 native picker. Evaluate a tiny AndroidX Activity bridge for system/backported picker and ACTION_OPEN_DOCUMENT fallback; record its dependency/version before adding it. No broad READ_MEDIA_IMAGES/READ_EXTERNAL_STORAGE permission. Handle URI grants, cancellation, process death, background/resume, bounded reads and EXIF orientation. Local selection does not mean our app uploaded it; cloud-backed system picker availability can still depend on the OS/provider.

UI shows server states and timestamps, not fabricated percentages. Poll with bounded backoff and unscaled time; preserve job ID securely across app restarts. Back cancels local requests; cancelling the server job requires the explicit cancel operation and acknowledgement. Network timeout is not proof of server cancellation.

Ready -> validate/download -> existing 3D preview -> Accept/Regenerate/Delete. Acceptance marks the server record and local selection, then activates only when Ready/Results; it does not auto-start a round. Downloads use authorized tickets and signed manifests; local cache files are private, atomically written, size-capped and excluded from Android backup. Suggested cache ceiling 160 MiB with LRU eviction excluding active assets; deletion releases all owned resources. Offline accepted cached avatars remain usable where policy permits; unready jobs leave generic gameplay available.

## 6 Verification results

This milestone performed source/asset/document inspection and authoritative web research. No Phase 11 generation, backend, runtime-loading or device test has passed because none has been implemented.

Existing Phase 10 evidence was read, not rerun: 21 native offline checks, 23 existing Play Mode checks and 57 project checks passed in that recorded batch; 1,867,582 source/helper/asset assertions passed. Its APK package checks passed; emulator installation stalled and physical phone gameplay remains unverified. These are baseline evidence, not Phase 11 test results.

Audit checks passed: SHA256 comparison of all 282 files under Assets, Packages, ProjectSettings and Tests found zero changes. The proposed OpenAPI JSON parsed, all 37 local schema references resolved, all 12 operation IDs were unique, path parameters and authentication coverage passed structural checks, and all 11 report sections and two local document links were checked. This is not validation against a complete OpenAPI conformance schema. No new dependency was installed for these checks.

## 7 Unverified behavior

Personalized likeness/geometry, provider account access/terms, no-training enforcement, output rig version, real generation pricing/SLA, imported retargeting, runtime bundle binding, Android load/skin/shader behavior, phone memory/performance, native picker, auth/ownership/quotas, cancellation/deletion and privacy operations all await implementation and proof. No end-to-end or production-ready claim.

## 8 Manual Unity acceptance instructions

There are no new Inspector values or Phase 11 controls in this audit. Do not rerun setup tools or rewire the generic definition.

After 11.1 implementation in an isolated project copy:

1. Open GameScene with the existing camera and record the generic avatar baseline. Load the authorized sample through the proposed delivery path, not a manually substituted texture.
2. Verify Avatar.isValid/isHuman, every required exposed bone, no root motion, approved components/materials and exact bundle profile. Inspect neutral front, side and three-quarter views plus wireframe; evaluate likeness with the authorized subject/user without identity-database matching.
3. Test Idle, walk/turn, grounded feet, all four path modes, crouch, tell/dodge, hit reaction and 45-second difficulty progression. Inspect crouched head/body/legs proxies and real scored projectile hits in every state.
4. Pause during movement/dodge/crouch; Resume, Results, Retry and target switching. Check resets and no post-round scoring. Test Reduced motion, audio/haptics and the photo modes/global 40-stamp cap.
5. Repeat preview open/close and avatar replacement 50 times; confirm one preview camera/RenderTexture, no leaked visual clones, no missing assets after release and stable measured memory.
6. Inject wrong platform/version/signature/hash, missing bones, unsupported material and oversized content. Every failure must leave generic/photo gameplay available and clean partial resources.

## 9 Android acceptance instructions

11.1 requires a fresh ARM64 build and physical test device. The Phase 10 APK has no personalized generation or loader controls.

1. Record phone/OS/GPU, APK hash, contract/profile and provider sample revision. Use Android-target bundles; Windows Editor bundle success is not device evidence.
2. Load the real sample from private cache/download, inspect face/body materials and skinning, then perform all gameplay checks above including Back, safe area, background/resume and UI touch filtering.
3. Profile peak/steady native/managed/GPU memory, load time, draw calls, GC, frame times and thermal behavior over 20+ rounds. Proposed gate: incremental budgets from the asset contract and <=33.3-ms 95th-percentile frame time on an agreed minimum device; adjust only with evidence and approval.
4. Later in 11.4 test API26 fallback and modern native picker: cancel, cloud-backed URI, oversized/corrupt/wrong format, rotated image and process death. Packet inspection must show no app upload before consent and no provider secrets in APK/logs.
5. Later in 11.6 use two accounts/guests to attack every job, metadata, accept, cancel, delete and download route. Verify cache isolation after logout, URL expiry, replayed upload tickets, quota races, worker crashes, duplicate task delivery, late provider completion and deletion races.

## 10 Privacy lifecycle, risks and limitations

Proposed policy, pending legal/provider/owner approval:

- Personalization V1 limited to adult users and adult subjects until a reviewed age/guardian-consent flow exists. This does not prove age from a checkbox and must not be presented as a child-safety guarantee. Didimo currently says minors' photos are rejected; guardian permission does not override provider restrictions.
- Source photo stays local until explicit confirmation. No face recognition, identity matching, demographic profiling, public gallery or secondary training. Treat the generated likeness itself as personal data.
- Private transport/storage with least-privilege encryption keys. Short-lived access token target 15 minutes, tickets five minutes. Guest/account refresh revocation and resource ownership on every endpoint.
- Delete uploaded original and sanitized source promptly after success, cancellation or failure; proposed absolute source TTL 24 hours, shorter upload abandonment TTL 10 minutes. Provider deletion must be separately requested, retried and evidenced, not assumed from our own object deletion.
- Proposed unaccepted avatar TTL 24 hours; accepted avatars retained until deletion, with a user-visible policy for inactive accounts. Temporary worker storage wiped after each job. Exclude sensitive caches from backups.
- DELETE immediately tombstones metadata, blocks new downloads/acceptance and invalidates local selection when connected. Physical storage/provider deletion is asynchronous and tracked with retry/dead-letter alerts. Delete object versions and derivatives, not only a delete marker. Acknowledge request separately from confirmed provider erasure.
- Proposed operational cleanup objective 24 hours; backup purge ceiling 30 days only if backup design supports it. Immutable backup expiry and deletion-ledger replay on restore must be designed. Existing signed URL access may last until object revocation/expiry; a previously downloaded offline copy cannot be remotely guaranteed erased.
- Retain minimal, access-controlled consent/audit/deletion metadata with an agreed retention schedule. Publish an abuse-report route and removal process; require bounded report text, no image attachments initially, restricted reviewer access and appeal/case handling.

Intended countries and audience are unspecified. Before launch, scope India DPDP Act/Rules and phased commencement if serving India; EU GDPR/UK GDPR lawful basis, notices, processor agreements, transfers, rights and DPIA applicability if serving those markets; US COPPA if applicable and jurisdiction-specific likeness/biometric rules. A photograph is not automatically special-category biometric processing under every law; purpose and actual processing matter. No legal compliance claim is made. Sources: [MeitY rules](https://www.meity.gov.in/documents/act-and-policies/digital-personal-data-protection-rules-2025-gDOxUjMtQWa?pageTitle=Digital-Personal-Data-Protection-Rules-2025), [GDPR](https://eur-lex.europa.eu/eli/reg/2016/679/), [FTC COPPA guidance](https://www.ftc.gov/business-guidance/resources/complying-coppa-frequently-asked-questions).

Main operational risks are provider minimum spend, paid retry duplication, privacy-contract mismatch, likeness disappointment, hair/skin rendering, worker licensing/throughput, malicious image/model parsers, signature-key management, guest account loss and device memory. Total cost = subscription + per-generation/failed-attempt charges + processing/Unity worker + storage/egress + auth/queue/database + abuse support. No total monthly estimate is defensible until volume, markets, retention, device and provider contract are agreed.

## 11 Milestones and approval requirements

| Milestone | Dependency and acceptance gate |
| --- | --- |
| 11.0 | This audit and proposed contract only. Stop for user approval; no production implementation. |
| 11.1 | Approved terms/budget/access and authorized adult photo. Produce one recognizable real 3D sample, standardized rig, every listed animation/hit/scoring behavior and Android load. Record visual assessment; reject generic/mock substitution. If prerequisites unavailable, report dependency and stop. |
| 11.2 | 11.1 passes. Implement secure runtime loader/library/binding; malformed asset rejection, repeated loads, resource cleanup, generic/photo fallback and device profile pass. |
| 11.3 | 11.1 delivery choice proven. Implement local backend/mock with automated ownership/auth/idempotency/quota/cancel/delete/worker-recovery tests. Mock must be labeled. No infrastructure deployment. |
| 11.4 | 11.2/11.3 pass. Native picker, local preview/consent, authenticated upload and real job states; preserve offline Creator. Test Android fallback and no pre-consent transmission. |
| 11.5 | Real adapter terms/output verified. End-to-end authorized generation, preview, accept/regenerate/delete and gameplay on Android. |
| 11.6 | Security/privacy/failure/device/long-session tests pass; provider deletion evidence and owner visual/device/legal/release signoff. Production readiness cannot precede this. |

The prompt explicitly requires: **“Start with Milestone 11.0 only”** and **“Wait for my approval before beginning implementation.”** Next decision is approval of this proposed architecture and the 11.1 proof-of-concept scope. Approval does not itself purchase service access, upload a photo or authorize infrastructure deployment.

