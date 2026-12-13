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
        var manager = GameManager.instance;
        if (manager != null && manager.startPosition == Vector3.zero)
        {
            manager.startPosition = transform.position;
            manager.startHP = maxHP;
        }
        RestoreCheckpoint();
    }

    public void TakeDamage(int damage)
    {
        if (HostLifecycle.Paused || respawning) return;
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
        var manager = GameManager.instance;
        if (manager != null)
        {
            var spawn = manager.GetRespawnPoint();
            transform.position = spawn.position;
            currentHP = spawn.hp;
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
