using UnityEngine;

namespace GrowLights
{
    /// <summary>
    /// Everything that distinguishes one grow light from the other. Both share a
    /// single <see cref="Buildings.GrowLightConfig"/>; adding a third light means an
    /// entry in <see cref="GrowLightCatalog"/>, a config subclass, and its options.
    /// </summary>
    public sealed class GrowLight
    {
        /// <summary>
        /// Prefab ID. Also the key under STRINGS.BUILDINGS.PREFABS and the prefix of
        /// the option names. Never change it once published: saves store it.
        /// </summary>
        public string Id;

        public string Name;
        public string Description;
        public string Effect;

        public int Width;
        public int Height;
        public BuildLocationRule BuildLocation;
        public string[] Materials;
        public float[] Mass;
        public EffectorValues Decor;

        /// <summary>
        /// The vanilla kanim to reuse. Must have "on" and "off" anims, because
        /// LightController plays exactly those names.
        /// </summary>
        public string Anim;

        /// <summary>
        /// Used when <see cref="Anim"/> is not loaded on this install. DLC anims are
        /// only loaded when that DLC is: mercurylight_kanim needs the Frosty Planet
        /// Pack (MercuryCeilingLightConfig.GetRequiredDlcIds returns DLC2).
        /// </summary>
        public string FallbackAnim;

        /// <summary>Visual size multiplier when the fallback anim is in use.</summary>
        public float FallbackAnimScale = 1f;

        /// <summary>
        /// Set when the anim has the Mercury Ceiling Light's charge gauge
        /// (meter_target / meter). It is pinned full, since this light needs no fuel.
        /// </summary>
        public bool HasChargeMeter;

        // --- Light2D emitter. Defaults; lux and range are overridable in the options.
        public LightShape Shape;
        public int Lux;
        public float Range;

        /// <summary>Cone half-width in radians. Unused by Quad.</summary>
        public float Angle;

        /// <summary>Beam width in tiles. Quad only.</summary>
        public int QuadWidth;

        /// <summary>
        /// Light2D.FalloffRate. Lux at a cell is
        /// intensity / max(1, round(falloff * distance))
        /// (LightGridManager.CalculateFalloff), so it falls in steps.
        /// </summary>
        public float FalloffRate;

        /// <summary>Emitter position relative to the building's bottom-left origin. From TUNING.LIGHT2D.</summary>
        public Vector2 Offset;

        // --- Power. Defaults; overridable in the options.
        public float Watts;
        public float HeatKilowatts;
    }
}
