# Phase 10.1 crouch and grounding handoff

Implemented 21 November 2026 after architecture approval. The avatar now lowers its hips, bends its knees and compensates its ankles during the existing tell/dodge sequence, then recovers smoothly. The three existing scoring proxies follow its pose. This milestone changes local avatar animation and collision alignment; Phase 10.2 movement, arena redesign and personalized-avatar services remain later work.

## A Current findings

The old procedural clip generator matched `LowerLeg Stretch`, while Unity's binding is `Lower Leg Stretch`. Its extracted knee curves remained near full extension, and the tell/dodge/hit body-height data allowed the rendered soles to sink below the floor. Changing that binding alone did not produce a valid grounded animation.

Tests of a Humanoid pose-conversion bake on this imported rig did not retain the solved leg pose. Those candidate assets stayed in the disposable copy. The implemented solution uses the existing valid Humanoid idle animation as the pose base and applies coordinated leg transforms after Animator evaluation. Actual Play Mode side-view rendering was inspected; the character visibly bends its knees with shoes above the floor.

## B Implemented behavior

- Tell/dodge request a crouch. A smooth weight lowers the hips up to **0.22 m**, shifts them slightly backward, solves both knees toward the facing direction, and preserves the evaluated ankle positions and foot rotations.
- Recovery blends back over approximately **0.2 seconds**. Previous procedural offsets are restored before the next Animator evaluation, preventing cumulative sinking. Retry restores the standing pose.
- The target's kinematic Rigidbody root stays at its normal height. The floor, camera, model scale and projectile physics are unchanged.
- The existing head sphere and torso/legs capsules follow cached target-local bone positions. Collider updates run before physics; no per-bone Rigidbody system was added. Render-root interpolation is removed from the cached coordinates by converting into the existing target's local space.
- Pause freezes animation and proxies. Results retain the current pose until reset. Reduced motion retains grounded lower-body movement, suppresses the procedural arm guard and uses the calm idle base for hit reactions. Particle reduction remains in place.
- Head/body/leg score markers, the first-hit guard, combos, audio/haptics, photo modes and splatter clipping/attachment/40-mark cap remain in the existing systems.

## C Files changed

| File | Change and purpose |
| --- | --- |
| `Assets/Scripts/AvatarTarget.cs` | Coordinated two-leg pose, reversible per-frame offsets, crouch blend/reset, cached pose-following hitboxes and reduced-motion state handling. Reuses the existing component and physics root. |
| `Assets/Editor/AvatarCrouchTools.cs` plus `.meta` | New **Tools > Splat > Fix bundled crouch animation** action. Refines the owned prepared assets without rebuilding the avatar, preserving existing GUIDs and licensed source files. Wires explicit leg and collider references. |
| `Assets/Editor/AvatarSetupTools.cs` | Corrects the muscle-name match, permits the owned Prepared path, and finishes future preparation/refinement with the grounded setup. |
| `Assets/_Project/Avatars/Prepared/GenericAvatar 1/AvatarTarget.prefab` | Adds the explicit leg/collider references and default crouch tuning. Root remains inactive, kinematic, gravity-free and interpolated. |
| `Assets/_Project/Avatars/Prepared/GenericAvatar 1/Avatar.controller` | Uses a dedicated recovery base; symmetric crouch phases do not mirror the Humanoid animation. Existing state names and integer values remain. |
| `Assets/_Project/Avatars/Prepared/Dodge 1.anim`, `Telegraph 1.anim`, `HitReact 1.anim` | Replace the defective extracted pose with a valid idle-derived Humanoid base. Runtime skeletal posing supplies crouch/guard/reaction; these are not newly purchased or motion-captured animations. |
| `Assets/_Project/Avatars/Prepared/SplatCrouchRecovery.anim` plus `.meta` | New owned idle-derived recovery base used by the existing Recover state. |
| `Assets/_Project/Avatars/GenericAvatarDefinition.asset` | Updates animation provenance accurately; keeps the same prefab reference, MIT source revision and rights flag. |
| `Assets/Editor/AvatarCrouchChecks.cs` plus `.meta` | Native sampled mesh/floor, ankle drift, knee/hip, repeated-frame and collider-alignment regression; front/side/gameplay still capture. Automated execution is restricted to the disposable project. |
| `Assets/Editor/SplatPlayModeSmoke.cs` | Adds a real hit on the moving crouched head, pause/proxy freeze, retry/standing reset, and live gameplay/side captures. |
| `Assets/Editor/SplatProjectTools.cs` | Adds native validation of the explicit foot/collider references. |
| `Tests/GameplayChecks.cs` | Verifies the new serialized leg and proxy references resolve to actual local prefab objects; keeps all existing regressions. |
| `Docs/DEVELOPMENT_PROGRESS.md`, this handoff | Records current results and exact verification steps separately from historical reports. |

No production scene, camera, room geometry, tomato script/prefab, package, project setting, source FBX/texture or license notice was changed. In particular, `TomatoSplatterEffect.cs` was not edited. No Git changes were staged, reset, stashed or committed. A scoped before-copy is under `Builds/Phase10_1/Before`.

## D Architecture decisions

This remains a small extension to AvatarTarget's existing procedural pose approach. Two analytic leg solves operate only while the crouch blend is nonzero, with cached references and reusable arrays; no runtime mesh baking or HumanPose conversion runs in gameplay. Arrays are allocated once when posing initializes. This is a bounded implementation, not a measured Android performance result.

The accepted architecture initially preferred baking the leg pose. Native experiments showed that the imported rig did not preserve those authored knee values through the conversion path. Direct skeletal posing produced the validated planted-foot result and avoids changing the rig or adding a dependency. An authored animation can replace it later if visual review warrants that work.

The crouch uses the existing TelegraphDodge/Dodge/Recover states. No new independent dodge scheduler or crouch-button mechanic was added. Avatar hitboxes remain three lightweight approximations rather than exact skinned-mesh collisions; they now track the pose instead of remaining at standing height. Cached animation data can lag the render pose by a frame before the next physics step, so device/rapid-motion assessment remains part of QA.

## E Risks and limits

Local feet follow the target during a horizontal dodge; this does not implement a production-quality sidestep gait or world-space planted-foot locomotion. Walking/run/turn quality and depth movement remain Phase 10.2 work. User approval of animation feel remains necessary even though contact and physics tests pass. Inspect both directions and Reduced motion in the normal gameplay camera.

No Android phone was used and no new APK was built for this milestone. The APK in `Builds/Android` is still the Phase 9 artifact. Runtime Android-branch compilation is not installation, device rendering, FPS, GC or thermal evidence.

## F Implementation status

The validated runtime source and prepared assets are applied to the real project. Five existing prepared assets were copied by their original GUIDs from the disposable native copy; the new recovery clip has its own metadata. Source clips/model and MIT notices remain intact. No provider service, photo picker, upload, backend deployment or purchase was added.

## G Verification

| Test | Actual result |
| --- | --- |
| Runtime compilation for Editor and Android; Editor tools | Passed with the installed Unity toolchain |
| Source/helper/asset regression | **1,132,339 assertions passed**, including new prepared-reference checks |
| Native static animation acceptance | **305 poses passed** across idle, tell, dodge, recovery and hit bases; lowest mesh point **+0.015709 m** above the floor |
| Grounded pose measurements | Maximum ankle drift **0.006600 m**, knee flexion **75.93°**, hips lower **0.21995 m** |
| Accumulation test | **120 repeated procedural frames** retain the same hip position |
| Native project validation | **57 passed, zero test errors** |
| Isolated Unity Play Mode smoke | **23 passed, zero test errors**, including real standing head/body/leg scoring, a real moving crouched-head hit, pause, retry, photo fallback, global splatter cap and cleanup |
| Visual review | Twelve front/side/gameplay stills plus real Play Mode gameplay and side captures were generated; the crouched side views were inspected for knee articulation and shoes/floor separation |

Still previews use CPU-baked posed geometry because manual Editor Camera.Render calls alone can retain stale GPU skinning data. **The live Play Mode captures render the actual skinned avatar** and independently show the pose. Still previews are not a motion-quality approval.

Evidence: `Builds/Phase10_1/CrouchChecks.json`, `NativePreview.json`, `NativePlayModeSmoke.json`, `Checks.json`, `CopiedAssets.json` and `Captures/`. The final native run is `FinalRegression.log`; native Play Mode report timestamp is `2026-11-21T16:58:56.1791768Z`. Earlier `Bake*.log` and `AnimationSamples.json` files in the directory describe rejected conversion experiments, not accepted results.

The isolated Editor still emits a UnityEditor.Search.SearchDatabase startup indexing exception. It is separate from the passing gameplay tests; the run is not reported as an entirely error-free Console. No gameplay-script exception was identified in the final run. The user's live Editor was not driven into Play Mode, saved or closed for these tests.

## H Exact Unity testing steps

1. Exit Play Mode. Choose **Assets > Refresh**, wait for compilation/import, and open **Assets > _Project > Scenes > GameScene**. Do not run Prepare bundled generic avatar; the prepared changes are already installed.
2. Press Play. Dismiss Help if shown. Click the **Target** button above Start until it says **Target: Avatar**, then click Start.
3. Watch the first dodge warning, normally within about 4–7 seconds. The body should bend through the knees and lower into a small crouch, then stand back up after the sidestep. Shoes should stay above the floor instead of disappearing into it. Observe both travel directions.
4. For a close inspection, select runtime **AvatarTarget** in Hierarchy. At a dodge, use the **Unity toolbar Pause** button and inspect the feet from the side in Scene view. Use Step to inspect a few frames. This toolbar pause is only for inspection; use the in-game Pause button for the lifecycle test below.
5. Enable Scene Gizmos and expand AvatarTarget's HeadHitbox, BodyHitbox and LegsHitbox. They should lower with the character. Resume and throw at head, torso and legs; each tomato should score once. The proxies are approximate and will not trace individual limbs or fingers.
6. Use the **in-game Pause** during a warning/crouch. Wait several seconds; character, proxies and timer should remain frozen. Resume and check smooth continuation.
7. Finish a full 45-second round and Retry. The avatar should reset standing at its usual start position with score/time/effects reset. Repeat a few rounds; the character must not gradually sink lower.
8. Enable **Reduced motion** through Pause. Crouching should stay grounded, with calmer arms/hit response and reduced particles. Confirm hits and scoring still work.
9. From Results switch back to Moving photo, then Static photo. Test the photo center/edges/frame and walls/floor. Photo marks remain attached/clipped; room marks stay stationary; the global persistent-mark cap is 40. Check audio, settings, UI input blocking and Console.
10. Leave Play Mode and choose **Tools > Splat > Validate saved project**. The prepared avatar's new pose references should validate. Phone testing requires a fresh development build from these sources; do not use the old APK as evidence of this fix.

**Inspector values, already configured:** open `Assets/_Project/Avatars/Prepared/GenericAvatar 1/AvatarTarget.prefab`, select its root, and find Avatar Target > **Grounded Crouch**. **Crouch Depth = 0.22**, **Crouch Blend Seconds = 0.2**. Keep the prefab root inactive, Rigidbody kinematic/use gravity off/interpolate and Animator root motion off. Leg/collider references are wired automatically and hidden in the normal Inspector. Runtime avatar Y remains 1.23; floor top Y=0; photo (0,1.7,7); gameplay camera (0,1.7,2), FOV 65. No manual height adjustment is needed.

## I Next milestone

Milestone 10.1 is implemented and automatically verified to the scope above. Confirm the crouch looks and feels right in your Play Mode session before proceeding to **10.2: bounded X/Z roaming, depth changes and curved movement**. Personalized-avatar provider selection, authorized sample generation and backend work retain their later proof/approval gates.
