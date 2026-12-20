# Implementation plan after the platform baseline

Phase 3.6/3.7 records build evidence and prepares a checkpoint. The work below requires separate approval. Preserve the Android identifier, signing, version code, SDK floor, scene GUIDs and 31 original passing tests throughout.

| Order | Work and dependency | Release evidence |
| --- | --- | --- |
| 1 / Phase 4 | Reproduce baseline build blockers and isolate Android-only editor/build tooling. Keep AdMob intact on Android. Give ordinary buttons one owner before advertising starts (A1–A3, E2). | Both platform compilation paths pass with unchanged gameplay. No-ad shop works and a click spends once. Test Android against an offline provider. |
| 2 / Phase 4 | Agree on wallet ownership across levels (E1), then introduce the smallest rewarded-provider boundary. Separate earned, close and failure, with one settlement per presentation (R1–R4). | Duplicate, late and cancelled callbacks have explicit outcomes. Supply a no-provider path. |
| 3 / Phase 4 | Fix horizontal gameplay risks independently: one damage application per swing (C1–C3), death/respawn state and checkpoint validity (D1–D4), and the shared jump-limit rule (M1). Preserve combo and projectile behavior. | Re-run each named expectation and all existing controls. Exercise real prefab animation, touch and device timing (E3–E4). |
| 4 / Phase 4 gate | Rebuild both targets and compare baseline manifests, hashes, size and diagnostics. Verify Android with a separate user/profile on a physical device. | Record all 65 named cases, explain any residual failures and obtain approval before adding a platform SDK. |
| 5 / Phase 5 | Add the current Unity Bridge and Web template to the Web path. Bundle its configuration, initialize before game startup, read host language/device and restore batched progress. Send game_ready at the first interactive frame. | Local test host boots without external assets, unsupported features are hidden, English fallback works and progress survives reload. |
| 6 / Phase 5 | Connect host pause/audio and visibility with player mute. Use Bridge-only ads, natural interstitial breaks and optional rewarded ads with single settlement. Add keyboard/mouse and touch controls by device type. | Test blocked/failed ads, overlapping pause reasons and focus. Verify no Android ad requests or direct browser persistence in Web. |
| 7 / Phase 5 gate | Enable Unity decompression fallback, check archive layout and measure cold load, peak memory and gameplay FPS. Test desktop/mobile browsers. | Meet mandatory Playgama limits and document measured gaps against performance recommendations. Review before any upload or publishing action. |

Phase 4.1 completed the A1/A2 portion of step 1. The offline suite verified shop and panel startup without a working ad provider and single execution for existing Canvas actions. The remaining provider, presentation and reward work requires separate approval. Platform builds are scheduled for Phase 4.9.

The platform review and official requirement links are in [Baseline report](BASELINE_REPORT.md). The individual issue owners, evidence and status are in [Known issues](KNOWN_ISSUES.md).

## Phase 4.2 checkpoint

The provider boundary is implemented. The Android player selects the SDK adapter. WebGL, the Editor and unsupported players select the offline null provider. The current gate has 71 passes and 10 known failures across 81 cases. The Android and WebGL managed compilation paths passed. The next approval can cover Phase 4.3 reward ownership and once-per-presentation settlement. Preserve the close-before-earned control and four reward amounts. Carry A3 presentation-failure recovery into Phase 4.4. Keep the full Android/WebGL build and device/browser gate in Phase 4.9. Historical Phase 3 and Phase 4.1 evidence remains above.

## Phase 4.3 checkpoint

The level resource session now owns each rewarded transaction. Fullscreen presentation and one-time settlement have separate lifetimes. The next approved advertising task can address presentation failure recovery and missing terminal events in Phase 4.4. Preserve late confirmation after close, the level ownership check and the four existing reward amounts. Keep durable cross-level compensation and wallet design in Phase 6, with native/device packaging verification in Phase 4.9.

## Phase 4.4 checkpoint

The Android adapter now replaces failed presentations and retries recoverable loads within a per-placement budget. The next approved phase can use the recovery contract and the existing reward transaction tests. Keep missing native terminal events and physical-device UI/mediation checks as explicit release risks. Schedule full APK and WebGL build validation in Phase 4.9.

## Phase 4.5 checkpoint

Use IDamageable on the component that owns health when adding enemies. Keep accepted tags and collider ownership explicit. Verify actual animation timing, cancellation during weapon switching, and both projectile prefab assignments during the platform pass. Profile overlap arrays and receiver lookup with representative enemy counts before planning Survival Arena optimizations.

## Phase 4.6 checkpoint

Carry the synchronous death/respawn and interrupted-attack cases into Phase 4.7. Keep checkpoint validity at the world origin as its own change. Preserve the existing half-health rule and the Phase 4.5 device checks.

## Phase 4.7 checkpoint

Use the origin checkpoint and scene reset tests as regression gates for future input changes. The two second-jump expectations belong to Phase 4.8. Keep full device/build validation and the checkpoint visual scan API review in Phase 4.9. Disk persistence remains a separate Phase 6 decision.

## Phase 4.8 jump stabilization

Use the original M1 pair, the jump limit cases and the physical takeoff, landing and ledge cases as regression gates. Phase 4.9 still requires separate approval for full builds, actual Android touch, browser input, frame pacing and native advertising validation.

## Phase 4.9 handoff

Use the Phase 4 acceptance report to separate the automation, platform build and release gates. The next design work is a Web host adapter, game-ready and pause/audio lifecycle, desktop controls sharing existing commands, capability-aware storage and host advertising. Set transfer and frame-time budgets from representative devices. Full platform integration and distribution have separate approval gates.

## Phase 5.1 desktop commands and projectile coverage

The desktop adapter uses the mobile command paths. Retain the 167-case offline suite and run the separate shipped-arrow and input probes when changing controls, player lifecycle, the HUD or projectile references. Keep the Phase 4.9 historical gate intact.

The Phase 5.1 handoff required approval for Phase 5.2. The proposed UI scope is the fixed Web canvas, viewport and orientation checks, touch control visibility on hybrid devices and the spear exchange graphic. Hardware QA, native test ads, host pause/audio and the Playgama integration remain separate decisions.

## Phase 5.2 responsive WebGL and adaptive UI

The implementation and isolated validation use BrownHoodResponsive. Production now selects the responsive template. The separate activation build passed both historical viewport cases. Preserve the exact-zero focus failure record and repeat the same checks under load. Keep the small-screen, physical hardware and real portal gates open. Phase 5.3 was subsequently authorized.

## Phase 5.3 handoff

Activation commit `2e067a9` selected BrownHoodResponsive. Phase 5.3 adds the Bridge startup and first interactive frame signal. Local mock verification cannot establish host readiness or moderation acceptance.

Phase 5.4 was subsequently authorized for the following work. Read the initial host audio policy, then bridge audio_state_changed and pause_state_changed to the corresponding Unity events and unsubscribe on disposal. Combine host pause, document visibility, game menu pause and future ad presentation as independent reasons. Preserve the player's sound preference and previous time scale. Reuse WebGLInputVisibility to clear held input and require a fresh press. Test overlapping reasons, transitions, repeated events and return from a hidden tab. Never repeat GameReady when play resumes.

Original Phase 5.3 plan, since superseded by Phase 5.5. Keep null rewards on WebGL until the new provider has independent host tests. A future ad pause cannot grant a reward, bypass transaction ownership, or clear a different pause reason. Storage, localization, distribution and monetization approvals remain separate.

## Phase 5.4 handoff

Keep host policy, local layout and actual distribution approval separate. Verify pause, visibility, initial mute and return from background on the authorized host and physical hardware. Review telemetry and guest storage before any live host session.

Original Phase 5.4 proposal, superseded by the Phase 5.5 policy below. A future ad presentation may acquire HostLifecycle.SetPresentation(true) only for its own active presentation. Release that same reason on every terminal path, including failure, close, disposal and an unscaled watchdog. A stale callback must never release another presentation. A host resume cannot override the menu, hidden state or presentation. Leave audio permission and user sound settings intact. Keep settlement with RewardTransaction. Neither pause nor resume grants a reward. WebGL still uses the null provider.

## Phase 5.5 implementation and release gates

The WebGL shop now uses Bridge. This supersedes the Phase 5.4 proposal to release a fullscreen hold on disposal or watchdog expiry. Neither proves dismissal. The economic owner can expire independently of the presentation. See [Architecture](ARCHITECTURE.md) and [Testing](TESTING.md).

Keep live ads, distribution and privacy review pending. Rule 2.1.2 in the [advertising requirements](https://wiki.playgama.com/playgama/game-requirements/advertising-requirements) calls for interstitials. They are outside this implementation. Resolve the product and platform requirement separately. No banner, multiplier, auto-show or revive was added.

Phase 5.6 still needs approval. Use the measured WebGL size, frame and resize evidence before selecting optimizations. For Phase 7 separately decide whether a recovery offer is appropriate under the then-current rules. Sections 2.2.3 and 2.2.4 limit recovery to at most one offer per attempt. Never present it after every death. Keep it optional and preserve a way to continue without ads.
