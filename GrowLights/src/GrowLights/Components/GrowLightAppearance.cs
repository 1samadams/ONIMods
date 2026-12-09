using UnityEngine;

namespace GrowLights.Components
{
    /// <summary>
    /// The electric-blue tint, the fallback size, and the Mercury lamp's gauge.
    ///
    /// Applied at spawn, not on the prefab: TintColour writes through to
    /// batchInstanceData, which only exists once the controller is batched, so a
    /// tint set on the prefab template is silently dropped (found in Lumen).
    /// No serialised state; every value comes from the building definition.
    /// </summary>
    public sealed class GrowLightAppearance : KMonoBehaviour
    {
        public Color32 tint = new Color32(255, 255, 255, 255);
        public float animScaleMultiplier = 1f;

        /// <summary>
        /// mercurylight_kanim carries a charge gauge (MercuryLight drives it through
        /// a MeterController on "meter_target" / "meter"). Nothing here charges, so
        /// it is pinned full rather than left at whatever frame it starts on.
        /// </summary>
        public bool pinChargeMeterFull;

        protected override void OnSpawn()
        {
            base.OnSpawn();

            KBatchedAnimController controller = GetComponent<KBatchedAnimController>();
            if (controller == null)
            {
                return;
            }

            controller.TintColour = tint;

            if (!Mathf.Approximately(animScaleMultiplier, 1f))
            {
                controller.animScale *= animScaleMultiplier;
            }

            if (pinChargeMeterFull)
            {
                MeterController meter = new MeterController(controller, "meter_target", "meter",
                    Meter.Offset.NoChange, Grid.SceneLayer.Building);
                meter.SetPositionPercent(1f);
            }
        }
    }
}
