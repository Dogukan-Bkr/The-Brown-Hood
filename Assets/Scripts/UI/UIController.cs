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

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        InitializeShop(RewardedAdProviders.Create());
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
        if (showingReward != null || ads == null || !ads.IsReady(placement))
        {
            ShowAdUnavailable();
            return;
        }

        var transaction = RewardTransaction.TryBegin(this, placement);
        if (transaction == null)
        {
            ShowAdUnavailable();
            return;
        }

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
            if (transaction.TryGrant()) RefreshRewardHud(placement);
            return;
        }

        transaction.EndPresentation(outcome);
        if (this == null || showingReward != transaction) return;
        showingReward = null;

        if (outcome == RewardedAdOutcome.Unavailable) ShowAdUnavailable();
        else if (outcome == RewardedAdOutcome.Failed) SetAdUnavailableText();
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

    private void ShowAdUnavailable()
    {
        Debug.LogError("Rewarded ad not ready.");
        SetAdUnavailableText();
    }

    private void SetAdUnavailableText()
    {
        if (adStatusTxt != null)
            adStatusTxt.text = "Reklam yüklenmedi, lütfen daha sonra tekrar deneyin.";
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
        PlayerMovementController.instance.StopPlayer();
    }

    public void OpenPausePanel()
    {
        pausePanel.SetActive(true);
        Time.timeScale = 0;
    }

    public void ClosePausePanel()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1;
    }

    public void Replay()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene(0);
        Time.timeScale = 1;
    }

    public void CloseBlacksmithPanel()
    {
        if (blacksmithPanel.activeSelf) blacksmithPanel.SetActive(false);
        PlayerMovementController.instance.ResumeMovement();
    }

    public void OpenTentPanel()
    {
        tentPanel.SetActive(true);
        PlayerMovementController.instance.StopPlayer();
    }

    public void CloseTentPanel()
    {
        tentPanel.SetActive(false);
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
