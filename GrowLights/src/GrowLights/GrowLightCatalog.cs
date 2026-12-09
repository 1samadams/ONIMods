using TUNING;
using UnityEngine;

namespace GrowLights
{
    /// <summary>
    /// The two lights, as data. Every number not chosen for balance is copied from
    /// the vanilla building it imitates, read out of the game assembly at build
    /// 764025 (MercuryCeilingLightConfig, CeilingLightConfig, TUNING.LIGHT2D).
    ///
    /// The brightness target is 10,000 lux: GasGrassConfig sets MinLightLux to
    /// 10000, and SpaceTreeConfig.OPTIMAL_LUX (Bonbon) is 10000. Defaults are the
    /// lowest lux that keeps every cell of the default beam at or above that, given
    /// LightGridManager's stepped falloff, intensity / max(1, round(rate * dist)):
    ///
    ///   Grow Lamp, rate 0.4, range 8: worst divisor round(3.2) = 3 -> 30000 / 3 = 10000
    ///   Grow Bulb, rate 0.5, range 4: worst divisor round(2.0) = 2 -> 20000 / 2 = 10000
    ///
    /// Power sits between the two vanilla bright lights: the Mercury Ceiling Light
    /// (60 W, but needs piped mercury, Frosty Planet Pack only) and the Sun Lamp
    /// (960 W, 4 kW of heat plus 1 kW exhaust).
    /// </summary>
    public static class GrowLightCatalog
    {
        /// <summary>The Sun Lamp's research node (Database.Techs).</summary>
        public const string TechId = "GlassFurnishings";

        /// <summary>Where every vanilla light sits (TUNING.BUILDINGS.PLANORDER).</summary>
        public const string PlanCategory = "Furniture";
        public const string PlanSubcategory = "lights";

        /// <summary>
        /// Electric blue, applied to the housing. A multiply tint over Klei's art, so
        /// it is kept light enough not to turn the sprite muddy.
        /// </summary>
        public static readonly Color32 HousingTint = new Color32(110, 200, 255, 255);

        /// <summary>Electric blue for the emitted light. Colour does not affect plants.</summary>
        public static readonly Color LightColour = new Color(0.30f, 0.75f, 1.00f, 1f);

        public static readonly GrowLight GrowLamp = new GrowLight
        {
            Id = "GrowLightsGrowLamp",
            Name = "Grow Lamp",
            Description = "A wide ceiling lamp bright enough for the most light-hungry crops, running on power alone.",
            Effect = "Bathes a 3-tile-wide column below it in bright light, enough for Gas Grass and Bonbon Trees across the whole beam.",
            Width = 3,
            Height = 1,
            BuildLocation = BuildLocationRule.OnCeiling,
            Materials = MATERIALS.ALL_METALS,
            Mass = BUILDINGS.CONSTRUCTION_MASS_KG.TIER3,
            Decor = BUILDINGS.DECOR.NONE,

            Anim = "mercurylight_kanim",
            FallbackAnim = "ceilinglight_kanim",
            FallbackAnimScale = 2f,
            HasChargeMeter = true,

            Shape = LightShape.Quad,
            Lux = 30000,
            Range = LIGHT2D.MERCURYCEILINGLIGHT_RANGE,
            Angle = LIGHT2D.MERCURYCEILINGLIGHT_ANGLE,
            QuadWidth = LIGHT2D.MERCURYCEILINGLIGHT_WIDTH,
            FalloffRate = LIGHT2D.MERCURYCEILINGLIGHT_FALLOFFRATE,
            Offset = LIGHT2D.MERCURYCEILINGLIGHT_OFFSET,

            Watts = 240f,
            HeatKilowatts = 1f,
        };

        public static readonly GrowLight GrowBulb = new GrowLight
        {
            Id = "GrowLightsGrowBulb",
            Name = "Grow Bulb",
            Description = "A small, intense bulb for a planter or two.",
            Effect = "Lights a short cone below it brightly enough for Gas Grass and Bonbon Trees.",
            Width = 1,
            Height = 1,
            BuildLocation = BuildLocationRule.OnCeiling,
            Materials = MATERIALS.ALL_METALS,
            Mass = BUILDINGS.CONSTRUCTION_MASS_KG.TIER1,
            Decor = BUILDINGS.DECOR.NONE,

            Anim = "ceilinglight_kanim",
            FallbackAnim = "ceilinglight_kanim",

            Shape = LightShape.Cone,
            Lux = 20000,
            Range = 4f,
            Angle = 2.6f,                    // CeilingLightConfig
            FalloffRate = 0.5f,              // LightGridManager.DEFAULT_FALLOFF_RATE
            Offset = LIGHT2D.CEILINGLIGHT_OFFSET,

            Watts = 60f,
            HeatKilowatts = 0.5f,
        };

        public static readonly GrowLight[] All = { GrowLamp, GrowBulb };
    }
}
