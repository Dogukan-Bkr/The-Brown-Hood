using System.Collections;
using UnityEngine;

public class SwordController : MonoBehaviour
{
    public static SwordController instance;
    [SerializeField] private GameObject attackPoint;
    [SerializeField] private float radius = 0.5f;
    [SerializeField] private Animator swordAnim;
    [SerializeField] private SpriteRenderer swordSprite;
    [SerializeField] private GameObject swordPlayer;
    [SerializeField] public int damage = 20; // Varsayýlan hasar deðeri
    private readonly MeleeHits hits = new();
    private Coroutine recovery;
    private bool isDashing = false; // Þu an dash yapýlýyor mu?
    public bool isAttacking = false; // Saldýrý durumu
    private bool isButtonPressed = false; // Butona basýldýðýný kontrol etmek için
    private int comboCounter = 0;
    private float lastClickTime;
    private float comboDelay = 0.3f; // Maksimum 1 saniye içinde kombo devam edebilir

    private void Awake()
    {
        instance = this;
    }

    public void SwordAttack()
    {
        if (PlayerMovementController.InputBlocked) return;
        // Sadece butona basýlmýþsa saldýrýyý tetikle
        if (isDashing || isAttacking || !isButtonPressed) return;

        isButtonPressed = false;  // Saldýrý bir kez yapýldýktan sonra buton tekrar kullanýlabilir
        hits.Clear();
        isAttacking = true;
        PlayerMovementController.instance.StopPlayer(); // Karakteri durdur
        float currentTime = Time.time;
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.transform.position, radius);
        for (int i = 0; i < hitEnemies.Length; i++)
        {
            if (!isAttacking) return;
            hits.Apply(MeleeHits.Resolve(hitEnemies[i]), damage);
        }

        // Eðer zaman farký belirlenen süreden büyükse, komboyu sýfýrla
        if (!isAttacking) return;
        if (currentTime - lastClickTime > comboDelay)
        {
            comboCounter = 0;
        }

        // Kombo sayacýný arttýr
        comboCounter++;

        // Saldýrý animasyonlarýný sýrayla tetikle
        if (comboCounter == 1)
        {
            swordAnim.SetTrigger("Attack1");
            AudioManager.instance?.PlayAudio(6); //saldýrý sesi
        }
        else if (comboCounter == 2)
        {
            swordAnim.SetTrigger("Attack2");
            AudioManager.instance?.PlayAudio(6); 
        }
        else if (comboCounter >= 3)
        {
            comboCounter = 0; // Kombo tamamlandýðýnda sýfýrla
        }

        lastClickTime = currentTime; // Son týklama zamanýný güncelle
        if (isAttacking) recovery = StartCoroutine(ResetAttackState());
    }

    internal void ClearPress() => isButtonPressed = false;

    public void OnAttackButtonPressed()
    {
        if (PlayerMovementController.AttackBlocked) return;
        // Butona basýldýðýnda saldýrý tetiklensin
        isButtonPressed = true;
    }

    private IEnumerator ResetAttackState()
    {
        float cooldownTime = 0.15f; // Varsayýlan saldýrý bekleme süresi

        if (comboCounter >= 2)
        {
            cooldownTime = 0.25f; // 2 saldýrý sonrasý bekleme süresi
        }

        yield return new WaitForSeconds(cooldownTime); // Bekleme süresi
        hits.Clear();
        recovery = null;
        isAttacking = false;
        PlayerMovementController.instance.ResumeMovement(); // Karakterin hareketini yeniden baþlat
    }

    public int DetermineDamage(Collider2D enemy) => MeleeHits.IsTarget(enemy.gameObject) ? damage : 0;

    private void OnDisable() => CancelAttack();

    internal void CancelAttack()
    {
        if (recovery != null) StopCoroutine(recovery);
        recovery = null;
        hits.Clear();
        isButtonPressed = false;
        bool wasAttacking = isAttacking;
        isAttacking = false;
        if (wasAttacking && !PlayerMovementController.InputBlocked && PlayerMovementController.instance != null &&
            PlayerMovementController.instance.gameObject.activeInHierarchy)
            PlayerMovementController.instance.ResumeMovement();
    }

    internal void HitFromTrigger(IDamageable target)
    {
        if (isAttacking) hits.Apply(target, damage);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(attackPoint.transform.position, new Vector3(radius * 2, radius * 2, 0));
    }
}
