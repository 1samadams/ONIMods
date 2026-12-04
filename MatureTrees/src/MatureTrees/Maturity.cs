using Klei.AI;
using UnityEngine;

namespace MatureTrees
{
    /// <summary>
    /// The decision ("should this spawner's new branch be born mature?") and the
    /// few writes the mod makes. Every write goes through the game's own setter
    /// (AmountInstance.SetValue / OverrideMaturityLevel) against the entity's
    /// runtime maximum; no maturity value is hardcoded anywhere.
    /// </summary>
    public static class Maturity
    {
        /// <summary>
        /// Whether a branch/segment about to be grown by <paramref name="spawner"/>
        /// (a trunk, root, or the previous segment of a chain) should be born fully
        /// grown under the current options.
        /// </summary>
        public static bool ShouldMatureBranchesOf(GameObject spawner)
        {
            Options o = Options.Current;
            TreeFamily family = TreeFamilies.Of(spawner);
            if (family == TreeFamily.None || !o.IsEnabled(family))
            {
                return false;
            }

            if (o.MatureAllTrees || o.AlwaysInstant)
            {
                return true;
            }

            return o.MaturePastedTrees && PasteTracker.IsMarked(spawner);
        }

        public static bool ShouldRefillAfterHarvest(GameObject branch)
        {
            Options o = Options.Current;
            if (!o.AlwaysInstant)
            {
                return false;
            }

            TreeFamily family = TreeFamilies.Of(branch);
            return family != TreeFamily.None && o.IsEnabled(family) && !TreeFamilies.IsRoot(branch);
        }

        /// <summary>
        /// Brings a pasted trunk/root to full maturity if the template left it
        /// short. Templates usually carry Maturity at its max already, in which case
        /// this does nothing.
        /// </summary>
        public static void MatureRoot(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            IManageGrowingStates growing = root.GetComponent<IManageGrowingStates>()
                ?? root.GetSMI<IManageGrowingStates>();
            if (growing == null)
            {
                Log.Warn(root, "has no growth component; trunk left as pasted.");
                return;
            }

            float before = growing.PercentGrown();
            if (float.IsNaN(before) || before >= 1f)
            {
                return;
            }

            growing.OverrideMaturityLevel(1f);
            Log.Verbose(root, "trunk matured from " + (before * 100f).ToString("F0") + "%.");
        }

        /// <summary>Sets an amount (Maturity or Maturity2) to its runtime max.</summary>
        public static void Fill(GameObject go, Amount amount, string what)
        {
            if (go == null || amount == null)
            {
                return;
            }

            AmountInstance instance = go.GetAmounts()?.Get(amount);
            if (instance == null)
            {
                return;
            }

            float max = instance.GetMax();
            if (float.IsNaN(max) || float.IsInfinity(max) || max <= 0f || instance.value >= max)
            {
                return;
            }

            instance.SetValue(max);
            Log.Verbose(go, what + " refilled to " + max.ToString("0.###") + ".");
        }

        /// <summary>
        /// Refill after harvest, a second later so the harvest state machine has
        /// finished resetting before it is undone. GameScheduler runs on game time,
        /// so nothing happens while paused.
        /// </summary>
        public static void RefillSoon(GameObject go, Amount amount, string what)
        {
            if (GameScheduler.Instance == null)
            {
                return;
            }

            GameScheduler.Instance.Schedule("MatureTrees.Refill", 1f, _ =>
            {
                if (go != null)
                {
                    Fill(go, amount, what);
                }
            });
        }
    }
}
