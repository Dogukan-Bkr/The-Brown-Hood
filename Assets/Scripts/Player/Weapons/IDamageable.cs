using System.Collections.Generic;
using UnityEngine;

public interface IDamageable
{
    void TakeDamage(int damage);
}

internal sealed class MeleeHits
{
    private readonly HashSet<IDamageable> targets = new();

    internal static bool IsTarget(GameObject target) =>
        target.CompareTag("EnemySpider") || target.CompareTag("Bat") || target.CompareTag("Bee") ||
        target.CompareTag("Boar") || target.CompareTag("Object");

    // An untagged child hurtbox inherits its nearest receiver's target tag.
    internal static IDamageable Resolve(Collider2D collider)
    {
        if (collider == null || !collider.gameObject.activeInHierarchy) return null;
        var receiver = collider.GetComponentInParent<IDamageable>();
        if (receiver is Component owner && owner.gameObject.activeInHierarchy &&
            (IsTarget(collider.gameObject) || (collider.CompareTag("Untagged") && IsTarget(owner.gameObject))))
            return receiver;
        return null;
    }

    internal void Apply(IDamageable receiver, int damage)
    {
        if (receiver is Component owner && owner != null && owner.gameObject.activeInHierarchy && targets.Add(receiver))
            receiver.TakeDamage(damage);
    }

    internal void Clear() => targets.Clear();
}
