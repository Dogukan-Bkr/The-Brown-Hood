using System.Collections;
using UnityEngine;

public class SpearProjectile : MonoBehaviour
{
    [SerializeField] private int damage = 5; // Mýzraðýn vereceði hasar
    [SerializeField] private float afterHitDestroy = 0.5f;
    [SerializeField] private float autoDestroy = 2f;
    private bool hasHit = false; // Mýzrak bir þeye çarptý mý?

    private void Start()
    {
        // Eðer hiçbir þeye çarpmazsa 2 saniye sonra kendini yok et
        StartCoroutine(AutoDestroy());
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return; // Zaten çarpmýþsa tekrar çalýþtýrma
        var receiver = MeleeHits.Resolve(collision);
        if (receiver != null || MeleeHits.IsTarget(collision.gameObject))
        {
            hasHit = true;

            // Hasar ver
            receiver?.TakeDamage(damage);

            // Mýzraðý sapla ve yok et
            StartCoroutine(DestroySpear());
        }
    }

    private IEnumerator DestroySpear()
    {
        // Mýzraðý sapla
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        GetComponent<Collider2D>().enabled = false;

        // Yarým saniye bekle
        yield return new WaitForSeconds(afterHitDestroy);

        // Mýzraðý yok et
        Destroy(gameObject);
    }

    private IEnumerator AutoDestroy()
    {
        yield return new WaitForSeconds(autoDestroy);
        if (!hasHit) // Eðer herhangi bir nesneye çarpmadýysa
        {
            Destroy(gameObject);
        }
    }
}



