using System.Collections.Generic;
using Newtonsoft.Json;
using PeterHan.PLib.Options;
using UnityEngine;

namespace GrowLights
{
    /// <summary>
    /// The in-game options screen (PLib): one section per light.
    ///
    /// Every option is [RestartRequired] because every one is baked into a prefab
    /// while the game builds them, once per process: Enabled decides whether the
    /// building is reachable, power and heat go into the BuildingDef, and lux and
    /// range into the Light2D and the placement preview.
    ///
    /// SharedConfigLocation (third ConfigFile argument) keeps the file in the
    /// game's shared mods\config\ folder, which Steam does not overwrite. The
    /// constructor IS the defaults (PLib calls it for "Reset to default"), copied
    /// from <see cref="GrowLightCatalog"/> so each number lives in one place.
    /// </summary>
    [ConfigFile("config.json", true, true)]
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class Options : SingletonOptions<Options>, IOptions
    {
        internal const float MinWatts = 1f, MaxWatts = 2000f;
        internal const float MinLux = 1000f, MaxLux = 100000f;
        internal const float MinRange = 1f, MaxRange = 16f;
        internal const float MinHeat = 0f, MaxHeat = 10f;

        private const string EnabledTip = "Off hides it from the build menu and the research tree. Copies already built keep working.";
        private const string WattsTip = "Power drawn while lit.";
        private const string LuxTip = "Brightness at the lamp. Gas Grass needs 10,000 lux to grow, and Bonbon Trees grow fastest at 10,000. Light dims with distance, so the far end of the beam gets less.";
        private const string RangeTip = "How far the light reaches, in tiles.";
        private const string HeatTip = "Heat given off while lit, in kDTU/s.";

        private const string Lamp = "Grow Lamp";
        private const string Bulb = "Grow Bulb";

        [RestartRequired, Option("Enabled", EnabledTip, Lamp), JsonProperty]
        public bool GrowLampEnabled { get; set; }

        [RestartRequired, Option("Power (W)", WattsTip, Lamp, Format = "F0"), Limit(MinWatts, MaxWatts), JsonProperty]
        public float GrowLampWatts { get; set; }

        [RestartRequired, Option("Brightness (lux)", LuxTip, Lamp, Format = "F0"), Limit(MinLux, MaxLux), JsonProperty]
        public float GrowLampLux { get; set; }

        [RestartRequired, Option("Range (tiles)", RangeTip, Lamp, Format = "F0"), Limit(MinRange, MaxRange), JsonProperty]
        public float GrowLampRange { get; set; }

        [RestartRequired, Option("Heat (kDTU/s)", HeatTip, Lamp, Format = "F2"), Limit(MinHeat, MaxHeat), JsonProperty]
        public float GrowLampHeat { get; set; }

        [RestartRequired, Option("Enabled", EnabledTip, Bulb), JsonProperty]
        public bool GrowBulbEnabled { get; set; }

        [RestartRequired, Option("Power (W)", WattsTip, Bulb, Format = "F0"), Limit(MinWatts, MaxWatts), JsonProperty]
        public float GrowBulbWatts { get; set; }

        [RestartRequired, Option("Brightness (lux)", LuxTip, Bulb, Format = "F0"), Limit(MinLux, MaxLux), JsonProperty]
        public float GrowBulbLux { get; set; }

        [RestartRequired, Option("Range (tiles)", RangeTip, Bulb, Format = "F0"), Limit(MinRange, MaxRange), JsonProperty]
        public float GrowBulbRange { get; set; }

        [RestartRequired, Option("Heat (kDTU/s)", HeatTip, Bulb, Format = "F2"), Limit(MinHeat, MaxHeat), JsonProperty]
        public float GrowBulbHeat { get; set; }

        public Options()
        {
            GrowLight lamp = GrowLightCatalog.GrowLamp;
            GrowLampEnabled = true;
            GrowLampWatts = lamp.Watts;
            GrowLampLux = lamp.Lux;
            GrowLampRange = lamp.Range;
            GrowLampHeat = lamp.HeatKilowatts;

            GrowLight bulb = GrowLightCatalog.GrowBulb;
            GrowBulbEnabled = true;
            GrowBulbWatts = bulb.Watts;
            GrowBulbLux = bulb.Lux;
            GrowBulbRange = bulb.Range;
            GrowBulbHeat = bulb.HeatKilowatts;
        }

        /// <summary>
        /// Read once at load (see <see cref="GrowLightsMod"/>); everything after asks
        /// this. Clamped here too, so a hand-edited file cannot pass the limits.
        /// </summary>
        public static Options Current { get; private set; } = new Options();

        internal static void Load()
        {
            Options o = POptions.ReadSettings<Options>() ?? new Options();
            o.GrowLampWatts = Mathf.Clamp(o.GrowLampWatts, MinWatts, MaxWatts);
            o.GrowLampLux = Mathf.Clamp(o.GrowLampLux, MinLux, MaxLux);
            o.GrowLampRange = Mathf.Clamp(o.GrowLampRange, MinRange, MaxRange);
            o.GrowLampHeat = Mathf.Clamp(o.GrowLampHeat, MinHeat, MaxHeat);
            o.GrowBulbWatts = Mathf.Clamp(o.GrowBulbWatts, MinWatts, MaxWatts);
            o.GrowBulbLux = Mathf.Clamp(o.GrowBulbLux, MinLux, MaxLux);
            o.GrowBulbRange = Mathf.Clamp(o.GrowBulbRange, MinRange, MaxRange);
            o.GrowBulbHeat = Mathf.Clamp(o.GrowBulbHeat, MinHeat, MaxHeat);
            Current = o;
        }

        /// <summary>The effective values for one light.</summary>
        public Tuned For(GrowLight light)
        {
            bool lamp = light == GrowLightCatalog.GrowLamp;
            return new Tuned
            {
                Enabled = lamp ? GrowLampEnabled : GrowBulbEnabled,
                Watts = lamp ? GrowLampWatts : GrowBulbWatts,
                Lux = Mathf.RoundToInt(lamp ? GrowLampLux : GrowBulbLux),
                Range = Mathf.Round(lamp ? GrowLampRange : GrowBulbRange),
                HeatKilowatts = lamp ? GrowLampHeat : GrowBulbHeat,
            };
        }

        public struct Tuned
        {
            public bool Enabled;
            public float Watts;
            public int Lux;
            public float Range;
            public float HeatKilowatts;
        }

        public IEnumerable<IOptionsEntry> CreateOptions() => null;

        public void OnOptionsChanged() { }
    }
}
