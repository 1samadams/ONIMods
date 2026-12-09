using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace GrowLights
{
    /// <summary>
    /// Entry point. Order matters: PLib first; then the options, which feed the
    /// BuildingDefs and so must be read before the game builds its prefabs; then
    /// the strings, or the buildings show as MISSING.STRINGS; then PatchAll.
    /// </summary>
    public sealed class GrowLightsMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(Options));
            Options.Load();

            foreach (GrowLight light in GrowLightCatalog.All)
            {
                string root = "STRINGS.BUILDINGS.PREFABS." + light.Id.ToUpperInvariant();
                Strings.Add(root + ".NAME", light.Name);
                Strings.Add(root + ".DESC", light.Description);
                Strings.Add(root + ".EFFECT", light.Effect);
            }

            base.OnLoad(harmony);

            foreach (GrowLight light in GrowLightCatalog.All)
            {
                Options.Tuned t = Options.Current.For(light);
                Log.Info(light.Name + ": " + (t.Enabled ? "on" : "off") + ", " + t.Watts + " W, " + t.Lux + " lux, range "
                    + t.Range + ", " + t.HeatKilowatts + " kDTU/s");
            }
        }
    }

    internal static class Log
    {
        public static void Info(string message) => UnityEngine.Debug.Log("[GrowLights] " + message);
        public static void Warn(string message) => UnityEngine.Debug.LogWarning("[GrowLights] " + message);
    }
}
