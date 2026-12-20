# Running the Unity characterization tests

The two test assemblies run in a disposable Windows Editor project. The Phase 3.4.2 regression baseline consists of 28 Edit Mode cases and 3 Play Mode cases. Phase 3.5 adds Play Mode risk cases from the checkout's `Tools/Testing` templates to the same sandbox assembly.

## Requirements

Use PowerShell 7.4 or later and a licensed Unity 6000.4.0f1 Editor with Windows standalone support. Unity may need access to its package registry on the first import. The sandbox uses the checkout's direct package versions, including Unity Test Framework 1.6.0. Its own Package Manager resolves transitive dependencies. The SDK and MCP connections used by the development project are optional for these commands.

## Create and run

Open PowerShell at the repository root. Run the commands in order. Preflight checks the Unity version, project path, application identifier, company, product and persistent data directory before the runner accepts the sandbox.

```powershell
$sandbox = & ./Tools/Testing/New-Sandbox.ps1
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode Preflight
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode EditMode
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode PlayMode
```

For a custom Unity installation, pass `-UnityEditorPath` with the full path to that version's `Unity.exe` on each runner call. Each invocation starts a fresh Editor process. Repeat both test commands for a second independent run. After changing checkout files, create another sandbox and run its preflight so it includes the new inputs.

The runner prints the output directory for each invocation. Find the Editor log and, for test runs, NUnit XML under `$sandbox/TestRuns`. A nonzero Unity exit, missing identity confirmation, or absent or empty test results produce a PowerShell error. Compare the reported totals and skips with the baseline above to detect a missing test. Preserve the failing run's log and XML locally when investigating. After closing its Editor, the generated sandbox directory can be removed.

## What is isolated

The creator copies a reviewed list of gameplay sources, tests, TMP support files and asset metadata. Copies have independent file contents and the sandbox generates its own Library. Its PlayerSettings are written from a small template. The test company is `BrownHoodFixtureLab`, product `Phase342Offline`, and identifier `org.brownhoodfixture.phase342`. These give the fixtures a different PlayerPrefs namespace and persistent data directory from the game. Fresh sandboxes for this same suite share the test identity.

The real ad SDK, private ad configuration, signing files, production scenes, prefabs and SDF atlases are excluded. Only a risk test can arm the offline ad double with a synthetic scenario. It simulates initialization, load, presentation and reward delivery in memory. The fixture creates its TMP font, atlas and material in memory from the read-only Liberation Sans source. Combat tests use synthetic colliders and project tags. Scene-lifetime tests use temporary scenes.

## Interpreting risk results

In the Play Mode XML, `RewardRiskTests` and `GameplayRiskTests` contain the Phase 3.5 cases. The `Current` NUnit category records observed behavior. The `Expected` category asserts a desired invariant. A failed invariant causes a nonzero Unity exit and the runner reports the run directory. Inspect the individual failure message and the fixture name in `results.xml` to distinguish a reproduced defect from a setup error. Count the original regression fixtures separately when comparing against the 31-case baseline.

When adding tests or dependencies, review the explicit input lists in `Tools/Testing/New-Sandbox.ps1` and keep each new Unity asset's `.meta` file. Review new service and storage access before adding a source file. The local sandbox validates Editor gameplay behavior. Android signing, network behavior of the real SDK, real-scene integration and WebGL builds need separate verification.



## Phase 3.5 evidence and platform builds

The accepted final XML contains 28/28 Edit Mode passes and 22/37 Play Mode passes with zero skips. The original 31 regression cases all passed. Of 34 added Play Mode risk cases, all eight current-behavior cases passed, and 11 of 26 expected-behavior cases passed. The other 15 results remain failing expectations. Compare by parameterized case name when repeating a run. See [Known issues](KNOWN_ISSUES.md).

The lightweight fixture project deliberately omits production scenes and platform SDKs. Platform builds need an independent copy of the full Assets, Packages and ProjectSettings tree, a fresh Library and a unique output directory. From a cleanly identified working tree, omit private configuration and keys before copying. Sanitize signing settings and ad identifiers in the copy, keep the original package lock, scene GUIDs, Android application ID and version code, and verify those inputs before the build. Do not run a resulting APK over an installed release. For Web use a separate browser profile and isolated local origin. Retain raw build logs and artifacts outside the checkout.

Record build result, exit code, cold-process elapsed time and, when available, Unity BuildReport duration and output bytes. Distinguish an imported project or intermediate IL2CPP/Gradle output from a usable player. Inspect the final merged manifest and verify the APK with Android build-tools when an APK exists. Follow the [regression checklist](REGRESSION_CHECKLIST.md) for device and browser coverage.

## Phase 4.1 shop regression results

At checkpoint `02a3d66`, the five selected A1/A2 Play Mode cases produced two passes and three failures. After the fix all five passed. The full offline run recorded 28/28 Edit Mode passes and 30/42 Play Mode passes, with zero skips. Of the original 65 cases, 53 passed and the same 12 out-of-scope expectations remained red. All 31 original regressions passed. Five additional Play Mode cases passed, bringing the total to 58/70.

The initialization-exception case now expects the startup call to return and log a sanitized error. It still requires one click to take the balance from 60 to 30 and now also checks for exactly two spears. Rebinding is tested with runtime, enabled Inspector and disabled Inspector actions. Other cases exercise unrelated listeners, panel closing during an ad outage, a replaced button and controller destruction. The complete Play Mode runner exits with code 2 while the twelve known expectations fail. See [Known issues](KNOWN_ISSUES.md).

## Phase 4.2 provider verification

Use the same sandbox commands above. Its project-local compiler response file enables `BROWN_HOOD_OFFLINE_ADS` for the offline Editor. This compiles the production adapter against the SDK-shaped double. The default Editor factory still selects the null provider. Tests can inject the adapter or a manual provider through InitializeShop. They obtain synthetic ads by placement from the double. Config and load failures use sanitized diagnostics. The checkout's SDK and private Resources config are excluded from the fixture project.

All 70 Phase 4.1 case names and parameters were present. The 28 Edit Mode cases passed. In Play Mode, 43 of 53 passed, 10 failed and none were skipped. Across both modes, 71 of 81 passed. All 31 original regressions and all 11 new cases passed. The new cases cover the default offline Editor shop and four unavailable placements, an independent injected provider, the four placement rewards and health cap, earned/closed/failed translation, listener removal, exact destruction and late load cleanup. The 58 previously passing cases stayed green. The former show-exception and destroyed-UI expectations also passed. See [Known issues](KNOWN_ISSUES.md) for the ten remaining failures. A full Play Mode invocation still returns exit code 2.

The Android-targeted production Editor compiled with the installed Google Mobile Ads 9.6.0 assemblies and selected Null in its compiled factory. Separate managed compiler checks used the 6000.4.0f1 Android IL2CPP and WebGL player engine references, project UGUI/TMP references and all 38 gameplay scripts. Compiled Android IL constructed AdMob. Compiled WebGL IL constructed Null, contained no adapter type and had no Google Mobile Ads assembly reference. This checks gameplay compilation and selection. Gradle, IL2CPP conversion, Web stripping, final packaging and physical device/browser execution require the platform gate.

## Phase 4.3 reward integrity

Run the same offline sandbox preflight, Edit Mode and Play Mode commands above. The fixture injects the SDK-shaped double or a manual provider. For a targeted run in an identity-verified sandbox, use the Unity Test Runner filter for RewardRiskTests.DuplicateApplicationCallbackGrantsOnce, RewardRiskTests.LateCallbackDoesNotMutateNextLevelBalance and RewardRiskTests.SurvivingUiCannotCreditResetLevel.

Before the change, those three cases produced one pass and two failures. A duplicate earned signal raised 60 coins to 110. With the same UI alive across a Level2 reset, the old signal delivered twice raised the new balance from 30 to 80. With the change, all three targeted cases passed. The final full run produced 28/28 Edit Mode and 62/71 Play Mode passes, with 9 failures and zero skips. All 81 previous cases were found by name and parameters, 72 passed, and R1 was the only failing case that changed result. All 31 original regressions, five Phase 4.1 additions and eleven Phase 4.2 architecture cases passed. All 18 new cases passed. No previous assertions were changed.

The 18 cases cover duplicate confirmation across four placements, independent presentations, same-UI resource resets, rejected or throwing providers, repeated close and late earning, concurrent shops, full health and replaced health owners. Fault injection also covers re-entrant HUD callbacks, a broken HUD, checked balance overflow, a managed confirmation already queued during native eviction, a synchronous close followed by a throw and a confirmation during failed-handle destruction. SDK sequencing in these cases is simulated. Full Play Mode still exits with code 2 for the nine named expectations in [Known issues](KNOWN_ISSUES.md).

## Phase 4.4 recovery verification

Use the existing offline sandbox and preflight. The original PresentationFailureRequestsReplacementLikeClose case still expects five loads. It failed at four before the change and passed at five afterwards. Full runs used the normal Edit Mode and Play Mode entry points.

| Run | Cases | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: | ---: |
| Edit Mode | 28 | 28 | 0 | 0 |
| Play Mode | 88 | 80 | 8 | 0 |
| Total | 116 | 108 | 8 | 0 |

All 99 Phase 4.3 names and parameters were present, 91 passed and the same eight gameplay expectations remain red. All 17 new cases passed. The original 31 regressions and the 5, 11 and 18 additions from Phases 4.1, 4.2 and 4.3 all passed. A full Play Mode run still returns Unity exit code 2 for those gameplay failures.

The test boundary can replay obsolete load and terminal callbacks, distinguish Android and mediation error domains, throw on show/load/cleanup and advance per-request delays without sleeping. The paused-time test uses the production Task.Delay with the offline SDK and waits for the first two-second retry. The no-terminal tests try other placements and another provider, deliver a legitimate late reward and verify that only a native terminal event opens the display gate again. The no-label test checks the fallback message and ordinary purchasing. Verify final text placement and native event delivery on devices in Phase 4.9.

## Phase 4.5 combat verification

The targeted filter combines GameplayRiskTests.OneSwingDamagesOneEnemyOnce and GameplayRiskTests.BatOverlapAndTriggerForOneSwingShouldNotStack. Both single-collider controls passed before the fix. The three failure cases each observed 60 HP against the 80 HP expectation. All five targeted cases passed afterwards with the original assertions.

The full sandbox run recorded 28/28 Edit Mode and 91/96 Play Mode passes, with zero skips. Eight new Play Mode cases cover multiple sibling receivers with child hurtboxes, a new swing after cancellation, inactive and missing receivers, independent projectiles and a target reached by trigger alone. The overlap tests use actual Physics2D queries. The bat stacking test waits for fixed updates and delivers a physics trigger. The independent projectile and trigger-only tests call production callbacks directly. The remaining five failures concern respawn, checkpoint, death effect and jump behavior.

## Phase 4.6 death verification

Run the existing sandbox preflight, Edit Mode and Play Mode commands. The targeted Play Mode filter selects GameplayRiskTests.RespawnClearsDeadFlag and GameplayRiskTests.DeathEffectAppearsAtLethalHitPosition. Both failed before the change and passed afterwards with their original assertions.

| Final run | Total | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: | ---: |
| Edit Mode | 28 | 28 | 0 | 0 |
| Play Mode | 102 | 99 | 3 | 0 |

The former DeadFlagDoesNotGateMovementOrArmedAttack characterization now runs as RespawnRestoresMovementAndArmedAttack. It still checks velocity and enemy health. Its post-respawn flag expectation follows the new D1 contract. A separate re-entry case observes the flag inside a real slider notification, requests damage/death again, attempts to arm controls, and counts effect clones. The other additions cover interrupted sword and spear swings, cancellation of a pending bow shot, nonlethal damage and movement recovery without an effect. Six added cases passed. All 124 baseline cases were accounted for after the explicit rename. The three remaining failures are the origin checkpoint and two second-jump inputs.

## Phase 4.7 checkpoint verification

The original CheckpointAtOriginIsRestored test was run before and after the change. It observed (1,0,0) before the fix, then passed both its original origin and four-HP assertions. The Edit Mode direct-respawn fixture now calls RecordCheckpoint to establish a valid record. Its expected position and HP stayed the same.

| Final run | Cases | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: | ---: |
| Edit Mode | 28 | 28 | 0 | 0 |
| Play Mode | 111 | 109 | 2 | 0 |

All 130 previous cases were present, 128 passed and D3 was the only improved result. All nine new cases passed. The two second-jump expectations remain red. Run the existing sandbox preflight and both modes. For the two targeted Play Mode cases, select GameplayRiskTests.CheckpointAtOriginIsRestored and GameplayRiskTests.PhysicsCheckpointAtOriginPreservesLethalHitEffect.

The physics case simulates a local 2D scene with a dynamic player and a static trigger. Its synthetic sprite has no geometry, so the test sets the box size explicitly. With no size, the sensor bounds measured zero and the fixture failed to deliver a trigger. The marker is deactivated before the lethal hit. The assertions verify the recorded four HP, return to the origin and a single delayed effect at the hit position. Other cases call production activation and scene callbacks directly or call Start on a replacement player; these do not exercise a shipping scene load.

## Phase 4.8 jump verification

In a preflight-verified offline sandbox, filter Play Mode to `GameplayRiskTests.SecondJumpInputUsesDoubleJumpForce`. Both original cases expected 12. Before the fix, the grounded case produced 9 and the initially airborne case retained 2. Both passed after the fix with the same assertions. The production prefab uses impulses 13 and 10.

| Final run | Cases | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: | ---: |
| Edit Mode | 28 | 28 | 0 | 0 |
| Play Mode | 121 | 121 | 0 | 0 |

Ten new Play Mode cases cover limits 0/1/2, request coalescing, separate clicks, knockback, checkpoint respawn, dash, climbing, physical landing and walking off a platform. The last two exercise a live movement component, a dynamic body and a ground collider under automatic simulation. Input is delivered through the public gameplay callbacks. Hardware input and shipping-scene behavior remain device checks.

The Edit Mode characterization now accepts a request with one of two jumps spent. The zero-used and fully-spent expectations are unchanged. The first full run recorded one fixture error: lethal damage requested audio slot 3, while the new jump fixture supplied only slot 0. The final fixture supplies both slots and keeps the original assertions.

## Phase 4.9 regression gate

Two clean offline projects with separate Libraries, application identifiers and persistent-data paths each passed 28 Edit Mode and 121 Play Mode cases. The original 149 names and parameter sets matched the Phase 4.8 NUnit XML. The checkout's sandbox runner was used with identity literals specialized in the disposable fixtures and preflight only. Gameplay sources and behavioral tests were compared by SHA-256.

Two further Play Mode runs in one Editor process passed 121 cases each with domain reload disabled. A static domain marker and the process ID matched across both completions. These runs cover this suite and ordering; randomized order, Android mediation and physical input remain separate checks.

## Phase 5.1 desktop and production prefab regression

Use a fresh project from the commands above. The generator copies the input adapter, uses the checkout's Input System 1.19.0, sets both input backends in the copy and adds the Input System assembly reference to the disposable Play Mode assembly. The checkout's packages and test assemblies stay unchanged.

```powershell
$sandbox = & ./Tools/Testing/New-Sandbox.ps1
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode Preflight
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode PlayMode -TestFilter DesktopInputTests
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode EditMode
& ./Tools/Testing/Run-Sandbox.ps1 -Target $sandbox -Mode PlayMode
```

The targeted run passed 18 cases. The full run passed 28 Edit Mode and 139 Play Mode cases with no failures or skips. Compare the `fullname` of each NUnit case in each mode with the earlier XML. All 149 Phase 4.9 names and parameters were present and passed. Count the 18 new cases only once. Synthetic keyboard state goes through Input System and the real actions. The fixture drives the movement update directly, clones input settings, removes the test keyboard and restores the settings.

### Full scene checks outside NUnit

The small sandbox omits production scenes and prefabs. For these checks use the sanitized full WebGL QA copy with its own Library, product `Phase49PlatformQA`, company `BrownHoodFixtureLab`, separate application identity and existing `phase36-isolated` marker. Exclude production preferences, save files, ad configuration, credentials and signing material. Use the null provider. Verify the gameplay, scene and prefab hashes against the intended checkout. Never run the scene probes in the development Editor.

1. In the isolated copy only, place `IsolatedSceneRun.cs.txt`, `ArrowPrefabRegression.cs.txt` and `DesktopSceneRegression.cs.txt` from `Tools/Testing` under `Assets/Editor` and strip the final `.txt`.
2. Set `TBH_QA_EVIDENCE` to an existing external directory and `TBH_QA_RUN` to a fresh output name for each process. Use Unity 6000.4.0f1 with `-batchmode -projectPath "<copy>" -buildTarget WebGL -executeMethod ArrowPrefabRegression.Run -logFile "<external log>"`. The runner exits after leaving Play Mode. Omit `-quit`.
3. Repeat with `DesktopSceneRegression.Run` and fresh output paths. Check the process exit status, the last completed assertion and the Editor log. The probes stop on the first failed assertion. Keep their counts separate from the NUnit totals.
4. The arrow probe invokes the Level3 bow, verifies the serialized asset and moves each spawned body to clear air with its original impulse, collider and gravity. Two Physics2D trigger hits deal 8 each. A manual duplicate after each collision leaves the count unchanged. The third shot misses and expires. This tests collision delivery and lifetime independently of level geometry.
5. The input probe queues virtual keyboard and mouse events during real scene updates, simulates focus explicitly in the background Editor and invokes mobile button listeners. It positions the player at the smith and checkpoint sensors. Direct loads skip traversal. Verify physical devices, visual aim and browser focus separately.
### Visibility and focus

Use an isolated WebGL player built with both visibility files and their meta files. The lightweight Editor project intentionally omits the browser interop class and plugin. In a wide viewport, hold D on clear ground, switch tabs without sending key-up, then return. Record both document visibility and focus. Compare the terrain after two visible frames and again after a longer hold. No new movement should occur until the direction has been released. Release D, press A and check for fresh movement. A simulated Unity focus callback alone misses visibility-only transitions.

The expanded scene probe passed 31 checks including the real smith trigger, E and mobile spear, bow, jump and dash listeners. A previous run stopped at the focus-loss velocity check after relocating to the smith. The rerun kept the equality checks and logged input, velocity and knockback, all zero. The final repeat passed all 31 checks again. The initial cause is unresolved.

The final isolated WebGL build succeeded with six scenes, 37,935,336 bytes, one BuildReport warning and no build errors. Two fresh Edge profiles at 1650 by 938 reproduced the hidden-but-focused tab state. With the visibility listener enabled, the world stopped scrolling after return while D remained down. Releasing D and pressing A produced new movement. The second run used clear ground near the Level2 tent and also showed Space takeoff and landing. These checks used synthetic browser events. Direct scene setup and a UIController initialization warning limit the scope of the result.

## Phase 5.2 responsive player reproduction

1. Run the offline sandbox above from the current worktree. Use `DesktopInputTests` as the targeted Play Mode filter, then run the entire Edit Mode and Play Mode suites. Compare fully qualified case names and parameters with Phase 5.1.
2. Refresh the separate full-scene QA copy with the production scripts, matching plugin, Canvas prefab and template including metadata. Verify distinct application identity, no production configuration, signing material or shared Library, and the correct isolated marker. Run `ArrowPrefabRegression` and `DesktopSceneRegression` separately. The latter keeps the original 31 checks and appends seven hidden-control and real button checks. It stops on failure. Retain the exact velocity value and list any unreached checks.
3. Select `PROJECT:BrownHoodResponsive` in the isolated project. Build the six enabled WebGL scenes using Unity 6000.4.0f1. Serve the unchanged folder on loopback with Brotli encoding and the correct JS/WASM MIME types. Use fresh profiles without external network access. Production selection is now recorded in commit 2e067a9.
4. For desktop use 1920×1080, 1366×768, 1280×720, 1024×768, 978×546, 960×600, 800×600, 752×521 and 640×360. For phones use 844×390, 667×375, 568×320, 390×844, 360×800 and 320×568. Add both orientations of a 1024×768 tablet. Repeat at DPR 1, 2 and 3. Compare the live DOM rectangle against the viewport and scroll extent. Record backing pixels, context count, heap capacity, console severity and screenshots for each state.
5. Separate the natural Start route through EnterScene from direct Canvas scene and panel messages used for repeatable setup. Check the interactive control at its current location. Aim hides pause, so clicking the former pause location tests the world. Check fullscreen admission and rejection in a local scrollable host. Record synthetic input and renderer details. Device and portal checks remain independent.

## Phase 5.3 Bridge checks

Run `node --test Tools/Testing/BridgeCoreTests.cjs` from the checkout. These tests exercise the production template with fake SDK, DOM, clock and Unity loader boundaries. Run the existing disposable NUnit sandbox separately. It does not install Bridge. Keep the real arrow, scene, menu and browser checks separate from NUnit.

Recreate the pinned local package in a separate checkout of [bridge-unity v2.5.0](https://github.com/Playgama/bridge-unity/releases/tag/v2.5.0). Run this command from that checkout and verify the archive against the Git tree before replacing any package.

```sh
git -c core.autocrlf=false archive --format=tar.gz --prefix=package/ --output=com.playgama.bridge-2.5.0-a9c2b638ded98e50269947468cf82e6504bc7e85.tgz a9c2b638ded98e50269947468cf82e6504bc7e85 -- package.json package.json.meta LICENSE LICENSE.meta Runtime.meta Runtime/Plugins Runtime/Plugins.meta Runtime/Scripts Runtime/Scripts.meta
```

The archive used here has SHA-256 `ada4286c3d9f55b5bafb4c72097d99d2a116d9b1a67848a7623601aaf959a7a0`. Git versions can change compression. Verify all 116 uncompressed entries against the commit. Keep the package beside manifest.json. UPM normalizes the cached package.json and adds its own fingerprint. Expect an unsigned local package warning. Do not run the stock installer or add a second loader.

For browser QA serve an isolated unmodified build on loopback with correct Brotli headers. Use disposable profiles. Fulfill the exact stable script URL with verified bytes from that URL while blocking all other external requests. Capture script, init resolution, Unity instance, loader removal, game_ready dispatch and promise settlement times. Exercise blocked CDN access too. A successful mock reply proves local integration only. Repeat through the real host after explicit authorization. Never bundle a test SDK override in the player.

## Phase 5.4 host checks

The same disposable sandbox includes HostLifecycle and HostLifecycleTests. Run Preflight, EditMode and PlayMode through the existing scripts. Keep the original full case names in the comparison. The desktop fixture pumps input manually. Its simulated next frame clears the frame guard for that fixture only. Independent browser and scene checks exercise real frames.

Run `node --test Tools/Testing/BridgeCoreTests.cjs`. The bus, loader and DOM are local doubles. For full scene checks copy `HostSceneRegression.cs.txt` into the sanitized QA project's Assets/Editor as HostSceneRegression.cs alongside IsolatedSceneRun. Use the existing batch harness with `-executeMethod HostSceneRegression.Run` and a new evidence name. The scene harness calls the production policy via reflection. It never initializes a live platform. For the desktop focus case run DesktopSceneRegression.Run normally and then with TBH_QA_FOCUS_LOAD=1. The second run introduces a 75 ms stall after focus loss. Look for FOCUS rows in each Editor log.

Use fresh browser profiles, a loopback origin and the exact verified stable SDK bytes. Block other external requests. Register recording before navigation. Keep injected test events in the external runner only. Compare pre-scene audio state, host notifications, listener cleanup, real tab switches, menu ownership, iframe focus and dimensions separately. Track synthetic host delivery and physical device behavior separately. Never relax the original matrix or focus assertion to account for a retry.

For the early mute check use an isolated loopback player. Set the mock platform audio state before creating the Unity instance. Compare the first Unity audio read with the first Web Audio buffer start and sample the signal after a gesture. Check mute again after a menu toggle and a level change. Keep the SDK and the browser visibility event distinct. A raw event on its own may be superseded by the next visibility update. Record a refused fullscreen request separately from a JavaScript exception.

## Phase 5.5 offline reward validation

Use the existing New-Sandbox and Run-Sandbox steps above. The sandbox includes the provider policy, an Editor-only FakeRewardBridge and PlaygamaRewardTests. It omits the browser adapter and native network. Run `node --test Tools/Testing/BridgeCoreTests.cjs` separately. The 12 log expectations for ordinary unavailability now require LogType.Log. Their message and economic assertions remain active.

Build the sanitized full WebGL copy before adding any doubles. For the Editor-only Level2 check copy PlaygamaBoundary.cs.txt to Assets/PlaygamaBoundary.cs and AdSceneRegression.cs.txt to Assets/Editor/AdSceneRegression.cs in that disposable copy. Use the existing IsolatedSceneRun helper and batch procedure with AdSceneRegression.Run, a fresh TBH_QA_RUN and TBH_QA_EVIDENCE. The contact experiment uses independent local Physics2D worlds, a frictionless capsule and twelve unforced steps. It does not change the desktop focus assertion.

For browser tests isolate network traffic and profiles. Verify the SDK hash, mock platform id and unsupported default before injecting an offline platform double in the external runner. Never ship the runner. Exercise all four buttons, simultaneous requests, decline, failure, hidden-tab close, user pause and subsequent input. Compare HUD balances and pause flags separately from SDK events. Record CSS, buffer and pointer after the DPR 3 transition.

Live testing requires separate authorization and privacy review. Use approved test inventory on the target host. Record the placement, state order, host states, dismissal time and HUD before and after. Do not capture account identifiers. Confirm one reward after a watched ad, none after dismissal or failure and a working ordinary shop. Test network loss, missing terminal and late callbacks. Repeat with a real gesture, visible browser, physical audio and device rotation. Check mute preferences and check for duplicate playback.
