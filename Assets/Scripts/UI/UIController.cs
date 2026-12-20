using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEngine.Events;

public class UIController : MonoBehaviour
{
    public static UIController instance;

    public GameObject blacksmithPanel;
    public GameObject tentPanel;
    public GameObject pausePanel;

    public TMP_Text coinTxt;
    public TMP_Text arrowTxt;
    public TMP_Text spearTxt;
    public TMP_Text adStatusTxt;
    public Slider healthSlider;

    public Button buySpearButton;
    public Button buyArrowButton;
    public Button exchangeSpearForCoinButton;

    public Button adSpearButton;
    public Button adArrowButton;
    public Button adCoinButton;

    public Button closeButtonBlackSmith;
    public Button closeButtonTent;
    public Button buyHealthButton;
    public Button adHealthButton;

    private readonly List<(UnityEvent click, UnityAction action)> runtimeButtonListeners = new();

    private IRewardedAdProvider ads;
    private RewardTransaction showingReward;
    private string fallbackAdMessage;
    private double fallbackAdMessageUntil;

    private void Awake()
    {
        useGUILayout = false;
        instance = this;
    }

    private void Start()
    {
        InitializeShop(RewardedAdProviders.Create());
#if UNITY_WEBGL && !UNITY_EDITOR
        // Leave the authored Android layout intact. Scale each panel only once.
        SetOfferLabel(adCoinButton, "Ad +25 Coin");
        SetOfferLabel(adArrowButton, "Ad +5 Arrow");
        SetOfferLabel(adSpearButton, "Ad +3 Spear");
        SetOfferLabel(adHealthButton, "Ad +50 HP");
        EnlargePanel(blacksmithPanel, 1.55f);
        EnlargePanel(tentPanel, 1.55f);
        EnlargePanel(pausePanel, 1.45f);
        SetTouchControlsVisible(WebGLInputVisibility.GameplayCanvas(1));
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private static void SetOfferLabel(Button button, string text)
    {
        if (button == null) return;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = text;
    }
#endif

    private static void EnlargePanel(GameObject panel, float factor)
    {
        if (panel != null) panel.transform.localScale *= factor;
    }

    private bool? touchPreference;

    // The Web template sends changes only while the gameplay Canvas is alive.
    [UnityEngine.Scripting.Preserve]
    public void SetTouchControlsVisible(int value)
    {
        touchPreference = value != 0;
        RefreshTouchControls();
    }

    internal void RefreshTouchControls()
    {
        // Android keeps the authored presentation. Modal panels temporarily cover the controls.
        if (!touchPreference.HasValue) return;
        bool visible = touchPreference.Value &&
            !(pausePanel != null && pausePanel.activeInHierarchy) &&
            !(blacksmithPanel != null && blacksmithPanel.activeInHierarchy) &&
            !(tentPanel != null && tentPanel.activeInHierarchy);
        var controls = transform.Find("BottomPanel");
        var selector = transform.Find("UpperPanel/Joystick");
        if (controls != null && controls.gameObject.activeSelf != visible)
        {
            if (!visible)
            {
                var stick = controls.GetComponentInChildren<JoystickController>(true);
                if (stick != null) stick.Release();
                var player = PlayerMovementController.instance;
                if (player != null)
                {
                    player.StopMoving();
                    player.StopClimbing();
                }
            }
            controls.gameObject.SetActive(visible);
        }
        if (selector != null) selector.gameObject.SetActive(visible);
    }

    internal void InitializeShop(IRewardedAdProvider provider)
    {
        AssignButtonListeners();
        ads = provider;
        ads.Initialize();
    }

    private void AssignButtonListeners()
    {
        RemoveRuntimeButtonListeners();

        BindButton(buySpearButton, BuySpear);
        BindButton(buyArrowButton, BuyArrow);
        BindButton(exchangeSpearForCoinButton, ExchangeSpearForCoin);

        BindButton(adSpearButton, GetSpearByAd);
        BindButton(adArrowButton, GetArrowByAd);
        BindButton(adCoinButton, GetCoinByAd);

        BindButton(closeButtonBlackSmith, CloseBlacksmithPanel);
        BindButton(closeButtonTent, CloseTentPanel);
        BindButton(buyHealthButton, BuyHealth);
        BindButton(adHealthButton, GetHealthByAd);
    }

    private void BindButton(Button button, UnityAction action)
    {
        if (button == null) return;

        var click = button.onClick;
        for (int i = 0; i < click.GetPersistentEventCount(); i++)
        {
            if (click.GetPersistentTarget(i) == this &&
                click.GetPersistentMethodName(i) == action.Method.Name &&
                click.GetPersistentListenerState(i) != UnityEventCallState.Off)
                return;
        }

        click.AddListener(action);
        runtimeButtonListeners.Add((click, action));
    }

    private void RemoveRuntimeButtonListeners()
    {
        foreach (var binding in runtimeButtonListeners)
            binding.click.RemoveListener(binding.action);

        runtimeButtonListeners.Clear();
    }

    private void OnDestroy()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (instance == this) WebGLInputVisibility.GameplayCanvas(0);
#endif
        RemoveRuntimeButtonListeners();
        showingReward?.EndPresentation(RewardedAdOutcome.Unavailable);
        showingReward = null;
        ads?.Dispose();
        ads = null;
    }

    public void GetHealthByAd() => ShowRewardedAd(RewardedPlacement.Health);
    public void GetSpearByAd() => ShowRewardedAd(RewardedPlacement.Spear);
    public void GetArrowByAd() => ShowRewardedAd(RewardedPlacement.Arrow);
    public void GetCoinByAd() => ShowRewardedAd(RewardedPlacement.Coin);

    private void ShowRewardedAd(RewardedPlacement placement)
    {
        var availability = showingReward != null ? RewardedAdAvailability.PresentationPending
            : ads?.GetAvailability(placement) ?? RewardedAdAvailability.Unavailable;
        if (availability != RewardedAdAvailability.Ready)
        {
            ShowAdUnavailable(availability);
            return;
        }

        if (HostLifecycle.Active && placement == RewardedPlacement.Health)
        {
            var health = PlayerHealthController.instance;
            if (health != null && health.currentHP >= health.maxHP)
            {
                SetAdStatus("Can zaten dolu.");
                return;
            }
        }

        var transaction = RewardTransaction.TryBegin(this, placement);
        if (transaction == null)
        {
            ShowAdUnavailable(GameManager.instance != null && GameManager.instance.ShowingReward != null
                ? RewardedAdAvailability.PresentationPending : RewardedAdAvailability.Unavailable);
            return;
        }

        SetAdStatus("Reklam sonucu bekleniyor.");
        showingReward = transaction;
        try
        {
            ads.Show(placement, outcome => OnRewardOutcome(transaction, placement, outcome));
        }
        catch (Exception error)
        {
            OnRewardOutcome(transaction, placement, RewardedAdOutcome.Failed);
            Debug.LogWarning($"Reward presentation failed ({error.GetType().Name}).");
        }
    }

    private void OnRewardOutcome(RewardTransaction transaction, RewardedPlacement placement, RewardedAdOutcome outcome)
    {
        if (outcome == RewardedAdOutcome.Earned)
        {
            if (HostLifecycle.Active && (this == null || instance != this)) return;
            if (transaction.TryGrant()) RefreshRewardHud(placement);
            return;
        }

        transaction.EndPresentation(outcome);
        if (this == null || showingReward != transaction) return;
        showingReward = null;

        if (outcome == RewardedAdOutcome.Unavailable) ShowAdUnavailable(RewardedAdAvailability.Unavailable);
        else if (outcome == RewardedAdOutcome.Failed && HostLifecycle.Active &&
            ads?.GetAvailability(placement) == RewardedAdAvailability.PresentationPending)
            SetAdStatus("Reklam kapan\u0131\u015f\u0131 bekleniyor. Sorun s\u00fcrerse sayfay\u0131 yenileyin.");
        else if (outcome == RewardedAdOutcome.Failed) SetAdStatus("Reklam gösterilemedi. Lütfen daha sonra tekrar deneyin.");
        else SetAdStatus(null);
    }

    private void RefreshRewardHud(RewardedPlacement placement)
    {
        try
        {
            if (placement == RewardedPlacement.Health)
            {
                var health = PlayerHealthController.instance;
                SetHealthSlider(health.currentHP, health.maxHP);
            }
            UpdateUI();
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Reward settled; HUD refresh failed ({error.GetType().Name}).");
        }
    }

    private void ShowAdUnavailable(RewardedAdAvailability availability)
    {
        Debug.Log("Rewarded ad not ready.");
        if (HostLifecycle.Active && availability == RewardedAdAvailability.TemporarilyUnavailable)
        {
            SetAdStatus("Reklam haz\u0131r de\u011fil. Daha sonra tekrar deneyin.");
            return;
        }
        SetAdStatus(availability switch
        {
            RewardedAdAvailability.Loading => "Reklam yükleniyor.",
            RewardedAdAvailability.TemporarilyUnavailable => "Reklam geçici olarak kullanılamıyor. Yeniden denenecek.",
            RewardedAdAvailability.PresentationPending => "Önceki reklamın bitişi bekleniyor.",
            _ => "Reklam şu anda kullanılamıyor."
        });
    }

    private void SetAdStatus(string message)
    {
        if (adStatusTxt != null)
        {
            adStatusTxt.text = message ?? string.Empty;
            return;
        }

        // The shipping shop prefab has no assigned status label.
        fallbackAdMessage = message;
        fallbackAdMessageUntil = Time.realtimeSinceStartupAsDouble + 5;
    }

    private void OnGUI()
    {
        if (fallbackAdMessage == null || Time.realtimeSinceStartupAsDouble >= fallbackAdMessageUntil) return;
        if (!(blacksmithPanel != null && blacksmithPanel.activeInHierarchy) &&
            !(tentPanel != null && tentPanel.activeInHierarchy)) return;

        // A repaint-only, non-interactive notice leaves the shop buttons usable.
        if (Event.current.type != EventType.Repaint) return;
        var safe = Screen.safeArea;
        float width = Mathf.Min(safe.width, 440);
#if UNITY_WEBGL && !UNITY_EDITOR
        var matrix = GUI.matrix;
        float scale = Mathf.Clamp(safe.width / 760f, 0.8f, 2.5f);
        GUIUtility.ScaleAroundPivot(Vector2.one * scale, new Vector2(safe.center.x, Screen.height - safe.yMax));
        width = Mathf.Min(safe.width / scale, 440);
#endif
        GUI.Box(new Rect(safe.center.x - width / 2, Screen.height - safe.yMax + 6, width, 34), fallbackAdMessage);
#if UNITY_WEBGL && !UNITY_EDITOR
        GUI.matrix = matrix;
#endif
    }

    public void UpdateUI()
    {
        coinTxt.text = GameManager.instance.coinCount.ToString();
        arrowTxt.text = GameManager.instance.arrowCount.ToString();
        spearTxt.text = GameManager.instance.spearCount.ToString();
    }

    public void SetHealthSlider(int currentHP, int maxHP)
    {
        healthSlider.maxValue = maxHP;
        healthSlider.value = currentHP;
    }

    public void DecreaseArrowCount()
    {
        GameManager.instance.arrowCount--;
        UpdateUI();
    }

    public void DecreaseSpearCount()
    {
        GameManager.instance.spearCount--;
        UpdateUI();
    }

    public void OpenBlacksmithPanel()
    {
        blacksmithPanel.SetActive(true);
        RefreshTouchControls();
        PlayerMovementController.instance.StopPlayer();
    }

    public void OpenPausePanel()
    {
        pausePanel.SetActive(true);
        RefreshTouchControls();
        HostLifecycle.SetMenu(true);
    }

    public void ClosePausePanel()
    {
        pausePanel.SetActive(false);
        RefreshTouchControls();
        HostLifecycle.SetMenu(false);
    }

    public void Replay()
    {
        HostLifecycle.SetMenu(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene(0);
        HostLifecycle.SetMenu(false);
    }

    public void CloseBlacksmithPanel()
    {
        if (blacksmithPanel.activeSelf) blacksmithPanel.SetActive(false);
        RefreshTouchControls();
        PlayerMovementController.instance.ResumeMovement();
    }

    public void OpenTentPanel()
    {
        tentPanel.SetActive(true);
        RefreshTouchControls();
        PlayerMovementController.instance.StopPlayer();
    }

    public void CloseTentPanel()
    {
        tentPanel.SetActive(false);
        RefreshTouchControls();
        PlayerMovementController.instance.ResumeMovement();
    }

    public void BuySpear()
    {
        if (GameManager.instance.coinCount >= 30)
        {
            GameManager.instance.coinCount -= 30;
            GameManager.instance.spearCount += 2;
            UpdateUI();
        }
    }

    public void BuyArrow()
    {
        if (GameManager.instance.coinCount >= 16)
        {
            GameManager.instance.coinCount -= 16;
            GameManager.instance.arrowCount += 2;
            UpdateUI();
        }
    }

    public void ExchangeSpearForCoin()
    {
        if (GameManager.instance.spearCount > 0)
        {
            GameManager.instance.spearCount--;
            GameManager.instance.coinCount += 10;
            UpdateUI();
        }
    }

    public void BuyHealth()
    {
        if (PlayerHealthController.instance.currentHP >= PlayerHealthController.instance.maxHP)
        {
            Debug.Log("Sağlık zaten maksimumda, satın alma işlemi yapılamaz.");
            return;
        }

        if (GameManager.instance.coinCount >= 30)
        {
            GameManager.instance.coinCount -= 30;

            int healthToAdd = Mathf.CeilToInt(PlayerHealthController.instance.maxHP * 0.2f);
            PlayerHealthController.instance.currentHP += healthToAdd;

            if (PlayerHealthController.instance.currentHP > PlayerHealthController.instance.maxHP)
            {
                PlayerHealthController.instance.currentHP = PlayerHealthController.instance.maxHP;
            }

            SetHealthSlider(PlayerHealthController.instance.currentHP, PlayerHealthController.instance.maxHP);
            UpdateUI();
        }
        else
        {
            Debug.Log("Yeterli miktarda coin yok.");
        }
    }
}
