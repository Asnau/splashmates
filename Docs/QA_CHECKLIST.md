# SplashMates verification checklist

> **Current offline batch:** [PHASE10_OFFLINE_HANDOFF.md](PHASE10_OFFLINE_HANDOFF.md) covers 3D avatar movement, arcade artwork, creator preview, final development APK and the current test limits. Earlier artifact/test records below are historical.


For the new dynamic movement and avatar modes, start with the exact steps in [PHASE9_REMAINDER_HANDOFF.md](PHASE9_REMAINDER_HANDOFF.md), then complete the device checks here. Count persistent splatters across both SplatterContainer and PhotoStand/AttachedSplatters; the shared cap is 40 total. Avatar impact particles are a separate transient pool capped at 32. Include at least 20 device rounds and background/resume during tells/dodges, and approve avatar materials/poses/hitbox alignment visually.

Record phone/model, Android version, APK version, date, tester, and pass/fail evidence. Unchecked items are unverified.

## Editor smoke test for this batch

1. Open GameScene in Unity 6000.6.8f1; clear Console, enter Play Mode, dismiss instructions, and Start.
2. Throw single tomatoes at the photo center, each edge/corner, frame bars, walls, floor, and ceiling. Check the accepted appearance, correct surface orientation, and clipping on the photo/frame. Photo hits alone should score.
3. Throw more than 40 times. Expand SplatterContainer: after destruction is processed, no more than 40 splatter children should remain. Check that only four shared pattern materials are used.
4. Pause. Drag Volume from 0 to 100%; try Sound off/on and verify it respects the slider. Enable Reduced motion, resume and hit the photo: splatters and scoring remain, but the photo/HUD should not pulse and score labels should not rise.
5. Stop/start Play Mode. Sound, Vibration, Volume and Reduced motion should persist. Open Help to view instructions again.
6. Use Escape during play to pause, again to resume. At Ready/Results, use Escape to open Exit, then Cancel. Clicking Exit in the Editor should only log the request.
7. Check 16:9 and wide/narrow landscape Game-view sizes. Start, Help, pause, settings, volume handle and Retry must remain reachable. Clicking any UI control must not fire a tomato.
8. Finish the 45-second round and Retry several times. Timer, score, combo and old splatters reset; no shots score after the deadline. Check Console for errors.

## Android device checks

- [ ] Install the development APK on a trusted test phone; launch into GameScene. Confirm landscape framing and safe-area handling around cutouts/system gestures.
- [ ] Tap different photo locations: each fresh tap gives one aimed throw (subject to the 0.15-second cooldown). Holding/dragging does not auto-fire. Add/remove a second finger while the first is held: no additional throw. Release all fingers before the next gesture.
- [ ] Start a touch on UI, drag it into the room and release: no throw. Press all menu controls; no background tomato should launch. Check volume dragging and safe-area edges.
- [ ] Repeat photo/frame corner and wall/floor/ceiling impacts; inspect clipping and material visibility in the player build.
- [ ] Listen to throw/impact/photo SFX, test volume zero/intermediate/full and Sound off/on, and check for clipping or excessive latency. Enable Vibration and check one restrained supported hit response; disable it and verify silence from the motor.
- [ ] Enable Reduced motion and confirm the photo/HUD pulse and rising score movement stop. Check text contrast and readability on the actual screen.
- [ ] Press Android Back while Playing (pause), Paused (resume), Help (close), Ready/Results (exit confirmation); Cancel stays in the game and Exit quits.
- [ ] Background the app with an airborne tomato and active timer. Return: round stays paused, no catch-up scoring/timer jump, and a held/resumed contact does not fire. Resume explicitly.
- [ ] Kill/relaunch and check preference persistence. Turn the phone: the configured landscape orientation/framing stays usable.
- [ ] Complete at least 10 rounds/retries and a 15-minute rapid-throw session. Verify the cap, expired missed projectiles, resets, and lack of recurring exceptions. Inspect device logs.
- [ ] Reload GameScene through the Editor/test build workflow and exercise container deletion/recreation in Editor. Check for surviving generated materials, meshes, textures, duplicate event systems, or stale references.

## Performance evidence to collect

1. Connect the phone by USB with developer debugging enabled. In Unity use **Window > Analysis > Profiler**, select the Android player in the target dropdown, and record a development-build session (do not enable Deep Profiling for the baseline).
2. Capture startup, first throw, rapid throws at the 40-splatter cap, missed projectiles, pause/resume and repeated retries. Inspect CPU frame time, GC Alloc, rendering batches/draw calls, physics cost, and memory. Use the `Splat.GeneratePattern` sample to locate startup pattern work.
3. Compare settled memory after equivalent rounds rather than temporary peaks. Record texture/material/mesh counts before and after scene unload and cleanup. Use the Frame Debugger/appropriate device graphics tools separately to investigate suspected overdraw.
4. Choose an FPS target and memory budget for the actual minimum device. Record median and worst frame times and any stalls before proposing quality, pooling, resolution, lighting or physics changes. Editor generation timings are not device FPS evidence.

## Production gate (owner review)

- [ ] Review `com.asnaugames.splashmates`, title, version/build number, ARM64/minimum API, installed target SDK, and orientation against intended distribution requirements.
- [ ] Review final merged Android permissions, including VIBRATE; investigate permissions/dependencies contributed by installed packages.
- [ ] Supply final icon/store artwork, review rights for the personal photo and all audio/assets/packages, and approve privacy/store disclosures where applicable.
- [ ] Supply and securely manage production signing outside source control. Do not publish the debug-signed development APK.
- [ ] Resolve critical QA failures, sign off device results, then explicitly approve and verify a production build. No store-ready claim is made before these steps.
