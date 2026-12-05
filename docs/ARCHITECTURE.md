# Platform and gameplay architecture

The gameplay scripts in `Assets/Scripts` run through Unity MonoBehaviour callbacks. Build order is MainMenu, EnterScene, Level1, Level2, Level3 and Credit. The shared scene list and prefab references are important Android compatibility inputs.

| Current owner | Responsibilities and dependencies | Consequence for the web port |
| --- | --- | --- |
| GameManager | Persistent session object, sceneLoaded, per-level health and inventory. Scene transitions and the HUD consume the same mutable resources. | Define the boundary between level inventory and durable progress before mapping data to Bridge storage. |
| UIController, rewarded provider | Owns button bindings and applies confirmed rewards. Platform selection supplies the SDK adapter or a null provider. | WebGL shops work offline with no SDK initialization. |
| PlayerMovementController, PlayerHealthController, CheckPointController | Input and rigidbody actions, weapon selection, lethal damage and checkpoint position/health. | A shared set of actions can serve touch and keyboard. Preserve serialized button targets and establish the death/input lifecycle. |
| SwordController, SpearController, ArrowController, ThrowSpearController | Resolve concrete enemy components through overlaps or triggers. Some enemies also consume tagged triggers. | Assign one hit per target and swing. Keep combo and projectile contracts independent. |
| AudioManager, UIController, MenuController | Game audio, pause/menu UI and time scale. | Combine host pause, visibility, ad fullscreen and player mute so releasing one reason cannot override another. |

## Target integration boundaries

Phase 4.1 gives the ten referenced buttons one owner per action. An enabled Inspector callback to the same UIController and method owns that action. Otherwise UIController installs a runtime listener. Rebinding and destruction remove the listeners the controller registered. Other Inspector and runtime actions stay attached.

Phase 4.2 introduced the rewarded-provider boundary described below. Phase 4.3 will define presentation and wallet ownership.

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
