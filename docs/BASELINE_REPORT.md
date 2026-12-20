# Phase 3.6–3.7 platform baseline

## Android build and effective manifest

**Succeeded.** Unity BuildReport recorded 0 errors, 7 warnings and a duration of 3,784.590 seconds (63 min 4.6 s). The cold batch process took 4,836.8 seconds (80 min 36.8 s) and exited 0. The installable APK measured **117,708,872 bytes (112.26 MiB)**. Unity's BuildReport.totalSize was 881,435,414 bytes and is a different quantity from the APK's filesystem length. Gradle packaging and manifest merging completed. No blocking dependency-resolution or manifest merger error occurred.

Android build-tools inspected the final APK. The application ID matched the input, version code was 8, min SDK was 25, target SDK was 36 (Auto resolved), and the generated launcher compiled against SDK 36. The binary contained IL2CPP libraries for armeabi-v7a, arm64-v8a and x86_64. apksigner verified the Android Debug certificate. This artifact is for isolated testing. The checked-out project's signing configuration and the Play release were untouched.

The packaged launcher manifest and the APK agreed on both SDK levels. The APK requested INTERNET, ACCESS_NETWORK_STATE, WAKE_LOCK, FOREGROUND_SERVICE, com.google.android.gms.permission.AD_ID, the ACCESS_ADSERVICES_AD_ID, ACCESS_ADSERVICES_ATTRIBUTION and ACCESS_ADSERVICES_TOPICS permissions, and the app-scoped DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION. No explicit application-level usesCleartextTraffic or networkSecurityConfig attribute was present. Android documents a cleartext-denied default for apps targeting API 28 or later on platforms implementing that policy. No device-level network enforcement was exercised. [Android network security configuration](https://developer.android.com/privacy-and-security/security-config)

The APK was not installed or launched. The platform libraries remain present and a safe runtime provider on a dedicated device was outside this compile-only Android run. Follow [the device checklist](REGRESSION_CHECKLIST.md). SHA-256 of the APK: `35773E0314D2AB6C52571D11C974B443F73D7B5CF50D03F625F08F4FAEADD4CD`.

The local Web archive contains the 17 player files, root index.html and ASCII entry names. Its size is 37,790,591 bytes. SHA-256: `25A8B7E3EDD1D480E130DBE4FF9C0597DF13A304963290C0A5B926FA9DB44741`. The APK, Web archive, original Unity build logs, execution summaries and browser evidence are retained outside the checkout.

## WebGL result and browser evidence

**Succeeded.** Unity BuildReport recorded 0 errors, 4 warnings and 37,981,216 bytes. The output directory contained 17 files with the same byte total (36.22 MiB). BuildPipeline took 2,882.793 seconds (48 min 2.8 s). The cold Unity process, including independent package resolution, import and shutdown, took 3,930.8 seconds and exited 0. The two builds overlapped on the same host. Data (30,341,764 bytes) and WASM (7,514,916 bytes) dominate the Brotli output. The console also contains import/compiler diagnostics, including CS0618 in CameraController and CheckPointController and CS0414 on PlayerMovementController.isDead. BuildReport's four warnings and the whole cold import log have different scopes.

Two fresh Chrome sessions loaded the player through a loopback server with the proper Brotli, JavaScript and WASM headers. Browser storage was empty and isolated. An allowlist and content policy restricted game requests to its local origin. The first session rendered the main menu. In the second, a real click on Start changed the canvas to a playable level view with the character and HUD. Screenshots were captured five and thirty-five seconds after the click. The second session recorded 13 local HTTP requests, zero denied requests and zero uncaught JavaScript exceptions. Unity logged a missing UIController during an early UI update, a missing Resources config and failed AdMob configuration. The latter two occurred with the intentionally excluded private config.

Chrome 158 headless, software rendering, 978 × 546 viewport: the document measured 963 × 594 and displayed a vertical scrollbar. Touch arrows and combat buttons remained visible on desktop. Both are concrete portal gaps (rules 1.6.3 and 1.5.4). The resource timing sample after loader completion accounted for 37,973,312 transfer bytes. The menu-ready poll was observed at 13.311 s from navigation. This coarse loopback observation while Android compiled is not a calibrated mobile first-frame benchmark. The measured initial transfer already exceeds the guide's 20 MB upper target. Game completion, all keyboard actions, mobile/Safari/Firefox, browser audio/focus, device memory, FPS, durable progress and real ads were not tested.

Both platform player compilation DAGs contained MCPForUnity.Runtime.dll. After managed stripping, both ManagedStripped directories contained Assembly-CSharp.dll and omitted MCPForUnity.Runtime.dll. Web kept GoogleMobileAds, Common and Core managed assemblies. Android also kept Android and UMP assemblies. The native code or bytes attributable to any shared dependency were not measured.

## Reproduction inputs

The development checkout was on `feature/the-brown-hood-2.0` at `d9df42a20a0e969d3802c8ff675b4d61ed177dfd` with local changes. A fresh checkout of that commit alone does not reproduce this run. Six tracked paths differed at the start: AGENTS.md, the Acme SDF font, the package manifest and lock, EditorSettings and ProjectSettings. The test tree, its metadata, Tools/Testing and the test guide were also local inputs.

Unity MCP reported Android, Level1 (build index 2, loaded and clean) and no custom Build Profile assets or active custom profile. The global enabled scene order was MainMenu, EnterScene, Level1, Level2, Level3, Credit. The Cartoon FX demo scene was outside the enabled list. Android Build Support (SDK, NDK, OpenJDK) and WebGL Build Support were installed for Unity 6000.4.0f1. The bundled Android SDK contained platforms 34, 35 and 36 and build-tools 36.0.0.

The Android configuration set min SDK 25, target SDK Auto, version code 8 and architecture mask 11. The application identifier map in both copies matched the source. The production Editor stayed on Android. Separate batch Editors imported two independent full-project copies and used distinct output directories. Each copy had its own Library, the six original scenes and gameplay, the working manifest and lock, and an Editor-only BuildPipeline entry point. Private Resources configuration and key files were excluded. Only the copies had debug signing, cleared signing/cloud identifiers and public sample ad identifiers. No APK was installed on a device.

## Tests and package observations

Phase 3.5's accepted final NUnit XML had 28 passed in Edit Mode, 22 passed and 15 failed in Play Mode, no skips. Of 65 cases, all 31 original regressions passed. The 34 additional cases account for all 15 failures. This phase read those XML results and recreated the offline sandbox from Tools/Testing. It also exercised the runner's rejection of a production project path. The issue-level evidence remains in [Known issues](KNOWN_ISSUES.md). No gameplay assertion was changed.

Unity MCP 10.3.0 is locked to `81542a7e86292b5c4c21b1782c5af23b567f45ce`. Compared with HEAD, the working lock adds the MCP package and Newtonsoft.Json 3.2.2 and changes no pre-existing resolved package version. The lock still resolves Unity Test Framework 1.6.0. MCPForUnity.Editor restricts its assembly to Editor and references MCPForUnity.Runtime. The runtime assembly is auto-referenced with no platform filter and contains screenshot/compatibility utilities. Package dependencies include UnityWebRequest, screen capture, UI, animation, physics, Newtonsoft.Json and the test framework. These dependencies do not establish that an MCP server runs in a player. Isolating MCP's exact byte or time contribution would require a separately approved matched comparison.

UIController directly consumes GoogleMobileAds.Api and four RewardedAd slots. ConfigLoader reads Resources/config and an absent configuration returns before normal runtime button binding. GoogleMobileAds.Editor is Editor-only. The Android AAR and Android managed wrapper enable Android and disable Any in their importer metadata. The plugin also ships platform-specific DLLs and a link.xml preserving named mobile namespaces when present. mainTemplate.gradle declares Play Services Ads 23.6.0, UMP 3.1.0 and LevelPlay mediation 8.7.0. These declarations are Android inputs. They do not supply a Web rewarded provider. The two serialized HTTP fields (`insecureHttpOption: 0`, `allowedHttpConnections: 3`) require separate inspection from Android's effective application manifest.

## Playgama compatibility review

Read-only Developer Console MCP calls retrieved the Unity setup, required API steps, platform, storage and rewarded documentation, the technical, advertising, user experience and Unity requirements, and the controls and performance guides. No game-specific write or account action was needed.

| Requirement | Baseline gap and acceptance criterion |
| --- | --- |
| Startup, configuration and readiness | The Bridge is absent from the baseline. Use the official Unity package and Web template, ship playgama-bridge-config.json beside index.html, complete host initialization, then signal game_ready once the first interactive frame is visible. Hide unsupported features. |
| Storage | Session inventory is reassigned on scene load. Specify durable fields. Use Bridge storage exclusively for Web progress, read needed keys together before gameplay and batch meaningful writes. Verify reload, rotation and ad interruption. Do not fall back to PlayerPrefs or direct browser storage. |
| Advertising | The shop uses Android AdMob. Use Bridge only on the portal. Show interstitials at natural breaks, let the platform enforce frequency, and continue when unavailable. Rewarded must be opt-in, clearly state the reward and pay once on confirmed completion. Test close/error/duplicate and late callbacks. |
| Pause, visibility and audio | The game has local time scale and audio toggles. Read the host's audio state at start, subscribe to pause/audio changes, suppress input and sound during fullscreen ads and hidden tabs, resume only after every pause reason clears, and preserve user mute. |
| Localization and input | Use Bridge language with English as default/fallback. Follow Bridge device type. Offer keyboard/mouse on desktop and touch on mobile, hide the other scheme, avoid Escape as a game control and verify focus, orientation, resizing and a square viewport. |
| Packaging | Rule 1.3.1 caps total game files at 300 MB when uploaded as an archive. Put index.html at its root and use Latin filenames. Startup must peak below 2 GB. Bundle game resources. Unity rule 5.1.1 requires Decompression Fallback, currently disabled. |
| Performance | The guide targets an initial transfer below 5 MB (20 MB at most), first playable frame below 5 s (10 s at most), mobile memory below roughly 300–500 MB, and stable 60 FPS on mid-range hardware with a 30 FPS floor. Measure on a cold network and real devices. Disk footprint and build time do not measure these targets. |

Official sources: [Unity setup](https://wiki.playgama.com/playgama/bridge-sdk/setup.md), [required API steps](https://wiki.playgama.com/playgama/bridge-sdk/api.md), [platform](https://wiki.playgama.com/playgama/bridge-sdk/api/platform.md), [storage](https://wiki.playgama.com/playgama/bridge-sdk/api/storage.md), [rewarded](https://wiki.playgama.com/playgama/bridge-sdk/api/advertisement/rewarded.md), [technical requirements](https://wiki.playgama.com/playgama/game-requirements/technical-requirements.md), [advertising](https://wiki.playgama.com/playgama/game-requirements/advertising-requirements.md), [user experience](https://wiki.playgama.com/playgama/game-requirements/user-experience-requirements.md), [Unity requirement](https://wiki.playgama.com/playgama/game-requirements/engine-specific-requirements.md), [performance guide](https://wiki.playgama.com/playgama/guides/performance-and-optimization.md), [controls](https://wiki.playgama.com/playgama/guides/game-development/controls.md).

## Working tree verification

The same 5,883 files under Assets, Packages and ProjectSettings were hashed before and after the platform runs. No path or SHA-256 changed. The inventory digest was 75B904867EC2E207BD8DDE56DE1545C382801789BC72193A9B076B89BF74C019 on both passes. The scoped inventory excludes private config and key material. Tracked Git numstat was identical. The existing untracked TESTING.md was extended and five documentation paths were added. The six pre-existing tracked differences remain. The final production Editor was still on Android with Level1 active and clean. The index was empty. The checkpoint allowlist contained 36 paths with all 12 test asset/directory metadata files and no secret indicator matches.

See [Project plan](PROJECT_PLAN.md) for the proposed next steps and [Regression checklist](REGRESSION_CHECKLIST.md) for device and browser coverage.

## Phase 4.9 platform and performance verification

The isolated players use Unity 6000.4.0f1 and working-tree inputs based on `49b02e9`, including the two pre-existing settings differences and the checkpoint API change. They use separate Libraries and a QA identity. The debug certificate and sanitized configuration isolate production signing and advertising. The six enabled scenes are MainMenu, EnterScene, Level1, Level2, Level3 and Credit.

| Metric | Phase 3.6 | Phase 4.9 | Difference | Change |
| --- | ---: | ---: | ---: | ---: |
| APK (bytes) | 117,708,872 | 117,786,732 | 77,860 | 0.07% |
| Android BuildPlayer (sec) | 3,784.59 | 3,242.842 | -541.748 | -14.31% |
| WebGL files (bytes) | 37,981,216 | 37,937,419 | -43,797 | -0.12% |
| WebGL ZIP (bytes) | 37,790,591 | 37,746,209 | -44,382 | -0.12% |
| WebGL BuildPlayer (sec) | 2,882.793 | 2,130.564 | -752.229 | -26.09% |
| Chrome initial transfer (bytes) | 37,973,312 | 37,929,503 | -43,809 | -0.12% |
| Chrome loader first observation (sec) | 13.311 | 21.756 | 8.445 | 63.44% |
| Test count (3.5 accepted at 3.6) (cases) | 65 | 149 | 84 | 129.23% |
| Passing cases (cases) | 50 | 149 | 99 | 198% |
| Failed cases (cases) | 15 | 0 | -15 | -100% |

The initial transfer is local Resource Timing and startup is the first observation of loader completion in software Chromium. Build times include different concurrent loads. These observations do not establish a performance trend.

Android APK SHA-256: `F63D7ACFF231CA176EEB3FF31E34EFA31DA2C1D2FE944511A381A9F6AE13AD50`. WebGL ZIP SHA-256: `3C57AFBC3CB6D3F587257BB763814F63BA046830289AB6BF24252407042C15CB`. See the acceptance report for build and device limits.

| Editor scene / run | Frames | Mean ms | p50 | p95 | p99 | Peak sampled allocated MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Level1 / 0 | 120 | 1.13 | 1.1 | 1.41 | 1.79 | 321.63 |
| Level2 / 1 | 120 | 2.35 | 2.29 | 2.67 | 3.14 | 348.27 |
| Level3 / 2 | 120 | 17.01 | 16.99 | 18.54 | 19.24 | 346.1 |
| Level3 / 3 | 120 | 17.37 | 17.35 | 18.66 | 20.79 | 346.61 |

Samples describe a short, instrumented Editor Play Mode run. Rendering, input and native device performance require hardware measurements. Raw evidence is stored outside the repository in `phase49/kanit`.

A separate Edge software-rendered Player run sampled JavaScript used heap of 9,011,700 bytes at loader completion, 10,001,112 at the Level1 HUD and 10,616,056 in the shop after focus returned. WASM linear memory capacity at those points was 69,730,304, 100,466,688 and 208,404,480 bytes. These samples exclude native browser and GPU memory and do not establish peak startup RSS.

## Phase 5.2 isolated responsive build

All 167 prior NUnit cases passed by full name. Nine new cases passed, for 28 Edit Mode and 148 Play Mode cases, 176 unique passes and no skips. The 27 targeted input cases overlap that total. The real arrow passed 24 checks twice. The first two real-scene runs each stopped after 17 passes at the exact-zero focus check. Two later runs completed all 31 prior and seven additional checks. The separate four-step menu/exit probe placed the player at the EnterScene exit trigger. No automatic route traversal or physical hardware result is implied.

Unity 6000.4.0f1 built the six enabled WebGL scenes with the project template selected in a separate QA copy. The final cached build took 449.587 seconds and produced 37,911,811 bytes across seven files with no BuildReport errors or warnings. The Android and WebGL managed checks retained the AdMob and null provider branches respectively. Android packaging was outside this check.

| Historical test | Default player | BrownHoodResponsive at DPR 1 |
| --- | --- | --- |
| Chrome 978 × 546 | 960 × 600, top −48 | 812.8 × 508 CSS, 816 × 510 buffer |
| Opera GX 752 × 521 | 960 × 600, left −111.5, top −68 | 752 × 470 CSS, 752 × 470 buffer |

The Chrome matrix covered 17 desktop, phone and tablet configurations at DPR 1, 2 and 3. All 204 menu, HUD, pause and shop samples fit their viewport with one observed game canvas and one WebGL context per page. The peak buffer was 2,304,000 pixels. Observed WASM capacity ranged from 69,730,304 to 208,404,480 bytes. The local iframe stopped triggering the early ResizeObserver dialog after deferring size writes. Opera GX entered and exited fullscreen with permission. Edge respected a denied policy. All input was synthetic. Keep hardware reachability, physical cutouts and real portal behavior open.

The two historical clipping cases are resolved for the tested template. At that point production still selected Default. Activation was subsequently approved and committed in 2e067a9. Raw logs and images stay outside Git under `phase52/kanit`, including `viewport.tsv`, `browser-summary.json`, `release52.txt` and `NUnit-final.json`.

## Phase 5.3 isolated Bridge core check

Unity 6000.4.0f1 built six scenes with the committed responsive template. The first build compiled in 821.67 seconds with one warning and no errors. Chrome later halted at the vendor multiplayer snapshot binding. After correcting the source template, the second complete build took 491.30 seconds with no BuildReport warnings or errors. Its nine files total 37,977,493 bytes, up 65,682 from the original responsive build and 65,450 from the later activation build. CDN transfer is separate.

The sandbox retained all 176 full case names, 28 Edit Mode and 148 Play Mode, all passing. The independent fake JavaScript suite passed 16 cases. Two real arrow runs each passed 24 checks. Two real scene runs each passed 38 checks including exact zero after focus loss. The assisted menu route passed four checks. Managed compilation retained Android AdMob and WebGL null rewards. The stripped WebGL gameplay assembly referenced Playgama.Bridge and no Google ad assembly. No APK was produced.

The real stable script returned SDK 2.5.3 on its mock platform. Chrome, Edge and Opera GX each recorded one initialization and one GameReady call after loader removal with no unhandled JavaScript exception in the corrected player. The first Chrome probe recorded 23.6 ms from initialization to resolution, loader removal at 7212.4 ms and game_ready at 9647.7 ms from navigation. Software rendering, synthetic input and a locally fulfilled CDN request limit timing comparisons. No live game, ad or player account was used.

The first 204-sample layout run passed 203 samples. Keep the failed 978 by 546 DPR 2 pause measurement even though the same step passed in a separate 68/68 DPR 2 replay. Keep the Phase 5.2 baseline separate. Evidence is outside Git in `phase53/kanit`, including `bad-start`, `final-inventory.json`, `observations.json`, `nunit-comparison.json` and `viewport.tsv`.

The missing SDK check displayed a reload message without starting Unity. The initial iframe had 13/13 geometry checks and two 404 responses for the test host favicon. A separate host with an embedded icon and no fullscreen permission passed 13/13 geometry checks with no HTTP error. An initial touch harness failed to read a locked DevTools port file before the game started. A fresh profile passed all 25 touch layout samples. The SDK reported desktop even in touch emulation. Manual touch controls remained available. Physical devices and the actual Playgama host remain untested.

## Phase 5.4 local verification

Baseline commit `dddf510`. All 176 previous NUnit cases were present by full name. Edit Mode passed 28/28. Play Mode passed 165/165, including 17 new cases. Total 193/193. The separate JavaScript run passed 25/25, including 9 new cases. The real arrow prefab passed 24/24 twice and the menu route passed 4/4. The normal desktop scene passed 38/38. With added load 17 passed, focus check 18 failed and 20 were not run. The new real scene lifecycle run passed 23/23 with synthetic policy calls. See KNOWN_ISSUES for the velocity sample.

Unity 6000.4.0f1 compiled the Editor. Android and WebGL managed compilation and assembly inspection passed. The Android factory still selects AdMob and the WebGL factory selects the null provider. No APK or physical hardware test was run.

The isolated six-scene WebGL build before the CSS guard was 38,016,315 bytes in 617.44 s with one CameraController warning. The final build was 38,017,002 bytes in 384.68 s, with zero BuildReport warnings or errors. That is 39,509 bytes above Phase 5.3, excluding the external SDK. Build time depends on cache and machine load. These results are not a benchmark.

The first Phase 5.4 matrix passed 204/204 after the layout settled. Tracing the DPR 2 pause transition showed a transient overflow while the old 1024 by 640 frame awaited resizing on a 978 by 546 viewport. A conditional CSS guard constrains that frame to the current stage. The final build passed 203/204 across 17 viewports, three DPR values and four UI states. At DPR 2 the old frame fit the new stage as soon as the resize event fired in three isolated and three throttled transitions. The pointer selected Resume in both profiles. At 800 by 600 in the DPR 3 pause case the canvas fit, but the sampled render buffer still matched the preceding larger viewport. A separate DPR 3 run passed 68/68. It recorded the previous buffer at resize and 1600 by 1000 at fit completion 828 ms later. The original failed sample did not include frame timestamps. Keep this failure separate from the original DPR 2 record.

Local headless browser checks used the official JavaScript 2.5.3 mock and injected platform state on loopback only. Chrome, Edge and Opera GX exercised early mute, menu ownership, visibility, level changes and user mute. Chrome did not grant fullscreen. Edge and Opera GX entered and exited fullscreen. In extended checks after a muted scene change, 94 of 100 Chrome Web Audio samples showed a nonzero signal after permission returned. Opera GX had 0 of 100 in 12.36 s. Neither browser had a nonzero sample in the 15 preceding muted observations. These are signal windows, separate from test counts. A Chrome iframe lost focus while remaining visible and retained the pause menu after a hidden interval. Keep the earlier injector errors, the first Opera timeout and the Phase 5.3 203/204 matrix in the record. No production portal or native audio output was tested.

## Phase 5.5 offline advertising baseline

The Phase 5.4 starting checkpoint was `103ccb2` on Unity 6000.4.0f1. The source uses Playgama Unity 2.5.0 and the local browser runs used the inspected Bridge JS 2.5.3 bytes. The production WebGL page still uses the stable URL.

- Passed, 28 Edit Mode and 191 Play Mode cases. The 193 prior full names and 26 new provider cases passed. Separately, 25 existing and 17 new Node cases passed. The combined automated total is 261. Scene checks and browser observations are separate.
- Passed, Android and WebGL managed player compilations. Mono.Cecil showed only the expected SDK references in each game assembly. The Editor selected the null provider. No Android APK was built.
- Passed, the isolated six-scene WebGL build used BrownHoodResponsive. BuildReport recorded 884.1044686 seconds, 0 errors and one existing CameraController obsolete lookup warning. Nine files totaled 37,994,210 bytes, down 22,792 from 38,017,002. Build and diagnostic loads overlapped. No performance gain can be inferred from this run.
- The separate audio probe was removed before the release-shaped build. Its size and time are excluded. The WebSocket warning recurred during an Editor refresh. Subsequent Editor queries succeeded.
- Passed, ArrowPrefabRegression 24/24, HostSceneRegression 23/23, the assisted menu route 4/4 and AdSceneRegression 18/18. These are Editor checks on the sanitized project. Six Editor runs logged a UnityEditor.Search.SearchDatabase exception. Check results and an exception-free Editor log are separate gates.
- Failed, the first DesktopSceneRegression run passed 17 checks, failed the focus check and left 20 unexecuted. Passed, the separate repeat completed 38/38 without a changed assertion. In isolated Physics2D worlds a flat contact kept zero X velocity. A nearly identical inclined normal produced about -0.000013051 after 12 steps without input.
- Passed, 12 offline browser checks per browser in Chrome, Edge and Opera GX. The SDK identified the mock platform and reported unsupported by default. Only the external runner replaced the platform show boundary. There was one initialization, player and GameReady per profile. The 24 Chrome, 20 Edge and 20 Opera observations fit their viewports. This targeted exercise does not replace the 203/204 matrix.
- Failed, Opera GX returned no digital signal in 105 samples after unmute despite a running context. Chrome and Edge produced signals. The visible-window attempts were blocked. Headless evidence cannot verify actual speakers. Live ads and privacy review are open.

Raw evidence is outside Git in `phase55/kanit`. See nunit-comparison.json, js-comparison.json, scene-counts.json, contact-probe.txt, focus.txt, ads-verification.json, summary.json, inventory-web.json and integrity.json.
