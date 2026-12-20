# Regression checklist

Use the accepted Phase 3.5 evidence and record a fresh result for each candidate. An unchecked item is pending. Record the commit, dirty inputs, toolchain, platform, device/browser version and exact first failing step with each run.

## Editor gate

- [ ] Use the offline fixture sandbox in [Testing](TESTING.md). Save both NUnit XML files outside the repository.
- [ ] Compare the original 28 Edit Mode and 3 Play Mode cases individually. All 31 must pass.
- [ ] Match the other 34 cases by fixture, name and parameters. Compare each failure against [Known issues](KNOWN_ISSUES.md). Review unexpected passes and new failures.
- [ ] Record the source branch, package lock, active target, open scene, dirty flags, tracked diff and SHA-256 file inventory before and after builds.

## Android device pass

- [ ] Build to a new local path. Inspect the final APK's application ID, version code, SDK levels, merged manifest, permissions, cleartext policy and debug signature. Preserve the installed Play release and its data.
- [ ] Use a dedicated test device/profile with an empty save namespace and a verified offline provider. Do not install over a player's copy or launch production ad initialization. Record API level, RAM and GPU.
- [ ] Start from MainMenu, traverse EnterScene and Levels 1–3, then Credit. Check HUD scale, rotation policy and touch input. Test jump after walking off a ledge, double jump, combo, damage, death and checkpoint respawn.
- [ ] Buy a spear with 60 coins. Record the charge for one tap. Exercise a missing ad configuration, unavailable slot, confirmed/failed reward, duplicate and late callbacks with offline controls.
- [ ] Background and resume during play and pause. Verify sound, elapsed game time and inventory. Record observed behavior independently of the Editor fixtures.

## Browser and portal pass

- [ ] Serve the Web build on loopback with the correct MIME and Content-Encoding. Use a fresh browser profile, isolated storage and a block on external network access for baseline testing.
- [ ] Capture console, page errors, failed requests and first interactive frame. Verify MainMenu accepts input, start a level, check keyboard/mouse, touch, resize, focus, audio and pause. Try reload in the isolated profile.
- [ ] Repeat in Chrome, Edge, Firefox, Opera and Safari across desktop and mobile as available. Record missing device/browser combinations. Measure cold network transfer, first playable frame, startup peak memory and steady gameplay FPS separately.
- [ ] After Bridge integration, use a test host/provider to check readiness, language, device type, storage on refresh, loss of visibility and opt-in rewards. Test cancellation, error, late delivery and natural interstitial breaks before a release decision.

## Phase 4.4 ad recovery

- [ ] In the offline sandbox, compare the A3 load count before and after a presentation failure. Require exactly one replacement, including when a duplicate failure or a synchronous throw follows.
- [ ] Exercise the five retry delays with virtual time, success resetting the budget, invalid IDs, disposal and stale callbacks. Run the real delay against the offline SDK with gameplay time paused.
- [ ] Withhold terminal events. Try another placement, destroy the shop and recreate its provider. Verify a late genuine close releases the native gate and a timeout or focus change cannot open a second ad.
- [ ] During Phase 4.9 device testing, verify the optional label and the five-second fallback in both shops, screen safe areas, portrait/landscape as supported and app background/resume. Use only approved test inventory. Record observed mediation order, missing callbacks and actual native handle disposal separately.
- [ ] Confirm WebGL and the Editor still select the null provider and continue ordinary purchases during ad outages.

## Phase 4.5 combat checks

- [ ] Run the two-collider sword/spear and bat overlap/trigger cases together with the single-collider controls.
- [ ] Check multiple sibling receivers, untagged child colliders, cancellation, repeated attack events and separate combo steps.
- [ ] Confirm one projectile stops on its first eligible contact and two projectiles can damage independently.
- [ ] In a player build, exercise weapon switching mid-swing, animated combos, both throwable prefabs, player contact damage and death effects. Record actual prefab overrides and device timing.

## Phase 4.6 death checks

- [ ] At a nonzero checkpoint, take a lethal hit elsewhere. Check stored HP, immediate return of control and one delayed particle effect at the hit.
- [ ] Repeat a death, interrupt sword/spear attacks and bow wind-up, then move and attack again. Confirm already released projectiles continue.
- [ ] On device, die while climbing, dashing and in each weapon animation. Check input responsiveness, physics, active animator and particle visibility at normal and paused game speed.
- [ ] Verify a missing effect leaves respawn usable, and that reward/shop ownership and the known origin-checkpoint case retain their documented behavior.

## Phase 4.7 checkpoint checks

- [ ] With no activation, verify that initial placement and death use the level start and startHP even when raw checkpoint fields are nonzero.
- [ ] Activate an origin checkpoint and a second checkpoint. After multiple deaths verify the latest position and half-health, including one-HP activation.
- [ ] Replace the player in the same level, reload the level, then enter another level. Check the appropriate checkpoint or start in each case.
- [ ] On device, cross the actual checkpoint triggers in Levels 1–3, especially the resized Level3 triggers. Check the lantern sprites, HP, position, and effect at the lethal hit. Keep the earlier combat and respawn controls.

## Phase 4.8 jump checks

- [ ] On Android touch and in the browser, jump once, click rapidly for the second jump, hold, and attempt a third jump. Repeat at low and high frame rates.
- [ ] Walk off a ledge without jumping, then use both jumps. Land on flat ground, slopes, tile seams and platform edges. Check low ceilings and moving platforms where present. Verify wall and ceiling contact cannot grant an extra impulse.
- [ ] In Levels 1–3, repeat after dash, on a ladder, during an attack or aim, after knockback, and after checkpoint respawn. Verify animations, controls, gravity and cooldowns.
- [ ] Compare touch, mouse and keyboard Submit with focus on the jump button. Record focus and binding when reporting a keyboard issue.

## Phase 4.9 release checks still requiring hardware

- [ ] Use a dedicated test device and a separately identified debug APK. Record API level, GPU, display, thermal state, build hash and profiler settings.
- [ ] Traverse the shipped level transitions. Exercise touch, quick and held jumps, slopes and seams, ladders, dash, all weapon appearances and aim recovery. Check checkpoint visuals, lethal effects and persistent projectiles.
- [ ] Verify physical mobile browser focus, rotation, audio resumption and input after backgrounding. Record startup bytes/time plus frame-time percentiles on the target hardware.
- [ ] With explicit test-placement authorization, exercise all four rewarded placements, close/earn ordering, failure, delayed or missing terminal callbacks, native disposal, mediation and background/resume. Keep commercial traffic disabled.

## Phase 5.1 input and prefab checks

- [x] Compare NUnit case names and parameters against the Phase 4.9 XML. Require all 149 prior cases and the 18 new Play Mode cases to pass.
- [x] Verify opposing keys, key release, stick priority, held Space, two jump impulses, rejection of a third press, ladder eligibility, dash cooldown, pause, disable and respawn in the offline project.
- [x] Select the real jump button, press Space and count its clicks separately from the jump count. Exercise J, K, UI pointer rejection, a world shot, a purchase and Escape in the isolated scenes.
- [x] Exercise the Level3 bow with the shipped arrow. Check one charge per release, two separate Physics2D hits for 8 each, manual duplicate suppression, impact cleanup and a miss.
- [ ] On a physical Android test device, combine joystick drag, finger release, jump, dash, ladder, melee, ranged shots and UI taps. Repeat with a paired keyboard or hybrid touchscreen.
- [ ] Check hardware layouts, key repeat, Enter vs Space with a selected control, pointer aim and natural level transitions. Hold a direction during tab switches, backgrounding, a lethal hit and respawn. Verify fresh input and sound on return.
- [ ] Retest clipping, small viewports, mobile button visibility and the spear exchange graphic under the separately approved Phase 5.2 scope.

## Phase 5.2 responsive WebGL checks

- [ ] In a disposable WebGL build, verify the generated index includes the custom layout, correct Brotli headers and a single Unity loader. Check 978 by 546 and 752 by 521 first. Compare the whole canvas rectangle with the viewport and the document scroll extent.
- [ ] Run menu, HUD, pause and smith at desktop, phone and tablet sizes for DPR 1, 2 and 3. Keep the 8:5 view and buffer cap. Inspect corners, legibility, small touch targets, rotation, browser bars and cutouts separately.
- [ ] Use Touch to switch presentation with a direction held and again while a modal is open. Verify the stick is released, no shot or extra jump occurs, controls do not cover the panel and closing it restores the chosen mode. Preserve shot-mode restrictions.
- [ ] Open the smith with E and with a tap. Check the center offer reads one spear for ten coins and applies once from inventories of one and two spears. Check a normal purchase and the unavailable notice without an ad provider.
- [ ] Hold a direction across resize, fullscreen and a hidden tab. Use a visible aim control for the UI click and check ammunition before and after one world click. Repeat the exact Editor focus assertion and keep every failed attempt.
- [ ] Test both fullscreen permission policies in a local iframe. Confirm that game keys do not scroll the host. Repeat on a physical phone, hybrid input device and a real approved host before release.

## Phase 5.3 Bridge core

- [ ] Verify the pinned runtime archive, Unity and package versions, WebGL-only interop, template selection and the two pre-existing settings diffs.
- [ ] Validate the root config against the stable schema. Verify one SDK script and one Unity instance, including across a trip back to MainMenu.
- [ ] Check missing SDK, rejected init, timeout, duplicate completion and message rejection. No failed path may signal readiness.
- [ ] Record visibility, rendered StartGame hit target, loader removal and a single GameReady call in fresh browser profiles. Keep SDK mock and portal results separate.
- [ ] Repeat the 176 NUnit cases, separate JS suite, real arrow, focus, responsive matrix, iframe, keyboard, touch, shop and unavailable-ad checks. Preserve every failed run.
- [ ] Recheck host pause/audio, real device ergonomics, iframe permissions and live portal policy in separately authorized work.

## Phase 5.4 host lifecycle

- [ ] Check the initial JS pause and audio getters and both typed event names against the current stable CDN. Test early mute, duplicate callbacks, invalid input, boot races and cleanup.
- [ ] Combine menu, host, hidden and simulated presentation holds. Restore the actual time scale and pre-existing listener state. Verify no new instance, init or GameReady on resume.
- [ ] Withhold movement, attack, aim, dash and joystick commands while held. Require fresh input. Check enemy damage, active arrows, attack recovery, dash, death and a new level.
- [ ] Check startup and scene music, independent user mute, background audio, autoplay restrictions and host mute before the first sound.
- [ ] Repeat the Level2 smith case at two frame loads. Record input, velocity, contacts and physics steps. Keep the exact-zero assertion.
- [ ] Record resize, observer, scheduled frame, applied canvas and pointer mapping on the 1024 by 768 to 978 by 546 DPR 2 transition with pause open. Keep the original failure.
- [ ] Repeat on a real portal and physical devices after privacy review and permission. Local events alone cannot close these checks.
- [ ] Retain the final matrix failure at DPR 3, pause at 800 by 600. Record both the first sample after 960 by 600 and the next completed fit. Check the 1600 by 1000 buffer independently of CSS bounds.

## Phase 5.5 release checklist

- [ ] Verify approved host placement mappings and inventory in an authorized test environment. Keep third-party ad networks out of WebGL.
- [ ] Confirm the four labels, voluntary activation, decline and normal purchases without inventory or network. Verify the HP cap and no request at full health.
- [ ] Capture loading, opened, rewarded, closed and failure ordering. Reject repeats and test late rewards across a scene change.
- [ ] Hide the tab, pause the host, open the user menu and mute independently. A reward or timeout alone must never resume the game.
- [ ] Simulate loss of terminal delivery. Check the recovery message, no second presentation and the actual closing path.
- [ ] Verify audio with a real gesture and physical output in Opera GX, Chrome and Edge. Check a scene change while muted.
- [ ] Recheck the focus failure under load and DPR 3 buffer timing. Keep the original failed observations.
- [ ] Review telemetry, guest identity, consent, test inventory and platform requirements before release.
