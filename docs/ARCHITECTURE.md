# Platform and gameplay architecture

The gameplay scripts in `Assets/Scripts` run through Unity MonoBehaviour callbacks. Build order is MainMenu, EnterScene, Level1, Level2, Level3 and Credit. The shared scene list and prefab references are important Android compatibility inputs.

| Current owner | Responsibilities and dependencies | Consequence for the web port |
| --- | --- | --- |
| GameManager | Persistent session object, sceneLoaded, per-level health and inventory. Scene transitions and the HUD consume the same mutable resources. | Define the boundary between level inventory and durable progress before mapping data to Bridge storage. |
| UIController, ConfigLoader | Binds shop, panel and reward buttons first, then reads the Resources config and starts GoogleMobileAds. Converts earned callbacks into rewards. | Ordinary shop actions work with missing config or a synchronous SDK startup error. Web still needs a browser ad provider. |
| PlayerMovementController, PlayerHealthController, CheckPointController | Input and rigidbody actions, weapon selection, lethal damage and checkpoint position/health. | A shared set of actions can serve touch and keyboard. Preserve serialized button targets and establish the death/input lifecycle. |
| SwordController, SpearController, ArrowController, ThrowSpearController | Resolve concrete enemy components through overlaps or triggers. Some enemies also consume tagged triggers. | Assign one hit per target and swing. Keep combo and projectile contracts independent. |
| AudioManager, UIController, MenuController | Game audio, pause/menu UI and time scale. | Combine host pause, visibility, ad fullscreen and player mute so releasing one reason cannot override another. |

## Target integration boundaries

Phase 4.1 gives the ten referenced buttons one owner per action. An enabled Inspector callback to the same UIController and method owns that action. Otherwise UIController installs a runtime listener. Rebinding and destruction remove the listeners the controller registered. Other Inspector and runtime actions stay attached.

For the next approved advertising phase, introduce a small rewarded-provider boundary for availability, show, earned, close and failure. Keep Android AdMob and the offline double behind it. Associate each pending reward with one wallet and one presentation. A Web player must have a provider selection that excludes mobile SDK initialization. Keep platform-specific imports and native plugins out of the Web player where possible.

For Phase 5, use the Unity Bridge integration on Web only. Resolve host settings and batched storage before enabling interaction. Signal readiness after the interactive first frame. Add interstitials at natural breaks, apply host pause/audio state and choose input using the host device type. Keep the Android release ID, signing and existing save behavior under a separate compatibility gate. See [Project plan](PROJECT_PLAN.md) and [Baseline report](BASELINE_REPORT.md).
