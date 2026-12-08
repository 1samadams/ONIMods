using HarmonyLib;
using UnityEngine;

namespace MatureTrees.Patches
{
    // ======================================================================
    // Arbor Tree and Bonbon Tree: PlantBranchGrower.
    //
    // A mature trunk sits in the growingBranches state, whose SIM_4000ms update
    // (GrowBranchUpdate) calls SpawnRandomBranch() once -- one new branch at 0%
    // every four seconds. SpawnRandomBranch(growth_percentage) is also what world
    // generation calls with a non-zero growth to create pre-grown trees, so
    // passing 1 is the game's own "born mature" path: the branch is created,
    // registered with the trunk, given its maturity, then StartSM'd.
    // ======================================================================

    [HarmonyPatch(typeof(PlantBranchGrower.Instance), nameof(PlantBranchGrower.Instance.SpawnRandomBranch))]
    internal static class PlantBranchGrower_SpawnRandomBranch
    {
        private static void Prefix(PlantBranchGrower.Instance __instance, ref float growth_percentage)
        {
            if (growth_percentage < 1f && Maturity.ShouldMatureBranchesOf(__instance.gameObject))
            {
                growth_percentage = 1f;
            }
        }

        private static void Postfix(PlantBranchGrower.Instance __instance, bool __result)
        {
            if (__result && Maturity.ShouldMatureBranchesOf(__instance.gameObject))
            {
                Log.Verbose(__instance.gameObject, "grew a fully grown branch ("
                    + __instance.CurrentBranchCount + "/" + __instance.MaxBranchesAllowedAtOnce + ").");
            }
        }
    }

    /// <summary>
    /// Fill every legal branch position in one update instead of one per four
    /// seconds. Each call is the native SpawnRandomBranch, so position legality,
    /// MAX_BRANCH_COUNT and uprooting are all still the game's decision; the loop
    /// stops the moment it refuses. Bounded by the number of positions.
    /// </summary>
    [HarmonyPatch(typeof(PlantBranchGrower), nameof(PlantBranchGrower.GrowBranchUpdate))]
    internal static class PlantBranchGrower_GrowBranchUpdate
    {
        /// <summary>Branch count before the native update spawns anything.</summary>
        private static void Prefix(PlantBranchGrower.Instance smi, out int __state)
        {
            __state = smi != null ? smi.CurrentBranchCount : -1;
        }

        private static void Postfix(PlantBranchGrower.Instance smi, int __state)
        {
            if (smi == null || !Maturity.ShouldMatureBranchesOf(smi.gameObject))
            {
                return;
            }

            int guard = smi.def.BRANCH_OFFSETS?.Length ?? 0;
            while (guard-- > 0 && smi.SpawnRandomBranch())
            {
            }

            // A Bonbon's first branches, all at once: its first nectar comes with
            // them. Keyed on "had none before this update", so a tree that merely
            // replaces a lost branch is not refilled. Arbor has nothing to fill.
            if (__state == 0 && smi.CurrentBranchCount > 0
                && TreeFamilies.Of(smi.gameObject) == TreeFamily.Bonbon
                && Maturity.ShouldFillFirstHarvest(smi.gameObject))
            {
                Maturity.FillNectar(smi.gameObject);
            }

            if (smi.CurrentBranchCount >= smi.MaxBranchesAllowedAtOnce)
            {
                // Done: later replacements (a branch dug out, say) grow normally
                // unless an "every tree" mode is on.
                PasteTracker.Unmark(smi.gameObject);
            }
        }
    }

    // ======================================================================
    // Ovagro Node and Tower Kelp: chains.
    //
    // The root spawns the first segment(s); each segment spawns the next only
    // once it is itself mature (VineBranch/SeaTreeBranch CanSpawnBranch checks
    // IsGrown). Every segment, whoever spawns it, is created by a private
    // SpawnBranchOnCell(int) on the spawner's SMI. Maturing the new segment there
    // lets the chain advance one segment per native update (SIM_4000ms) without
    // creating anything the game did not decide to create.
    //
    // A pasted mark is handed down the chain so the "pasted only" mode reaches
    // every segment of a pasted plant and no segment of any other.
    // ======================================================================

    internal static class ChainSegment
    {
        public static void OnSpawned(GameObject spawner, GameObject segment)
        {
            if (segment == null || !Maturity.ShouldMatureBranchesOf(spawner))
            {
                return;
            }

            if (PasteTracker.IsMarked(spawner))
            {
                PasteTracker.Mark(segment);
            }

            IManageGrowingStates growing = segment.GetSMI<IManageGrowingStates>()
                ?? segment.GetComponent<IManageGrowingStates>();
            if (growing == null)
            {
                Log.Warn(segment, "has no growth state machine; left as spawned.");
                return;
            }

            growing.OverrideMaturityLevel(1f);
            Log.Verbose(segment, "spawned by " + Log.Describe(spawner) + ", grown in fully.");

            // First fruit, at the segment's birth only. Entering 'mature' does not
            // reset Maturity2 (only the harvest states do), so the segment's own
            // SIM_4000ms check moves it to harvestReady.
            if (Maturity.ShouldFillFirstHarvest(spawner))
            {
                Maturity.Fill(segment, Db.Get().Amounts.Maturity2, "first fruit");
            }
        }
    }

    [HarmonyPatch(typeof(VineMother.Instance), "SpawnBranchOnCell")]
    internal static class VineMother_SpawnBranchOnCell
    {
        private static void Postfix(VineMother.Instance __instance, GameObject __result)
            => ChainSegment.OnSpawned(__instance.gameObject, __result);
    }

    [HarmonyPatch(typeof(VineBranch.Instance), "SpawnBranchOnCell")]
    internal static class VineBranch_SpawnBranchOnCell
    {
        private static void Postfix(VineBranch.Instance __instance, GameObject __result)
            => ChainSegment.OnSpawned(__instance.gameObject, __result);
    }

    [HarmonyPatch(typeof(SeaTreeRoot.Instance), "SpawnBranchOnCell")]
    internal static class SeaTreeRoot_SpawnBranchOnCell
    {
        private static void Postfix(SeaTreeRoot.Instance __instance, GameObject __result)
            => ChainSegment.OnSpawned(__instance.gameObject, __result);
    }

    [HarmonyPatch(typeof(SeaTreeBranch.Instance), "SpawnBranchOnCell")]
    internal static class SeaTreeBranch_SpawnBranchOnCell
    {
        private static void Postfix(SeaTreeBranch.Instance __instance, GameObject __result)
            => ChainSegment.OnSpawned(__instance.gameObject, __result);
    }
}
