# Project: ONI "Grow Lights" mod

## Goal
Two electric-blue lights for crops that need bright light (Gas Grass needs
10,000 lux; Bonbon Trees grow fastest at 10,000):
- **Grow Lamp**: the Mercury Ceiling Light's art and beam (3-wide Quad, range 8,
  falloff 0.4) running on power alone, no mercury.
- **Grow Bulb**: the Ceiling Light's art with a short bright cone.
Balance roughly like vanilla; every number adjustable in the options screen.

## Verified facts (build 764025, read from the assembly)
- `GasGrassConfig`: `MinLightLux` 10000. `SpaceTreeConfig.OPTIMAL_LUX` 10000,
  `MIN_REQUIRED_LIGHT_TO_GROW_BRANCHES` 300.
- Lux at a cell is `intensity / max(1, round(falloff * max(dist, 1)))`
  (`LightGridManager.CalculateFalloff`); for `Quad`, distance is measured
  straight down from the beam's row (`ComputeFalloff`). Hence the defaults:
  30000 at rate 0.4 over 8 tiles and 20000 at rate 0.5 over 4 both bottom out at
  exactly 10000. See `GrowLightCatalog`.
- `mercurylight_kanim` is DLC2-gated (`MercuryCeilingLightConfig.GetRequiredDlcIds`)
  and is not loaded without the Frosty Planet Pack. `GrowLightConfig.ResolveAnim`
  falls back to `ceilinglight_kanim` at 2x scale; keep that guard (Lumen's
  CLAUDE.md, "missing-anim failure mode").
- `mercurylight_kanim` has `on` and `off` anims (`MercuryLight` plays them), so
  vanilla `LightController` drives it. Lumen's notes say otherwise; they are wrong
  on that point. It also has a charge gauge (`meter_target`/`meter`), pinned full.
- Vanilla comparison: Mercury Ceiling Light 60 W + piped mercury, 1 kW heat,
  60000 lux; Sun Lamp 960 W, 4 kW heat + 1 kW exhaust, 40000 lux, range 16.
- Research: `GlassFurnishings` (the Sun Lamp's node). Plan: Furniture / lights.

## Design rules
- Building IDs `GrowLightsGrowLamp` / `GrowLightsGrowBulb` and `staticID` are
  permanent once published.
- Every option is `[RestartRequired]`: all are baked into prefabs at load.
  `Options.Load()` runs before `base.OnLoad`.
- No serialised state in any component.

## Build
`dotnet build ONIMods.sln` (Debug), PowerShell tool. PLib is ILRepacked in via
`ILRepack.targets` (copied from Mature Trees); its existence is load-bearing in
Release.

## Status
Built, not yet run in game. Unverified until play-tested: the tint reads as
electric blue, the gauge frame looks right when pinned, the fallback look
without the Frosty Planet Pack, and that Gas Grass grows across the whole beam.
