# Phase 4 engineering acceptance

## Decision

The automated regression gate and both platform build gates passed on Unity 6000.4.0f1 at working-tree revision `49b02e9`. Release acceptance remains blocked. Phase 5 development can start with separate approval.

| Gate | Result | Evidence and limitation |
| --- | --- | --- |
| Source and compilation | Passed | Reviewed 40 gameplay scripts. Editor and both managed targets compiled. The checkpoint lookup preserves active-only membership. The obsolete camera lookup retains first-object semantics. |
| Offline regression | Passed | Two clean projects each passed all 149 distinct cases (28 Edit Mode and 121 Play Mode). Two additional Play Mode runs in one domain with reload disabled passed 121 cases each. Across the six runs, all 540 executions passed. NUnit names and outcomes match the Phase 4.8 suite. |
| Android | Passed | Full IL2CPP build, API 25/36, compile SDK 36, ARMv7/ARM64/x86_64, version 1.1.5 (8). Baseline-compatible APK uses a debug certificate with a non-development Unity player. A separately verified Gradle debug variant is debuggable. |
| WebGL | Passed | Full Brotli build. Managed linker and final IL2CPP metadata select the null provider and exclude the Android adapter. ScriptingAssemblies.json still names Google and MCP assemblies. MainMenu and Level1 ran in desktop browsers and emulated touch. |
| Shipped scenes | Failed | Of 71 shipped-scene checks, 69 passed and 2 failed. Both failed Level3 observations expected a newly spawned ArrowController. The serialized bow actually spawns ThrowableArrow with SpearProjectile and damage 8. Preserve the failed probe alongside the original passing fixtures. A targeted Level3 retest delivered two manual trigger callbacks to the real spawned arrow and observed one receiver call for 8 damage. Multiple live checkpoint activations, repeated respawn and shop actions passed. |
| Desktop layout and controls | Failed | A fixed 960 by 600 canvas clips HUD/actions and scrolls at smaller desktop sizes. Direct gameplay keyboard bindings are missing. An Edge shop click changed 30 coins and 15 arrows to 14 and 17. An unavailable rewarded click showed feedback without a credit. |
| Performance | Passed for Editor sampling | Four short 120-frame windows and a synthetic overlap benchmark establish local observations. Physical Android and hardware Web Player performance are unmeasured. |
| Release qualification | Blocked | Physical Android touch, background/resume, native mediation and disposal, Firefox/Safari, physical mobile browsing, full traversal and Playgama host integration are outstanding. |

The builds used separate cold projects, sanitized settings and a QA package identity. The two pre-existing local settings differences were build inputs. Normal development assets and the index were preserved. See [Baseline report](BASELINE_REPORT.md), [Testing](TESTING.md), [Known issues](KNOWN_ISSUES.md) and [Regression checklist](REGRESSION_CHECKLIST.md). NUnit XML, build reports, package inventories, hashes, screenshots and frame data are outside the repository under `phase49/kanit`.
