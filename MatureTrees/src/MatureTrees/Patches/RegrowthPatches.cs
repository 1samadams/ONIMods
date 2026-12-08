using HarmonyLib;

namespace MatureTrees.Patches
{
    // "Every tree: instant regrowth (cheat)" only. Each of these is the native
    // method that zeroes the harvested thing; the refill is scheduled a second of
    // game time later so the harvest state machine finishes its own transition
    // first. All are no-ops unless that option is on.

    /// <summary>Arbor branches: the generic Growing component, reset on Harvest.</summary>
    [HarmonyPatch(typeof(Growing), nameof(Growing.ResetGrowth))]
    internal static class Growing_ResetGrowth
    {
        private static void Postfix(Growing __instance)
        {
            if (Maturity.ShouldRefillAfterHarvest(__instance.gameObject))
            {
                Maturity.RefillSoon(__instance.gameObject, Db.Get().Amounts.Maturity, "branch");
            }
        }
    }

    /// <summary>Bonbon branches carry their own growth SMI instead of Growing.</summary>
    [HarmonyPatch(typeof(SpaceTreeBranch.Instance), nameof(SpaceTreeBranch.Instance.ResetGrowth))]
    internal static class SpaceTreeBranch_ResetGrowth
    {
        private static void Postfix(SpaceTreeBranch.Instance __instance)
        {
            if (Maturity.ShouldRefillAfterHarvest(__instance.gameObject))
            {
                Maturity.RefillSoon(__instance.gameObject, Db.Get().Amounts.Maturity, "branch");
            }
        }
    }

    /// <summary>
    /// Bonbon nectar lives in the trunk's storage, not on the branches. Its state
    /// machine leaves harvest through harvestCompleted, whose only Enter is this
    /// method, whether a farmer emptied it or a pipe drew from it.
    /// </summary>
    [HarmonyPatch(typeof(SpaceTreePlant), nameof(SpaceTreePlant.UnsetReadyToHarvest))]
    internal static class SpaceTreePlant_UnsetReadyToHarvest
    {
        private static void Postfix(SpaceTreePlant.Instance smi)
        {
            if (smi != null && Maturity.ShouldRefillNectar(smi.gameObject))
            {
                Maturity.FillNectarSoon(smi.gameObject);
            }
        }
    }

    /// <summary>Ovagro: segments stay grown; their fruit (Maturity2) is what is harvested.</summary>
    [HarmonyPatch(typeof(VineBranch.Instance), nameof(VineBranch.Instance.ResetFruitGrowProgress))]
    internal static class VineBranch_ResetFruitGrowProgress
    {
        private static void Postfix(VineBranch.Instance __instance)
        {
            if (Maturity.ShouldRefillAfterHarvest(__instance.gameObject))
            {
                Maturity.RefillSoon(__instance.gameObject, Db.Get().Amounts.Maturity2, "fruit");
            }
        }
    }

    /// <summary>Tower Kelp: same shape as Ovagro.</summary>
    [HarmonyPatch(typeof(SeaTreeBranch.Instance), nameof(SeaTreeBranch.Instance.ResetFruitGrowProgress))]
    internal static class SeaTreeBranch_ResetFruitGrowProgress
    {
        private static void Postfix(SeaTreeBranch.Instance __instance)
        {
            if (Maturity.ShouldRefillAfterHarvest(__instance.gameObject))
            {
                Maturity.RefillSoon(__instance.gameObject, Db.Get().Amounts.Maturity2, "fruit");
            }
        }
    }
}
