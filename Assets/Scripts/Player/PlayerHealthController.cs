using UnityEngine;
using TMPro;

public class PlayerHealthController : MonoBehaviour
{
    public static PlayerHealthController instance;
    private bool respawning;
    public int maxHP, currentHP;

    [Header("Damage Display")]
    [SerializeField] private GameObject damageTextPrefab; // Hasar metni prefabý
    [SerializeField] private Transform damageTextPosition; // Hasar metninin çýkacaðý nokta
    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        // Oyunun baþlangýç noktasý kaydedilmemiþse, oyuncunun konumunu kaydet
        if (GameManager.instance != null)
        {
            if (GameManager.instance.startPosition == Vector3.zero)
            {
                GameManager.instance.startPosition = transform.position;
                GameManager.instance.startHP = maxHP;
            }

            // Eðer checkpoint kaydedilmiþse oradan baþlat, yoksa baþlangýç noktasýndan baþlat
            if (GameManager.instance.lastCheckPointPos != Vector3.zero)
            {
                transform.position = GameManager.instance.lastCheckPointPos;
                currentHP = GameManager.instance.lastCheckPointHP; // Checkpoint'teki can
            }
            else
            {
                transform.position = GameManager.instance.startPosition;
                currentHP = GameManager.instance.startHP; // Baþlangýçtaki can
            }
        }
        if (UIController.instance != null)
        {
            UIController.instance.SetHealthSlider(currentHP, maxHP);  // UI'yi güncelle
        }
    }

    public void TakeDamage(int damage)
    {
        if (respawning) return;
        currentHP -= damage;
        if (currentHP <= 0) Respawn(damage);
        else ReportDamage(damage);
    }

    private void ReportDamage(int damage)
    {
        Debug.Log("Player took damage: " + damage);
        if (UIController.instance != null) UIController.instance.SetHealthSlider(currentHP, maxHP);
        ShowDamageText(damage);
        AudioManager.instance?.PlayAudio(3);
    }

    private void ShowDamageText(int damage)
    {
        if (damageTextPrefab != null && damageTextPosition != null)
        {
            GameObject damageText = Instantiate(damageTextPrefab, damageTextPosition.position, Quaternion.identity);
            damageText.transform.SetParent(null);

            TextMeshPro textMesh = damageText.GetComponent<TextMeshPro>();
            if (textMesh != null)
            {
                textMesh.text = damage.ToString();
            }

            Destroy(damageText, 1f);
        }
    }

    public void Die() => Respawn(null);

    private void Respawn(int? lethalDamage)
    {
        if (respawning) return;
        respawning = true;
        var movement = GetComponent<PlayerMovementController>();
        var hitPosition = transform.position;
        try
        {
            try
            {
                if (movement != null) movement.BeginDeath(hitPosition);
                if (lethalDamage.HasValue) ReportDamage(lethalDamage.Value);
            }
            finally
            {
                RestoreCheckpoint();
            }
        }
        finally
        {
            if (movement != null) movement.EndDeath();
            respawning = false;
        }
    }

    private void RestoreCheckpoint()
    {
        if (GameManager.instance.lastCheckPointPos != Vector3.zero)
        {
            // Checkpoint'e ýþýnla ve checkpoint'teki caný ver
            transform.position = GameManager.instance.lastCheckPointPos;
            currentHP = GameManager.instance.lastCheckPointHP;
        }
        else
        {
            // Hiç checkpoint alýnmadýysa baþlangýç noktasýna dön
            transform.position = GameManager.instance.startPosition;
            currentHP = GameManager.instance.startHP;
        }

        if (UIController.instance != null) UIController.instance.SetHealthSlider(currentHP, maxHP);  // UI'yi güncelle
    }

    public void GetHeal()
    {
        if (currentHP > maxHP)
        {
            currentHP = maxHP;
        }
        UIController.instance.SetHealthSlider(currentHP, maxHP); // UI'yi güncelle
        AudioManager.instance?.PlayAudio(4);
    }
}
