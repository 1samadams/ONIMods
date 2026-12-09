using GrowLights.Components;
using TUNING;
using UnityEngine;

namespace GrowLights.Buildings
{
    /// <summary>
    /// One building implementation for both lights. Modelled on CeilingLightConfig:
    /// a powered building whose Light2D follows Operational through the vanilla
    /// LightController, which plays the "on"/"off" anims. mercurylight_kanim has both
    /// (MercuryLight plays them in its own states), so the Grow Lamp needs none of
    /// MercuryLight's fuel machinery.
    ///
    /// Abstract on purpose: GeneratedBuildings.LoadGeneratedBuildings instantiates
    /// every non-abstract IBuildingConfig, so only the subclasses register.
    /// </summary>
    public abstract class GrowLightConfig : IBuildingConfig
    {
        protected abstract GrowLight Light { get; }

        public override BuildingDef CreateBuildingDef()
        {
            GrowLight light = Light;
            Options.Tuned tuned = Options.Current.For(light);

            BuildingDef def = BuildingTemplates.CreateBuildingDef(
                light.Id,
                light.Width,
                light.Height,
                ResolveAnim(light, out _),
                hitpoints: 10,
                construction_time: 30f,
                construction_mass: light.Mass,
                construction_materials: light.Materials,
                melting_point: 800f,
                build_location_rule: light.BuildLocation,
                decor: light.Decor,
                noise: NOISE_POLLUTION.NONE);

            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = tuned.Watts;
            def.SelfHeatKilowattsWhenActive = tuned.HeatKilowatts;
            def.ViewMode = OverlayModes.Light.ID;
            def.AudioCategory = "Metal";

            if (!tuned.Enabled)
            {
                // Registered but unreachable: RegisterBuilding tags it
                // DeprecatedContent and PostProcess skips AddTechItem, and the
                // registration patch leaves it off the plan screen. It must still
                // register, because the game instantiates every config type.
                def.Deprecated = true;
            }

            return def;
        }

        /// <summary>
        /// The light's anim if this install loaded it, else its fallback.
        /// CreateBuildingDef does an unchecked Assets.GetAnim; a null anim aborts
        /// RegisterBuilding for the whole building ("First anim file needs to be
        /// non-null"). Lumen shipped that bug once with a DLC-only anim.
        /// </summary>
        internal static string ResolveAnim(GrowLight light, out bool usedFallback)
        {
            usedFallback = false;
            if (Assets.GetAnim(light.Anim) != null)
            {
                return light.Anim;
            }

            usedFallback = true;
            Log.Info(light.Id + ": '" + light.Anim + "' is not loaded on this install (its DLC is not active); using '"
                + light.FallbackAnim + "'.");
            return light.FallbackAnim;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.GetComponent<KPrefabID>().AddTag(GameTags.LightSource);
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            GrowLight light = Light;
            Options.Tuned tuned = Options.Current.For(light);

            LightShapePreview preview = go.AddComponent<LightShapePreview>();
            preview.lux = tuned.Lux;
            preview.radius = tuned.Range;
            preview.shape = light.Shape;
            preview.width = light.QuadWidth;
            preview.direction = DiscreteShadowCaster.Direction.South;
            // Whole cells, as Light2D's Grid.PosToCell(position + Offset) resolves it.
            preview.offset = new CellOffset((int)light.Offset.x, (int)(light.Offset.y + 0.05f));
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            GrowLight light = Light;
            Options.Tuned tuned = Options.Current.For(light);

            go.AddOrGet<LoopingSounds>();
            go.AddOrGet<EnergyConsumer>();

            Light2D light2D = go.AddOrGet<Light2D>();
            light2D.overlayColour = LIGHT2D.LIGHT_OVERLAY;
            light2D.Color = GrowLightCatalog.LightColour;
            light2D.Range = tuned.Range;
            light2D.Angle = light.Angle;
            light2D.Direction = LIGHT2D.DEFAULT_DIRECTION;
            light2D.Offset = light.Offset;
            light2D.shape = light.Shape;
            light2D.drawOverlay = true;
            light2D.Lux = tuned.Lux;
            light2D.FalloffRate = light.FalloffRate;
            if (light.Shape == LightShape.Quad)
            {
                light2D.Width = light.QuadWidth;
                light2D.LightDirection = DiscreteShadowCaster.Direction.South;
            }

            go.AddOrGetDef<LightController.Def>();

            ResolveAnim(light, out bool usedFallback);
            GrowLightAppearance appearance = go.AddOrGet<GrowLightAppearance>();
            appearance.tint = GrowLightCatalog.HousingTint;
            appearance.animScaleMultiplier = usedFallback ? light.FallbackAnimScale : 1f;
            appearance.pinChargeMeterFull = light.HasChargeMeter && !usedFallback;
        }
    }

    public sealed class GrowLampConfig : GrowLightConfig
    {
        public const string ID = "GrowLightsGrowLamp";
        protected override GrowLight Light => GrowLightCatalog.GrowLamp;
    }

    public sealed class GrowBulbConfig : GrowLightConfig
    {
        public const string ID = "GrowLightsGrowBulb";
        protected override GrowLight Light => GrowLightCatalog.GrowBulb;
    }
}
