using System.Collections;
using UnityEngine;

public class ArrowController : MonoBehaviour
{
    
    private bool hasHit = false; // Ok bir þeye çarptý mý?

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
            receiver?.TakeDamage(BowController.instance.attackDamage);

            // Oku sapla ve yok et
            StartCoroutine(DestroyArrow());
        }
    }

    private IEnumerator DestroyArrow()
    {
        // Oku sapla
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        GetComponent<Collider2D>().enabled = false;

        // Yarým saniye bekle
        yield return new WaitForSeconds(0.5f);

        // Oku yok et
        Destroy(gameObject);
    }

    private IEnumerator AutoDestroy()
    {
        yield return new WaitForSeconds(2f);
        if (!hasHit) // Eðer herhangi bir nesneye çarpmadýysa
        {
            Destroy(gameObject);
        }
    }
}


