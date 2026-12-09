using HarmonyLib;

namespace GrowLights.Patches
{
    /// <summary>
    /// Build menu and research tree. A PREFIX on LoadGeneratedBuildings, as in
    /// Lumen: BuildingDef.PostProcess -> TechItems.AddTechItem returns null unless
    /// the ID is already on a tech when the building registers, so the tech entry
    /// must exist before registration, and this prefix is ordered by construction.
    /// </summary>
    [HarmonyPatch(typeof(GeneratedBuildings), "LoadGeneratedBuildings")]
    internal static class LoadGeneratedBuildingsPatch
    {
        private static void Prefix()
        {
            Tech tech = Db.Get().Techs.TryGet(GrowLightCatalog.TechId);
            if (tech == null)
            {
                Log.Warn("research node '" + GrowLightCatalog.TechId + "' not found; the lights cannot be researched.");
                return;
            }

            foreach (GrowLight light in GrowLightCatalog.All)
            {
                if (!Options.Current.For(light).Enabled)
                {
                    Log.Info(light.Id + " is switched off in the options; not adding it to the build menu.");
                    continue;
                }

                ModUtil.AddBuildingToPlanScreen(GrowLightCatalog.PlanCategory, light.Id, GrowLightCatalog.PlanSubcategory);
                tech.AddUnlockedItemIDs(light.Id);
            }
        }
    }
}
