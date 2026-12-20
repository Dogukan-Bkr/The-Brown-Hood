# Known issues and observed behavior

Phase 3.5 used an offline Editor sandbox. Its final NUnit XML recorded 15 failed expectations across the parameterized cases. The 19 entries below include passing controls, static findings and unanswered questions. A passing characterization of a defect does not close it. P1 affects core input, transactions or progression. P2 needs a narrower case, integration evidence or a product decision. Phase numbers are proposed work, subject to approval.

| ID / priority | Evidence and affected class | Reproduction and observation | Minimum action | Phase / status |
| --- | --- | --- | --- | --- |
| A1 / P1 | RewardRiskTests, ShopWorksWithoutAdvertising. UIController.Start / AssignButtonListeners | Start with missing config or synchronous initialization exception. Click a runtime-bound shop button. Balance stays 60, expected 30. A persistent listener still works. | Bind ordinary buttons once before initializing ads. | 4.1 / fixed and verified in offline Play Mode |
| A2 / P1 | InspectorAndRuntimeBindingChargeOncePerClick. UIController.BuySpear and Canvas.prefab | Add the same persistent and runtime listener as the Canvas configuration. One click spends 60 instead of 30. | Give each button one binding owner. | 4.1 / fixed and verified in offline Play Mode |
| A3 / P1 | SdkShowExceptionIsContained and PresentationFailureRequestsReplacementLikeClose. UIController.ShowRewardedAd / LoadRewardedAd | Inject a show exception, then separately a presentation failure. The exception escapes. Failure gives no coin but makes no replacement request (4 loads, expected 5). | Contain errors, release the slot and retry with a bound. | 4 / reproduced, open |
| R1 / P1 | DuplicateApplicationCallbackGrantsOnce. UIController.GetCoinByAd | Deliver the same earned callback twice. Balance 60 → 110, expected 85. Delivery is fault-injected. | Consume one reward per presentation ID. | 4 / reproduced, open |
| R2 / P2 | RepeatedClicksOnConsumedAdGrantOnce. UIController and RewardedAd | Click twice on the same Android-style double. One show and a final balance of 85. | Keep as a control for each adapter. | 4–5 / duplicate not reproduced by clicks alone |
| R3 / P1 | LateCallbackDoesNotMutateNextLevelBalance. UIController / GameManager | Open an ad, unload the synthetic UI scene, assign Level2 inventory and deliver the old callback. The new balance rises from 30 to 55. | Capture the intended wallet/session and settle once independently of the old UI. | 4 / reproduced, open |
| R4 / P2 | ConfirmationGrantsExactlyOneReward and UnconfirmedAdGrantsNothing. UIController | Earned adds 25. Close, error or unavailable alone adds zero. A valid earned event after close still pays. | Retain separate earned, closed and failed events. | 4–5 / behavior confirmed, guard |
| C1 / P1 | OneSwingDamagesOneEnemyOnce. SwordController and SpearController | Give one 100-HP spider two colliders. One 20-damage overlap leaves 60 HP. One collider leaves 80. | Deduplicate damage recipients per swing, independently for each combo step. | 4 / reproduced, open |
| C2 / P2 | BatOverlapAndTriggerForOneSwingShouldNotStack. SwordController / BatController. Similar trigger code in BeeController and BoxController | A real overlap followed by a synthetic SwordDamageBox trigger reduces HP 100 → 80 → 60. Frequency in shipped scenes is unknown. | Verify the actual animation and collider configuration. Choose one damage owner or share an attack ID. | 4 / reproduced for dual-channel setup |
| C3 / P2 | SwordSecondComboStepIsASeparateSwing and projectile controls. SwordController, ArrowController, ThrowSpearController | A second armed swing deals separate damage. Repeated projectile callbacks deal 8 total for an arrow or 5 for a spear. | Keep per-projectile and per-swing guards separate. | 4 / behavior confirmed, guard |
| D1 / P1 | DeadFlagDoesNotGateMovementOrArmedAttack and respawn expectation. PlayerHealthController.Die / PlayerMovementController.PlayerDead | Take lethal damage after recording 8 HP. Respawn at 4 HP with isDead still true. Explicit movement and attack still produce velocity and damage. | Define one death-to-respawn transition and input window. Restore the flag on respawn. | 4 / reproduced, open |
| D2 / P2 | TwoLethalHitsRespawnImmediatelyAtStoredHalfHealth. CheckPointController / PlayerHealthController | At (3,4), record 8 HP and take two lethal hits. Each respawn restores 4 HP immediately. Another fixture records 75 → 37. | Preserve the half-health contract. Decide whether a protection window is needed. | 4 / behavior confirmed, product decision |
| D3 / P2 | CheckpointAtOriginIsRestored. CheckPointController / PlayerHealthController.Die | Start at (1,0), activate (0,0), then die. Respawn chooses (1,0). | Store an explicit checkpoint-valid flag. | 4 / reproduced, open |
| D4 / P2 | DeathEffectAppearsAtLethalHitPosition. PlayerMovementController.CreateDeathEffect / PlayerHealthController.Die | Die at (3,0), respawn at (0,4). The delayed effect appears at (0,4). | Capture the hit position before starting the coroutine. | 4 / reproduced, open |
| M1 / P1 | SecondJumpInputUsesDoubleJumpForce. PlayerMovementController.Jump and input handler | Set jump forces to 9 and 12. With grounded first input, second input produces 9. With initially airborne input, velocity stays 2. | Use one jump limit with reset on confirmed landing. | 4.8 / resolved in the offline sandbox |
| E1 / P2 | SceneResourceAssignmentOverwritesEarnedInventory. GameManager.OnSceneLoaded | Seed inventory, then apply level starts. Coin/arrow/spear become 0/0/0, 30/15/4 and 50/20/6. | Decide which items belong to the level and which persist before changing storage. | 4 decision, 5 storage / current design |
| E2 / P2 | UIController.LoadRewardedAd / ShowRewardedAd and Canvas.prefab | Inspect failed load, subscriptions and empty base adStatusTxt. Load returns, only close reloads, and visible feedback can be absent. No native leak measurement. | Assign slot ownership, disposal, bounded retry and visible unavailability. | 4 / static finding, open |
| E3 / P2 | UIController, native provider, PlayerMovementController and shipped Canvas | Offline doubles exercise managed callbacks. Native ordering, focus, animation timing and device input require a device/browser pass. | Use a test provider and observe end-to-end events and input. | 4–5 / integration pending |
| E4 / P2 | SwordController, UIController and future persistence | Final combo animation, every reward placement, migration and live commercial metrics lack a full end-to-end run. | Cover the remaining placements and animation in integration. Specify migration before implementing it. | 4–5 / not tested |

Phase 4.1 reproduced A1 (missing config and synchronous SDK exception) and A2 before the fix. The same five selected cases passed afterwards, including the two existing passing controls. Each purchase spent 30 coins and added two spears. The prefab had ten enabled Inspector actions targeting its own UIController. None of the three level scenes overrode those button fields or actions. A3, R1 and R3 remain open.

See [Testing](TESTING.md) for the isolated runner and [Baseline report](BASELINE_REPORT.md) for platform build evidence.

## Phase 4.2 verification against the Phase 4.1 cases

| Issue | Current status | Evidence and next decision |
| --- | --- | --- |
| A1, A2, R2, R4 | Passing controls | Offline purchases and button ownership are preserved. Close alone gives no reward. Confirmation after close still pays while its owner and retained ad are live. |
| A3, E2 | Partially resolved | SdkShowExceptionIsContained passes. A presentation failure releases the ad and leaves the balance intact. Replacement count is 4 vs. 5 expected. Load errors still have no recovery policy. Review bounded recovery in Phase 4.4. |
| R1 | Open | DuplicateApplicationCallbackGrantsOnce receives two earned notifications, ending at 110 coins vs. 85 expected. Associate one settlement with one presentation in Phase 4.3. |
| R3 | Passing destroyed-owner scenario | An old confirmation after scene unload leaves Level2 at 30 coins. Provider disposal suppresses callbacks and the UI checks its lifetime. Settlement when the same UI survives a wallet/level change is still unspecified. |
| C1, C2, D1, D3, D4, M1 | Eight failing gameplay expectations | Two multi-collider attacks, overlap plus trigger, respawn flag, origin checkpoint, effect location and two jump inputs retain the Phase 4.1 results. |
| E3, E4 | Integration pending | Offline tests now cover all four reward amounts and the health cap. Native mediation ordering, lost rewards on process termination and final Android/Web packaging require device/build evidence. |

No new failures appeared among the 70 previous cases. Eleven added cases passed. The latest counts are in [Testing](TESTING.md).

## Phase 4.3 reward integrity

| Issue | Current status | Evidence |
| --- | --- | --- |
| R1 duplicate confirmation | Resolved in the offline suite | The unchanged two-callback case ends at 85 from 60. Duplicate confirmations for all four placements, a re-entrant HUD event and a HUD exception settle at most once. |
| R3 stale target | Resolved for the tested level and owner lifetimes | Unloading the UI prevents payment. With the same UI and manager alive, resetting Level2 keeps its 30 coins after two old confirmations. A fresh transaction takes the balance to 55. Replacing the health owner also rejects the old confirmation. |
| R4 reward timing | Guarded | Close alone gives zero. An earned signal after close can settle the original transaction while its owner and level are valid. Duplicate close cannot unlock a different presentation. Failure or unavailability vetoes a later earn. |
| A3 recovery | Open | PresentationFailureRequestsReplacementLikeClose still observes four loads against five expected. Failure releases the display gate. No replacement or retry policy has been introduced. |

The managed adapter can deliver an already queued callback after a native handle is retired. Native mediation may drop an event before it reaches managed code. Session changes and teardown discard unpaid rewards under the level-local policy. Keep the native timing and cross-session compensation risks open for device validation and product decisions. The eight existing combat, death, checkpoint and jump failures remain tracked in the previous tables.

## Phase 4.4 advertising status

| Issue | Result | Remaining limit |
| --- | --- | --- |
| A3 presentation failure | Resolved in offline tests. The same expectation observed 4 loads before the fix and 5 afterwards. A duplicate terminal event or synchronous failure followed by an exception requests a single replacement. | An ambiguous throw releases the reward transaction, while another native show requires an actual terminal event. |
| E2 slot recovery | One outstanding load or retry per slot, finite real-time backoff, permanent-error handling, disposal and stale-callback isolation are covered offline. Missing status labels have a shop-only fallback. | A silent load can remain Loading. Exhausted slots need a fresh provider. Device layout and real mediation are pending. |
| Missing native terminal event | Another provider cannot overlap the unconfirmed presentation. A genuine late terminal event releases the gate. A late earned confirmation can still settle a valid live transaction. | Without that terminal event, ads can remain blocked for the process lifetime. Ordinary purchases remain available. |
| Late earned reward | Phase 4.3 duplicate and owner checks stay in place. | Callbacks lost before managed delivery or after owner disposal have no durable compensation. |

The eight remaining failing expectations concern combat, death, checkpoints and double jump. See [Testing](TESTING.md) for the comparison against all 99 Phase 4.3 cases.

## Phase 4.5 combat status

| Finding | Result | Integration limit |
| --- | --- | --- |
| C1 | Resolved in offline Physics2D tests. One or multiple colliders on one receiver now produce one hit. Two sibling receivers each take damage. | The inspected enemy prefabs each have one root BoxCollider2D. |
| C2 | Resolved for an active sword swing. The overlap and a subsequent physical trigger keep a 100-HP bat at 80 HP. A trigger can still damage another target during the swing. | The base Player sword attack point has a tag and Transform but lacks a collider. The test deliberately adds a trigger. Shipping incidence was not measured. |
| C3 | Combo and non-piercing projectile controls pass, including two independent projectiles. | Check animation timing, weapon switching and the serialized projectile variants during a player build pass. |

Spider also handles Object-tagged contact independently. Review that level-design rule before adding new contact-based damage. Respawn flag, origin checkpoint, death effect location and two jump inputs remain open.

## Phase 4.6 death status

| Finding | Result |
| --- | --- |
| D1 | Resolved in the sandbox. isDead is true during the lethal HUD callback and false after synchronous respawn. Movement and a new armed attack work after return. |
| D4 | Resolved in the sandbox. Death at (3,0,0) followed by respawn at (0,4,0) creates one delayed effect at the captured hit position. |
| D2 | Existing design. Activation stores half the current HP, rounded down with a minimum of one. |
| D3 | Open for Phase 4.7. A checkpoint at zero still falls back to the level start. |

Both second-jump expectations remain open for Phase 4.8. Check the death animation and particle presentation on devices along with the existing Phase 4.5 checklist.

## Phase 4.7 checkpoint status

D3 is resolved in the offline sandbox. The original CheckpointAtOriginIsRestored case expected (0,0,0), observed (1,0,0) before the fix and passed with the same coordinate and HP assertions afterwards. The checkpoint object can disappear while its stored position and HP remain usable. D2 retains its half-health rule. D1 and D4 retain their Phase 4.6 behavior.

GameManager currently treats every sceneLoaded notification as a fresh level boundary. Review that policy if additive streaming is introduced. Two obsolete object-search API warnings in CheckPointController remain for Phase 4.9.

## Phase 4.8 jump status

M1 is resolved in the offline sandbox. Both original second-jump expectations now pass. Takeoff while the ground ray still hits no longer refunds an impulse. A physical landing renews the allowance, and walking off a platform retains both unused jumps. Full verification recorded 149 passes with zero skips. Keep slope and moving-platform contacts, frame pacing, Android touch, browser focus and keyboard Submit open for device testing. The legacy Jump axis has no direct gameplay reader.

## Phase 4.9 source review

- A missing native fullscreen terminal callback can retain the process-wide presentation gate. The managed failure, retry, late reward and disposal cases pass offline. Native mediation and background/resume require a dedicated device with test ads.
- GameManager registers SceneManager.sceneLoaded in Awake without a paired OnDestroy unsubscribe. Destruction and recreation outside the usual persistent-manager path needs a lifecycle test.
- ArrowController reads BowController.instance.attackDamage on impact. This potential lifetime issue applies when that component is attached. The shipped bow uses a different component, as recorded below.
- Direct keyboard movement, jump, dash and weapon commands are absent from the gameplay input readers. UI Submit acts on the selected control. Desktop bindings and focus behavior remain Phase 5 work.
- The obsolete CameraController lookup selects the first active player. Define multi-player selection before changing that API.

### Shipped scene and browser evidence

- The shipped bow spawns ThrowableArrow with SpearProjectile configured for 8 damage. Two Level3 probes expecting ArrowController failed. A targeted follow-up observed one 8-damage receiver call after two manual trigger deliveries. Exercise the actual prefab and real flight in future coverage.
- At smaller desktop viewports the fixed Web template clips the HUD, the unavailable-ad notice and controls. In a larger Edge viewport the notice and a normal shop purchase worked. The unavailable path also emits a Unity error-level log.
- The shop exchange graphic displays two spears for 20 coins. Each ExchangeSpearForCoin invocation trades one spear for 10 coins. Align the displayed transaction quantity with the intended interaction.
- A forced scene switch while an active CanvasGroup fade was running produced a DOTween missing-target warning. Check the natural transition and cancel owned tweens if the warning reproduces.

## Phase 5.1 follow-up

- The two historical Level3 failures remain in the Phase 4.9 report. The probe searched for `ArrowController`. The shipped `ThrowableArrow` uses `ObjectController` and `SpearProjectile`. The new real-flight probe verifies two 8-damage impacts, repeat suppression, one charge per shot and expiry. No prefab or damage change was needed.
- The player now reads keyboard and mouse actions alongside the mobile UI. Aim still reads the legacy pointer position at release. Confirm physical keyboard layouts, multitouch, hybrid input, backgrounding and actual Android controls on hardware.
- Keep small desktop viewport clipping and the 2-spears/20-coins graphic versus the 1-spear/10-coins action open for Phase 5.2. Retain native rewarded-ad and host lifecycle checks as separate work.
- The isolated batch Editor logged a SearchDatabase enumeration exception. A direct load during a fade can still produce the CanvasGroup warning. The production Editor reported a WebSocket warning on refresh and answered the next MCP read. Track these separately from gameplay assertions.
- The first wide WebGL smoke run kept moving across a hidden tab with document focus still true. Keep the visibility-only regression in the browser gate. An Editor run after the smith interaction also failed the focus velocity check once. With diagnostic values recorded, the unchanged check passed twice. The cause of that Editor failure remains uncertain. Both post-fix wide Edge runs stopped stale movement after tab return. Browser logs still showed an early UIController update without an instance during direct setup.

## Phase 5.2 risks and superseded findings

- The fixed-size Default template still clips a small player. The new template corrects the geometry in the isolated build. Activation was approved and committed in 2e067a9. Keep the Phase 4.9 results above for comparison.
- The center exchange offer now reads one spear and ten coins, matching the existing transaction. One click from either starting inventory passed with the actual Level2 button. The first enlarged panels covered a touch weapon selector. Gameplay controls now follow the stored preference only when those panels are closed.
- Retain the earlier focus failure. In the first two 5.2 Editor runs after a smith purchase, horizontal input and knockback were zero but X velocity was about -1.7452e-6 and -5.8174e-7. Both runs stopped at check 18. The two later runs passed the unchanged exact-zero assertion. Physics timing is a hypothesis. Do not close this intermittent issue based on the two passes.
- In an early iframe run a size change caused a ResizeObserver delivery error and a Unity dialog. The template now batches layout changes in an animation frame. Keep both fullscreen permission paths in the browser matrix. A host can decline an otherwise enabled request.
- Small landscape controls and portrait text still need ergonomic validation on devices. Retain the early UIController warning and the existing error-level log when a rewarded ad is unavailable. The normal purchase path works offline. No live native ad or host integration was exercised.

## Phase 5.3 findings

- The first WebGL build stopped after a successful GameReady because MultiplayerModule.Update asked for getMultiplayerSnapshot. The final template supplies only the room membership flag needed by the unconnected SDK. Keep the first failure and rerun a real player on every upgrade. The deterministic startup test now covers this binding.
- The prior Editor focus issue remains open after two additional 38/38 passes. Do not relax the exact comparison. Chrome and Edge denied fullscreen in the headless profiles. Opera GX entered and exited successfully. Keep real device and host checks open.
- Under concurrent browser load the 978 by 546 pause measurement at DPR 2 kept a 1024 by 640 canvas and a 994 by 574 document. The same step in a single-profile replay fit at 812.796875 by 508 CSS pixels. Delayed resize processing is a hypothesis. Track frame delivery and input alignment under load before treating this as resolved.
- A missing CDN script prevents startup, with a reload message. The synchronous first download is subject to browser network timeouts. Local SDK tests do not establish portal approval. The stable JavaScript channel can change independently of the Unity archive. Local packages have no registry signature.
- The SDK can maintain a guest ID in browser storage independently of the game's save system. [Bridge analytics](https://github.com/Playgama/bridge/blob/07d0b0703ac658e749d7516368c1df3456595bc9/src/modules/analytics/AnalyticsModule.ts) disables reporting on loopback. On Playgama the optional event flag alone does not disable all internal telemetry. Review the live host data flow before publishing or testing an account.
- The missing HUD warning was absent in this menu/level route. Keep the gameplay-scene diagnostic. The unavailable rewarded-ad log was open through Phase 5.4.

## Phase 5.4 findings

- Level2 after the smith purchase still has an exact-zero failure under load. Focus loss changed X velocity from 8 to 0 immediately. Input and knockback stayed zero. Over twelve subsequent physics steps the body acquired about -0.0000130653 X velocity. The horizontal component of the contact normal was about -0.00000185. Even the passing run acquired a residual after its assertion. The evidence implicates contact resolution and timing. Do not clamp velocity, change collider geometry or loosen the check without a separate decision.
- The first Chrome event injector did not capture a listener. Its synthetic event failed before the intended test. A second injector emitted raw mock events, so SDK visibility changes could supersede its simulated pause. Retain these records. For overlapping state test the local SDK's independent platform slot and the document event together. The first Opera GX automation timed out. No such injector is included in the game.
- A host request, simulated state or a browser audio graph sample does not establish portal compliance or audible output on hardware. Keep guest identity, telemetry, actual host initialization, physical backgrounding, browser fullscreen permissions and native ads open.
- A DPR 2 shrink could leave a 1024 by 640 canvas outside a 978 by 546 viewport until JavaScript resized the buffer. CSS container units now bound that interval in supporting browsers. Delayed frames remain possible. The earlier Phase 5.3 sample lacks this timing trace, so attributing it to the same cause is uncertain. In a paused level change a transition can remain black until time resumes. Verify this on the portal.
- Final matrix, DPR 3, pause at 800 by 600. CSS bounds passed but the render buffer was still 1800 by 1125 from 960 by 600. Expected 1600 by 1000. Keep the isolated trace and this primary failure separate. On Chrome and Opera GX some early samples after lifting mute in a new scene were silent or close to zero. A longer Opera GX repeat also failed to show recovery after the scene change. Its audio graph had a signal on a previous tab return. Test in a visible browser with an actual gesture, trace source position, context and listener state together, and check the speakers. Do not restart music on every host event.

## Phase 5.5 reward risks

- Expected unavailability now uses a normal log and the existing status fallback. Earlier error-level observations remain historical. Integration exceptions, invalid events and missing terminals still have diagnostics.
- The global SDK stream lacks a unique transaction identifier. Even with sequential ownership, an indistinguishable old event in a new stream remains a risk. A reward arriving only after close is discarded. Confirm ordering and potential lost rewards on the authorized platform.
- A missing terminal event can keep gameplay paused until actual dismissal or a page reload. The SDK offers no verified cancellation. Reload may lose unsaved progress. Do not release this hold merely because a timeout elapsed.
- Capability cannot prove inventory. Platform placement registration, callbacks, consent, guest identifiers and telemetry remain unverified. Disabling analytics events does not prove the absence of data transfer. Local simulation provides no commercial, revenue or release approval.
- Opera GX remains a release blocker. In the headless Level1 probe the SDK allowed audio, the listener was released and the source reported playing, yet its time stayed at zero during 12.33 seconds of sampling. All 105 peaks were zero. The visible profiles did not provide a valid real-gesture run. Keep the earlier failures.
- Desktop focus failed again during concurrent work. Input and X velocity reached zero immediately. Two physics steps later velocity was -0.00000217756. The unchanged standalone repeat passed. The contact experiment supports a solver contribution. Keep any new tolerance or revised test contract subject to separate review.
- At DPR 3 after 960 by 600 to 800 by 600, CSS fit immediately while the old 1800 by 1125 buffer persisted until a later 1600 by 1000 fit. The settled pointer worked. The original responsive and Chrome fullscreen issues remain open.
- Batch Editor logs contain an ArgumentOutOfRangeException in UnityEditor.Search.SearchDatabase. The final MCP check also captured a WebSocket warning. Neither should be counted as a clean log.
