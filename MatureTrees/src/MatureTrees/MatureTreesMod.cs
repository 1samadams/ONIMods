using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace MatureTrees
{
    /// <summary>
    /// Entry point. PLib first (everything else depends on it), then the options
    /// registration that puts the gear icon in the Mods menu. No patch gates itself
    /// through Prepare(): every patch is always applied and asks
    /// <see cref="Options.Current"/> at the moment it decides, so option changes
    /// apply without a restart.
    /// </summary>
    public sealed class MatureTreesMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(Options));

            base.OnLoad(harmony);

            Options o = Options.Current;
            Log.Info("loaded. pasted=" + o.MaturePastedTrees + " allTrees=" + o.MatureAllTrees
                + " instantRegrowth=" + o.AlwaysInstant
                + " families: arbor=" + o.ArborTree + " bonbon=" + o.BonbonTree
                + " ovagro=" + o.OvagroNode + " towerKelp=" + o.TowerKelp
                + " (settings: " + POptions.GetConfigFilePath(typeof(Options)) + ")");
        }
    }
}
