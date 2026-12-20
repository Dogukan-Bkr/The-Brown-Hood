# Platform and gameplay architecture

The gameplay scripts in `Assets/Scripts` run through Unity MonoBehaviour callbacks. Build order is MainMenu, EnterScene, Level1, Level2, Level3 and Credit. The shared scene list and prefab references are important Android compatibility inputs.

| Current owner | Responsibilities and dependencies | Consequence for the web port |
| --- | --- | --- |
| GameManager | Persistent session object, sceneLoaded, per-level health and inventory. Scene transitions and the HUD consume the same mutable resources. | Define the boundary between level inventory and durable progress before mapping data to Bridge storage. |
| UIController, RewardTransaction, rewarded provider | UI binds buttons and refreshes the HUD. RewardTransaction validates ownership and settles each confirmation. Platform selection supplies the SDK adapter or a null provider. | WebGL uses Bridge through the web adapter. Page startup initializes Bridge once. |
| PlayerMovementController, PlayerHealthController, CheckPointController | Input and rigidbody actions, weapon selection, lethal damage and checkpoint position/health. | A shared set of actions can serve touch and keyboard. Preserve serialized button targets and establish the death/input lifecycle. |
| SwordController, SpearController, ArrowController, ThrowSpearController | Resolve concrete enemy components through overlaps or triggers. Some enemies also consume tagged triggers. | Assign one hit per target and swing. Keep combo and projectile contracts independent. |
| AudioManager, UIController, MenuController | Game audio, pause/menu UI and time scale. | Combine host pause, visibility, ad fullscreen and player mute so releasing one reason cannot override another. |

## Target integration boundaries

Phase 4.1 gives the ten referenced buttons one owner per action. An enabled Inspector callback to the same UIController and method owns that action. Otherwise UIController installs a runtime listener. Rebinding and destruction remove the listeners the controller registered. Other Inspector and runtime actions stay attached.

Phase 4.2 introduced the rewarded-provider boundary described below. Phase 4.3 binds each presentation to the current level resource session.

For Phase 5, use the Unity Bridge integration on Web only. Resolve host settings and batched storage before enabling interaction. Signal readiness after the interactive first frame. Add interstitials at natural breaks, apply host pause/audio state and choose input using the host device type. Keep the Android release ID, signing and existing save behavior under a separate compatibility gate. See [Project plan](PROJECT_PLAN.md) and [Baseline report](BASELINE_REPORT.md).

## Rewarded advertising in Phase 4.2

```text
UIController.Start -> RewardedAdProviders.Create -> IRewardedAdProvider
    Android player -> AdMobRewardedAdProvider -> ConfigLoader + Google Mobile Ads 9.6
    WebGL, Editor, other players -> NullRewardedAdProvider
    Offline fixture -> InitializeShop(injected provider)
Provider -> Earned / Closed / Failed / Unavailable -> UIController
Only Earned -> existing inventory or health action -> HUD
```

The interface exposes Initialize, IsReady, Show and Dispose. Initialize owns placement loading. Show accepts a callback scoped to that presentation. Earned and Closed can arrive in either order. The UI owns the provider it receives and releases it in OnDestroy. The ten Inspector and runtime button bindings keep the Phase 4.1 ownership rules.

Android reads the four existing configuration fields. Health adds up to 50 HP, capped at maxHP. Spear adds 3, Arrow adds 5 and Coin adds 25. The SDK adapter holds no player state. Its placement slots subscribe to close and presentation failure and request callbacks on Unity's main thread. Each close detaches the old handlers and requests one replacement. A slot retains its most recently closed native ad so a subsequent earned callback can be delivered. The next close or disposal destroys that retained ad. A failure releases the current ad and reports Failed. A future recovery policy belongs to Phase 4.4. Disposal detaches events, destroys both owned ads per slot if present, rejects late earns and destroys late load results. The SDK's shared main-thread dispatch setting applies to its managed events throughout the Android session.

The production factory instantiates AdMob only under `UNITY_ANDROID && !UNITY_EDITOR`. The adapter compiles in an Android-targeted Editor for SDK signature checking. WebGL compiles the gameplay code without the adapter. WebGL advertising remains unavailable pending Bridge integration. Reward ownership across a surviving UI and duplicate earned delivery remain Phase 4.3 concerns.

## Phase 4.3 reward transactions

```text
Button -> UIController -> RewardTransaction.TryBegin -> provider.Show
  Earned -> validate captured owner and session -> consume once -> change one balance -> refresh HUD
  Closed -> release this presentation -> allow a later Earned for the same session
  Failed / Unavailable -> veto a later Earned -> release this presentation
```

The four public UnityEvent entry points and the provider contract remain the same. Each accepted show captures a distinct RewardTransaction instance, the presenting UI, placement, GameManager and its resource-session token. Health also captures the specific PlayerHealthController. SetStartResources rotates the token on every reset, including reloading the same level. The existing manager owns one fullscreen presentation across its shops. Earned does not release the screen. Only the transaction that holds it can release it. Destroying the presenting UI releases its active transaction. The SDK adapter delivers outcomes on Unity's main thread.

The first eligible Earned consumes the transaction before any external callback. Settlement validates the captured targets, mutates a single checked inventory field or caps health at maxHP, then asks the UI to refresh. A HUD failure is logged after settlement. Integer overflow leaves the balance intact and consumes that confirmation. Full health consumes the confirmation as well. Duplicate signals cannot pay again, including signals re-entering from HUD listeners. Failed and Unavailable veto future settlement. They do not reverse an earlier valid payment.

Each AdMob slot owns its loaded or showing ad and at most one closed native ad still awaiting a reward. A confirmed ad can release its handle at close or late confirmation. The next unconfirmed close in that slot retires the previously retained handle. An already queued managed confirmation can still reach its original transaction after eviction. No callback deadline is assumed. Native destruction, provider disposal, process exit or a resource reset can cost a legitimately earned reward. Changing scenes proceeds normally. A stale confirmation cannot pay the next level. A cross-session compensation policy belongs to Phase 6. A provider that never reports a terminal outcome can hold the fullscreen gate until UI teardown. Recovery belongs to Phase 4.4.

## Phase 4.4 ad recovery

Each Android placement has one load in flight, one ready ad or one pending retry. GetAvailability exposes Unavailable, Loading, Ready, TemporarilyUnavailable and PresentationPending. A presentation checks SDK readiness again before showing. Each load callback accepts one result. A duplicate callback cannot overwrite the accepted ad, release a live handle or start another load. A successful load resets the slot's failure budget.

| Slot event | Result |
| --- | --- |
| Native Closed or Failed | End only that presentation, release its terminal handlers and load one replacement for the same placement. Closed alone gives no reward. Failed vetoes a later earn. |
| Synchronous Show exception before a terminal event | Report Failed to the transaction and load one replacement. Keep the old native handle and its terminal listeners until native Closed or Failed arrives. The eventual event releases the handle without loading a second replacement. |
| Transient or unknown load error | Wait 2, 4, 8, 16 and 30 seconds across consecutive failures. The fifth failed retry exhausts the budget. A fresh provider for a newly initialized shop starts a new budget. Repeated button presses do not reset it. |
| Missing configuration or blank placement ID | Skip the unconfigured placements. Google Android domain errors 1, 8 and 11 also stop retries for that slot. Other domains use the bounded policy. |
| Owner disposed | Cancel pending delays. Destroy ready and retained closed handles. A late load result is released. If native presentation is unconfirmed, drop the UI listener and keep only the in-flight handle and terminal handlers until native termination. |

The slot awaits Task.Delay on Unity's synchronization context. The delay uses real elapsed time, including when gameplay time is paused. Unity must resume processing its main thread for a delayed action to run. The optional delay delegate is the offline test seam. Initialization exceptions leave the shop available. The existing four configured loads still start after the SDK initialization call returns, without waiting for its asynchronous status callback.

A single native presentation reference covers Android providers across UI lifetimes. A timeout, focus change, earned callback or scene change provides insufficient evidence of native termination. A missing terminal event therefore blocks further native shows, even across provider replacement. No watchdog pays, cancels or expires an earned reward. The Phase 4.3 rule retaining at most one unconfirmed closed ad per placement still applies. Native eviction, owner disposal, a resource reset or process exit can still cost a legitimate reward.

The UI distinguishes loading, scheduled recovery, unavailable, presentation failure and waiting for native completion. The shared Canvas prefab has an unassigned adStatusTxt. When that reference is absent, an open shop can paint a five-second, non-interactive message inside the screen safe area. This display timer only controls the notice. It has no effect on the native gate, retry or reward.

## Phase 4.5 combat damage

```text
Player input / sword animation event
    -> SwordController or SpearController -> per-weapon MeleeHits
Tagged sword trigger on Bat, Bee or Box -> owning sword -> same MeleeHits
    -> nearest IDamageable component -> existing TakeDamage(int)
ArrowController or SpearProjectile -> per-projectile hasHit -> nearest IDamageable
```

An accepted button-armed attack begins a swing. Each overlap uses the receiver component as the identity. Different receivers under one parent remain independent. An untagged child collider may inherit its receiver's accepted target tag. Tagged colliders retain their own target filter. The hit set is updated before damage callbacks. Cooldown completion and weapon cancellation clear the set. Every separately accepted combo step starts another set of hits. A sword trigger can hit a target that the overlap missed while the swing is active. The single-player fallback for a detached sword hitbox uses the existing sword instance.

Projectiles keep their own first-contact guard, sticking and destruction timing. The Player prefab references ThrowableArrow and ThrowableSpear, both carrying SpearProjectile with different serialized damage. Enemy attacks against the player remain owned by the enemy controllers.

## Phase 4.6 death and respawn

PlayerHealthController owns synchronous respawn. It captures the lethal position and claims the transition before notifying the HUD, playing damage feedback or restoring health. Damage and public death entry points ignore re-entry until the checkpoint or start position, HP and HUD have been restored. PlayerMovementController exposes the transition to input and closes it before the call returns. A later lethal hit can immediately start another transition.

The active animator receives its existing death trigger. The existing particle prefab spawns after 0.5 scaled seconds at the captured position. Its absence skips only the visual. The movement controller clears inputs, knockback, dash, climbing and location contacts. Weapon or ladder locks release their physics restrictions. Weapon choice and spent cooldowns persist. Sword and spear reuse the disable-time cancellation path, including the hit set and pending recovery. A bow wind-up is cancellable before release. Projectiles already in flight keep their normal lifetime.

Checkpoint selection, checkpoint health and the resource session retain their existing owners. Health rewards still require the same health component and reward session.

## Phase 4.7 checkpoint ownership

The persistent GameManager holds the checkpoint position, stored HP and a private validity flag. CheckPointController records both values through RecordCheckpoint on the first eligible player entry. The flag is set after both values have been written. The visual activation flag belongs to the checkpoint object. Disabling or removing its renderer or GameObject does not revoke a record.

PlayerHealthController.Start and the synchronous death path both use GetRespawnPoint through RestoreCheckpoint. An activated record can be at the world origin. With no activation the player uses startPosition and startHP. The existing zero check for an unconfigured level start still initializes it from the player's transform and maxHP. The raw public checkpoint fields retain their serialized names. Writers should use RecordCheckpoint.

Every sceneLoaded notification runs SetStartPosition and invalidates the previous record, including a reload of the same level. A replacement player in the same level can use the current record. Checkpoint HP remains integer half-health with a floor of one.

## Jump input and landing

The Canvas jump button sends `SetJumpButtonState(true)` on click. The movement controller keeps one pending request. Duplicate callbacks before consumption coalesce. A release creates no request. The next eligible movement Update consumes the request in Jump, preserves horizontal velocity, clears vertical velocity and applies the configured impulse. The first use consumes firstJumpForce and later uses consume doubleJumpForce up to maxJumps. Walking off a ledge spends no use. BeginDeath clears pending input and the count. Knockback discards pending jump input.

The existing downward ray still drives grounded animation and button presentation. Physics2D collision enter/stay callbacks renew the allowance when a ground-layer surface supports the body from below and the two contact points are resting or approaching along the normal. GetContact reads each contact without allocating an array. A lingering ray hit at takeoff cannot renew the allowance. Dash, climb, weapon and animation updates keep their existing order.

## Phase 4.9 architecture review

The player command, weapon and HUD components still communicate through scene-owned static references. The rewarded-provider boundary isolates the SDK, while RewardTransaction owns settlement and GameManager owns the level session. MeleeHits owns a set per weapon swing. Review these boundaries before adding storage or another input source.

Checkpoint activation searches active checkpoints without requesting a sort order. Deactivating each other marker is order-independent. Camera selection still uses the first active player, so substituting an arbitrary matching player would change its contract.

## Phase 5.1 desktop input

The player owns a plain C# `DesktopInputController` with a runtime Input System 1.19.0 action map. It samples held directions and press edges in the player's update. Enabling and disabling the player enables and disables the map. Destroying the player disposes it. There are no static input subscriptions, new Inspector slots or scene services.

| Input | Command and owner |
| --- | --- |
| A / D or left / right | Horizontal intent to the existing movement velocity calculation |
| W / S or up / down | Vertical intent and the existing ladder gate, release ends a keyboard climb |
| Space | `SetJumpButtonState(true)` then the existing jump counter and landing check |
| Left Shift | `SetDashButtonState(true)` then the existing dash timer and cooldown |
| 1 / 2 / 3 | Sword, spear or bow button method, subject to the same unlock, inventory and attack checks |
| J | Selected sword or spear attack request. In shot mode, fire the equipped ranged weapon |
| K | Toggle the existing shot mode and its panels |
| E | Use the existing nearby smith or tent interaction and panel cooldown |
| Escape | Close an open pause, smith or tent panel through UIController |
| Primary click / emulated primary touch | Fire in shot mode or interact nearby in normal mode. Melee uses J or the attack button |

```text
Input System actions -> DesktopInputController -> PlayerMovementController
Joystick / uGUI buttons ------------------------> PlayerMovementController
PlayerMovementController -> Jump / Move / Dash / Climb / weapon attack handlers
Shot mode -> ShotModeController.Fire -> BowShoot or SpearShoot -> existing projectile flow
Canvas -> InputSystemUIInputModule -> selected control Submit / pointer handlers
```

Opposing keys cancel. A nonzero mobile vector wins over keyboard direction without summing velocities. When the active stick returns to center, keys can take over. Hidden movement panels suppress direction. Keyboard and touch share the same jump request, dash state, attack windows, inventory and physics. The keys are device bindings without a platform check.

The Canvas uses the package UI actions. Keyboard Submit uses Enter. Space feeds the gameplay jump request. Legacy input remains enabled alongside Input System for the existing aim position and primary-touch mouse emulation. A press is checked against interactive uGUI handlers at its screen position before world use. The shot controller is the sole dispatcher for pointer fire. A simultaneous J and world click in shot mode use one fire request.

Death, disable, focus loss and application suspension clear pending inputs and joystick motion. A held direction must return to neutral across focus or pause recovery and respawn. An open modal blocks new gameplay commands. Escape delegates to the existing close methods. The player still owns knockback, jump support and timers. Focus loss does not implement a host pause or cancel a projectile already in flight.

WebGL can hide the page while the document still reports focus. In a WebGL player, `WebGLInputVisibility` subscribes through `Assets/Plugins/BrownHoodVisibility.jslib` during the player's enabled lifetime. The listener remembers a hidden page even when no frames run in the background. The next gameplay update consumes that flag and clears pending input. This uses the same release gate as focus loss. The plugin has no Android or Editor import target and the managed calls compile only for the WebGL player.

## Phase 5.2 responsive Web player

The custom template under `Assets/WebGLTemplates/BrownHoodResponsive` owns browser sizing. It uses the installed Unity loader tokens, creates one player and resizes the existing canvas. The 960 by 600 player has an 8:5 view. The stage fits that view inside the frame after the control bar and CSS safe insets. Spare space stays outside the playfield so a wide window cannot reveal extra terrain. Resize events and observer notifications share one pending animation frame to avoid writing layout while the browser delivers size changes. The DOM uses dynamic viewport height with a percentage fallback. Unity's automatic CSS-to-buffer resize is disabled. The backing size rounds to whole 8 by 5 units at up to 2x density and 1920 by 1200 pixels.

The small toolbar keeps Keys, Touch and fullscreen available outside the game. The fullscreen request targets the wrapper and respects host permissions. The narrow portrait hint leaves rotation to the user. Android retains its authored layout. Browser safe insets depend on browser and host support.

The template stores the touch preference on its canvas. Touch capability or a coarse pointer enables the controls initially. A touch can enable them until the user chooses explicitly for that page. Mouse motion never toggles the UI. The WebGL-only interop registers the live gameplay Canvas and reads its initial preference. The template calls `Canvas.SetTouchControlsVisible` only on a change while gameplay is registered. Keep the existing Canvas name, BottomPanel and UpperPanel/Joystick paths when editing the prefab. Hiding the parent releases the stick and button directions and preserves the selected child panel. An open smith, tent or pause panel suppresses the controls temporarily so the larger panel cannot cover a weapon button. Closing the last panel reapplies the current preference. The player still checks blocking panels, lifecycle, focus and aim. A hidden control group does not veto keyboard movement.

The original 1920 by 1080 Canvas Scaler uses a 0.5 width/height match. The browser keeps its aspect stable. On WebGL only, the smith and tent panels scale by 1.55 and pause by 1.45 once at startup. The fallback ad notice scales with the drawing buffer. The two exchange labels belong to Item2Buy. The existing listener consumes one spear and adds ten coins. Item1Buy still sells two spears. No new listener or ad request is involved.

## Phase 5.3 Bridge core

The active template is `PROJECT:BrownHoodResponsive` (activation commit `2e067a9`). Its first synchronous head script loads the official [v2 stable channel](https://wiki.playgama.com/playgama/bridge-sdk/setup.md). One page owns the startup state. The config and engine version precede SDK initialization. Only the resolved, initialized SDK enables the Unity bindings and appends the Unity loader. The layout script retains the existing canvas, 8:5 fit, 2x density cap, 1920 by 1200 limit and independent touch preference. Progress reaches 100 after the Unity promise resolves. The same document never loads a second SDK or engine.

`bridge-core.js` provides the subset of window functions consumed by the official Unity plugin. The vendor advertisement component reads its initial state in Awake. Its multiplayer component also polls room membership in Update, including on the first frame of a single-player game. Expose only the isInRoom field for that check. Do not load ads or inspect player IDs. A missing SDK, rejected or inconsistent initialization or a 20 second initialization timeout stops startup with a reload message. The timeout starts after the blocking CDN request returns. Browser network timeouts govern that initial request. No local SDK copy runs in parallel. The root config disables the extra loading logo and optional event reporting. It declares no platform credentials or placements.

`WebPlatform` compiles only in WebGL players. Its first-scene callback uses the existing menu to host a coroutine. It waits for the end of a frame, an enabled input module, an active interactive StartGame button, a raycast reaching that button and a visible page with the loader dismissed. It obtains the platform ID, language, device type and external-links capability from the SDK. The UI keeps its English text and independent touch preference. A missing language defaults to English. The adapter then calls `Bridge.platform.SendMessage(PlatformMessage.GameReady)`. The page latches the first dispatch, records rejection separately and never reports an unconfirmed success. The coroutine ends on dispatch or menu destruction. No gameplay controller owns the SDK.

The persistent GameManager still resets level state on each scene load. MainMenu and Credit own no gameplay HUD, so they skip that refresh. A missing HUD in a gameplay scene still produces the diagnostic. AdMob remains Android-only and WebGL used the null implementation through Phase 5.4.

The pinned [Unity package source](https://github.com/Playgama/bridge-unity/tree/a9c2b638ded98e50269947468cf82e6504bc7e85) is version 2.5.0, minimum Unity 2022.3, with no declared dependencies. The repository contains a UPM tarball of its unchanged runtime scripts, plugin, manifest, license and metadata. The upstream Editor first-run installer would set PROJECT:Bridge and open a window that enumerates preferences. Its Editor tools and stock templates are omitted. The runtime asmdef has no platform filter. Vendor Bridge code uses UNITY_WEBGL and the plugin importer selects WebGL only. Project calls also exclude the Editor.

## Phase 5.4 host lifecycle

The browser owns one pair of SDK listeners per initialized page. [Playgama platform events](https://wiki.playgama.com/playgama/bridge-sdk/api/platform.md) deliver booleans. The tested JavaScript 2.5.3 also exposes initial platform.isPaused, which has no matching Unity 2.5.0 getter. The template reads that value and platform.isAudioEnabled, retains the latest valid updates and rejects non-boolean events. The audio default is closed. The Unity binding reads the cached audio value as a string via getIsPlatformAudioEnabled.

WebPlatform connects before the first scene wakes. It uses Bridge.platform on the existing PlaygamaBridge object and attaches a single WebGLInputVisibility receiver there. Initial state is read synchronously. Once both sides are connected the page forwards changes via OnPauseStateChanged and OnAudioStateChanged with lowercase boolean strings. The vendor module raises pauseStateChanged and audioStateChanged. OnPageHidden is separate. Non-persisted pagehide, failure and shutdown release listeners. Browser back/forward cache suspension retains them. Resuming never starts another SDK, Unity instance or readiness message.

HostLifecycle keeps host pause, hidden document, local menu and ad presentation as independent flags. It captures the actual time scale on the first hold and restores it after the last one. It does not change fixedDeltaTime. Scene changes drop only the menu. The existing native and Editor menu behavior remains active until a web session begins. Only the WebGL player calls the SDK. The isolated tests start the same policy explicitly.

Host audio denial and any pause hold the listener. Releasing the last audio restriction restores the previous listener state. AudioManager owns the user's volume and music settings, retained across web scenes for this session. No saved preference is read or written. No source is restarted by host events. Browser autoplay policy remains in effect. The pause menu has no special audio exemption on WebGL.

Focus loss clears controls independently of document visibility. A hidden interval is latched even when no animation frame arrives. Movement clears pending jump, dash, stick and attack requests at pause boundaries. A held direction needs a neutral transition. Scaled recovery, physics and projectile lifetime stop with simulation time. Damage and enemy Update paths have explicit guards because Update can still run. SDK callbacks and existing real-time presentation handling remain independent of scaled time.

During resize the existing layout.js still sets the exact 8:5 render buffer with the DPR 2 and 1920 by 1200 limits. Browsers with CSS container units also constrain the old canvas to the current stage synchronously. The next fit updates the buffer. Older browsers use the previous script path.

## Phase 5.5 rewarded advertising

The earlier diagrams describe their original checkpoints. Current selection is in `RewardedAdProviders.Create`.

| Target | Provider | Meaning of Ready |
| --- | --- | --- |
| Android player | AdMobRewardedAdProvider | The existing native handle is ready. The Android retry policy is unchanged. |
| WebGL player | PlaygamaRewardedAdProvider via WebPlatform.RewardedBridge | The page can submit a request. Inventory and completion are unknown. |
| Editor and other players | NullRewardedAdProvider | Always unavailable. Fixtures inject a provider explicitly. |

The WebGL offer labels and config use the original four choices. `coin` grants 25 coins, `arrow` grants 5 arrows, `spear` grants 3 spears and `health` restores up to 50 HP. A full health bar skips the web request. Each config object supplies the game placement id. No platform alias, fallback, advertising credentials or automatic preload is configured.

The page subscribes once to the Bridge global rewarded event and uses the vendor Unity callback on PlaygamaBridge. It checks initialization, GameReady, visibility, pause, API presence, capability and both fullscreen states before dispatch. The Unity adapter subscribes per presentation and reads the placement during dispatch. The JS layer compares the SDK state and placement with the request before forwarding. A missing optional API disables rewarded ads. Existing SDK bootstrap failure still prevents startup.

The provider acquires Presentation before ShowRewarded. Loading comes from the SDK. It does not indicate that a preloaded ad exists. Only loading → opened → rewarded → closed can produce Earned. Failure vetoes payment. A resolved promise, a close without confirmation or a later orphan reward cannot pay. RewardTransaction remains the only balance writer on this path. It consumes settlement before checked arithmetic and HUD updates, validates the manager and level session and checks the original health receiver. The web path also requires the current UI. Native callback ordering is unchanged.

One active owner spans scenes. Disposal drops the UI receiver while the provider waits for dismissal. A real-time 120 second deadline fails settlement once. It cannot prove that a fullscreen view disappeared. Wait for matching closed or failed, or reload the page. Confirmed termination detaches the listener and releases only Presentation. Independent menu, hidden, host and audio restrictions still apply. Manual retries wait one second after close or five after failure. No timer requests another ad. An ambiguous event quarantines the page and a detach exception disables further providers. Normal page teardown removes JS subscriptions. BFCache retains the original subscription.

Bridge 2.5.3 has no transaction ID. Captured delegates and promise handlers check local ownership. A late indistinguishable global event during a subsequent request cannot be authenticated. Review this limitation with the platform before enabling live traffic. See [Rewarded](https://wiki.playgama.com/playgama/bridge-sdk/api/advertisement/rewarded) and [the configuration reference](https://wiki.playgama.com/playgama/bridge-sdk/config).
