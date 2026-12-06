using System;
using UnityEngine;

// One object per presentation. Providers report outcomes on Unity's main thread.
internal sealed class RewardTransaction
{
    private readonly UnityEngine.Object presenter;
    private readonly GameManager resources;
    private readonly object session;
    private readonly RewardedPlacement placement;
    private readonly PlayerHealthController health;
    private bool earnedHandled;
    private RewardedAdOutcome? end;

    private RewardTransaction(UnityEngine.Object presenter, GameManager resources, RewardedPlacement placement)
    {
        this.presenter = presenter;
        this.resources = resources;
        this.placement = placement;
        session = resources.RewardSession;
        if (placement == RewardedPlacement.Health) health = PlayerHealthController.instance;
    }

    internal static RewardTransaction TryBegin(UnityEngine.Object presenter, RewardedPlacement placement)
    {
        var owner = GameManager.instance;
        if (presenter == null || owner == null ||
            (owner.ShowingReward != null && owner.ShowingReward.presenter != null) ||
            (placement == RewardedPlacement.Health && PlayerHealthController.instance == null))
            return null;

        var transaction = new RewardTransaction(presenter, owner, placement);
        owner.ShowingReward = transaction;
        return transaction;
    }

    internal void EndPresentation(RewardedAdOutcome outcome)
    {
        // Failure vetoes a later earn. A repeated close cannot undo that veto.
        if (end == null || outcome == RewardedAdOutcome.Failed || outcome == RewardedAdOutcome.Unavailable)
            end = outcome;
        if (resources != null && resources.ShowingReward == this)
            resources.ShowingReward = null;
    }

    internal bool TryGrant()
    {
        if (earnedHandled || end == RewardedAdOutcome.Failed || end == RewardedAdOutcome.Unavailable)
            return false;

        // Settle before touching a balance or calling any HUD code, including on re-entry.
        earnedHandled = true;
        if (presenter == null || resources == null || resources != GameManager.instance ||
            resources.RewardSession != session)
            return false;

        try
        {
            checked
            {
                switch (placement)
                {
                    case RewardedPlacement.Coin: resources.coinCount += 25; break;
                    case RewardedPlacement.Spear: resources.spearCount += 3; break;
                    case RewardedPlacement.Arrow: resources.arrowCount += 5; break;
                    case RewardedPlacement.Health:
                        if (health == null || health != PlayerHealthController.instance) return false;
                        if (health.currentHP < health.maxHP)
                            health.currentHP = (int)Math.Min((long)health.currentHP + 50, health.maxHP);
                        break;
                    default: throw new ArgumentOutOfRangeException(nameof(placement));
                }
            }
            return true;
        }
        catch (OverflowException)
        {
            Debug.LogWarning($"Reward skipped: {placement} balance would overflow.");
            return false;
        }
    }
}
