using System.Collections.Generic;
using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace MatureTrees
{
    /// <summary>
    /// The in-game options screen (PLib). Every check in the patches reads
    /// <see cref="Current"/> at the moment it decides, so nothing here is
    /// [RestartRequired]: a change applies to the next branch the game grows.
    ///
    /// The three scope toggles stack rather than exclude each other:
    ///   Pasted   -- only trees created by a template paste (debug or sandbox).
    ///   AllTrees -- every tree of an enabled family grows new branches fully grown.
    ///   Always   -- AllTrees, plus harvested branches/fruit refill immediately.
    ///
    /// SharedConfigLocation (third ConfigFile argument) keeps the file in the
    /// game's shared mods\config\ folder, which Steam does not overwrite.
    /// The constructor IS the defaults; PLib calls it for "Reset to default".
    /// </summary>
    [ConfigFile("config.json", true, true)]
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class Options : SingletonOptions<Options>, IOptions
    {
        private const string Scope = "Which trees";
        private const string Families = "Tree families";
        private const string Diagnostics = "Diagnostics";

        [Option("Pasted trees grow in fully grown",
            "A tree created by pasting a template (debug or sandbox) has its trunk and every branch, vine or stalk the game can place grown to full maturity, once. After that it behaves like any other plant.",
            Scope), JsonProperty]
        public bool MaturePastedTrees { get; set; }

        [Option("Every tree: new branches grow in fully grown",
            "Applies to every tree of an enabled family, however it was planted. The trunk still grows at its normal speed; once it is mature, its branches, vines or stalks appear fully grown. Harvest regrowth stays at normal speed.",
            Scope), JsonProperty]
        public bool MatureAllTrees { get; set; }

        [Option("First fruit and nectar ready",
            "When a tree selected above grows in fully grown, its first harvest is ready too: Ovagro and Tower Kelp segments are born carrying ripe fruit, and a Bonbon Tree's nectar is full when its first branches appear. Once only; after that first harvest everything regrows at normal speed. Arbor needs nothing extra: a grown branch is its harvest.",
            Scope), JsonProperty]
        public bool FirstHarvestReady { get; set; }

        [Option("Every tree: instant regrowth (cheat)",
            "Everything the options above do, including a ready first harvest, plus harvested branches (Arbor, Bonbon), fruit (Ovagro, Tower Kelp) and Bonbon nectar refill about a second after harvest. Changes the game's balance.",
            Scope), JsonProperty]
        public bool AlwaysInstant { get; set; }

        [Option("Arbor Tree", "Base game.", Families), JsonProperty]
        public bool ArborTree { get; set; }

        [Option("Bonbon Tree", "Frosty Planet Pack. Ignored without the DLC.", Families), JsonProperty]
        public bool BonbonTree { get; set; }

        [Option("Ovagro Node", "Prehistoric Planet Pack. Ignored without the DLC.", Families), JsonProperty]
        public bool OvagroNode { get; set; }

        [Option("Tower Kelp", "Aquatic Planet Pack. Ignored without the DLC.", Families), JsonProperty]
        public bool TowerKelp { get; set; }

        [Option("Verbose logging", "Write one line to Player.log for every tree and branch the mod matures.", Diagnostics), JsonProperty]
        public bool VerboseLogging { get; set; }

        public Options()
        {
            MaturePastedTrees = true;
            MatureAllTrees = false;
            FirstHarvestReady = true;
            AlwaysInstant = false;
            ArborTree = true;
            BonbonTree = true;
            OvagroNode = true;
            TowerKelp = true;
            VerboseLogging = false;
        }

        /// <summary>Never null.</summary>
        public static Options Current => Instance ?? new Options();

        public bool IsEnabled(TreeFamily family)
        {
            switch (family)
            {
                case TreeFamily.Arbor: return ArborTree;
                case TreeFamily.Bonbon: return BonbonTree;
                case TreeFamily.Ovagro: return OvagroNode;
                case TreeFamily.TowerKelp: return TowerKelp;
                default: return false;
            }
        }

        /// <summary>PLib calls this after the player saves the screen.</summary>
        public void OnOptionsChanged()
        {
            Instance = POptions.ReadSettings<Options>() ?? new Options();
            Log.Info("options changed; they apply to the next branch the game grows.");
        }

        public IEnumerable<IOptionsEntry> CreateOptions() => null;
    }
}
