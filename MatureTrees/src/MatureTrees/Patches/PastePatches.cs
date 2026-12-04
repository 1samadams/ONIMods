using HarmonyLib;
using TemplateClasses;
using UnityEngine;

namespace MatureTrees.Patches
{
    /// <summary>
    /// Paste attribution. See <see cref="PasteTracker"/> for the call chain.
    /// Finalizers rather than postfixes for the "end" half, so an exception thrown
    /// inside the game's own code cannot leave a flag stuck on.
    /// </summary>
    [HarmonyPatch(typeof(StampTool), "Stamp", typeof(Vector2))]
    internal static class StampTool_Stamp
    {
        private static void Prefix() => PasteTracker.BeginStampTool();

        private static void Finalizer() => PasteTracker.EndStampTool();
    }

    [HarmonyPatch(typeof(TemplateLoader), nameof(TemplateLoader.Stamp))]
    internal static class TemplateLoader_Stamp
    {
        private static void Prefix(TemplateContainer template) => PasteTracker.OnTemplateStamp(template);
    }

    [HarmonyPatch(typeof(TemplateLoader), "BuildPhase4")]
    internal static class TemplateLoader_BuildPhase4
    {
        private static void Prefix(TemplateContainer template) => PasteTracker.BeginPhase4(template);

        private static void Finalizer() => PasteTracker.EndPhase4();
    }

    /// <summary>
    /// Every plant in a template is placed here. By the time this postfix runs the
    /// template's own amounts (Maturity etc.) have been applied.
    /// </summary>
    [HarmonyPatch(typeof(TemplateLoader), nameof(TemplateLoader.PlaceOtherEntities))]
    internal static class TemplateLoader_PlaceOtherEntities
    {
        private static void Postfix(GameObject __result)
        {
            if (!PasteTracker.InsidePaste || __result == null || !TreeFamilies.IsRoot(__result))
            {
                return;
            }

            Options o = Options.Current;
            TreeFamily family = TreeFamilies.Of(__result);
            if (!o.MaturePastedTrees || !o.IsEnabled(family))
            {
                return;
            }

            PasteTracker.Mark(__result);
            Log.Verbose(__result, "pasted; " + family + " will grow in fully grown.");

            // The entity was activated a moment ago and its OnSpawn (which starts the
            // growth state machine) has not necessarily run yet. Do the trunk write a
            // game tick later, when the plant is fully initialised.
            GameObject root = __result;
            GameScheduler.Instance?.ScheduleNextGameTick("MatureTrees.PastedRoot", _ =>
            {
                if (root != null)
                {
                    Maturity.MatureRoot(root);
                }
            });
        }
    }
}
