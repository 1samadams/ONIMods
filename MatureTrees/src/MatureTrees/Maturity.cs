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

        /// <summary>
        /// Whether something <paramref name="spawner"/> is growing in fully grown
        /// should also arrive with its first harvest ready (fruit or nectar).
        /// Only ever asked at the moment of that first growth, so it fills once.
        /// </summary>
        public static bool ShouldFillFirstHarvest(GameObject spawner)
        {
            Options o = Options.Current;
            return (o.FirstHarvestReady || o.AlwaysInstant) && ShouldMatureBranchesOf(spawner);
        }

        /// <summary>Instant regrowth for a Bonbon trunk's nectar.</summary>
        public static bool ShouldRefillNectar(GameObject trunk)
        {
            Options o = Options.Current;
            return o.AlwaysInstant && o.IsEnabled(TreeFamily.Bonbon) && TreeFamilies.Of(trunk) == TreeFamily.Bonbon;
        }

        /// <summary>
        /// Tops a Bonbon trunk's nectar storage up to capacity, the way its own
        /// production does (SpaceTreePlant.Instance.ProduceUpdate): same element,
        /// same temperature rule, same AddLiquid call. The trunk's own
        /// OnStorageChange handler then raises Fullness and the state machine moves
        /// to harvest by itself, now or on entering production.
        /// </summary>
        public static void FillNectar(GameObject trunk)
        {
            if (trunk == null)
            {
                return;
            }

            SpaceTreePlant.Instance smi = trunk.GetSMI<SpaceTreePlant.Instance>();
            Storage storage = trunk.GetComponent<Storage>();
            PrimaryElement pe = trunk.GetComponent<PrimaryElement>();
            if (smi == null || storage == null || pe == null || smi.def.productElement == null)
            {
                return;
            }

            float mass = storage.RemainingCapacity();
            if (mass <= 0f)
            {
                return;
            }

            Element product = smi.def.productElement;
            // Native constant: ProduceUpdate keeps the liquid 8 K above its freezing point.
            float temperature = Mathf.Max(pe.Temperature, product.lowTemp + 8f);
            storage.AddLiquid(product.id, mass, temperature, byte.MaxValue, 0);
            Log.Verbose(trunk, "nectar filled (+" + mass.ToString("0.##") + " kg).");
        }

        public static void FillNectarSoon(GameObject trunk)
        {
            if (GameScheduler.Instance == null)
            {
                return;
            }

            GameScheduler.Instance.Schedule("MatureTrees.Nectar", 1f, _ =>
            {
                if (trunk != null)
                {
                    FillNectar(trunk);
                }
            });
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
