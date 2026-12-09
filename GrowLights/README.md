# Grow Lights

Two electric-blue lights for crops that need bright light, such as Gas Grass
(needs 10,000 lux) and Bonbon Trees (grow fastest at 10,000).

| Light | Looks like | Beam | Default | Power | Heat |
|---|---|---|---|---|---|
| **Grow Lamp** (3x1, ceiling) | Mercury Ceiling Light | 3 tiles wide, 8 deep | 30,000 lux, 10,000+ across the whole beam | 240 W | 1 kDTU/s |
| **Grow Bulb** (1x1, ceiling) | Ceiling Light | cone, 4 deep | 20,000 lux, 10,000+ within 4 tiles | 60 W | 0.5 kDTU/s |

No mercury, no piping. Both unlock with **Glass Furnishings** (next to the Sun
Lamp) and sit under **Furniture > Lights**. The Grow Lamp borrows the Mercury
Ceiling Light's art, which only exists with the Frosty Planet Pack; without it
the lamp works the same and looks like an enlarged blue ceiling light.

## Options (Mods menu, gear icon)
Per light: enabled, power, brightness, range and heat. All need a restart.
Settings live in the game's shared `mods\config\` folder, so updates keep them.

## Build
`dotnet build ONIMods.sln`. Stages `dist/GrowLights/` and copies it to
`Documents\Klei\OxygenNotIncluded\mods\Local\GrowLights`.

## Test checklist
1. Both lights appear under Furniture > Lights after researching Glass Furnishings.
2. Placement preview matches the lit area in the light overlay.
3. Light overlay: every cell of the Grow Lamp's beam reads 10,000 lux or more;
   the Grow Bulb's within 4 tiles.
4. Gas Grass grows under each; a Bonbon Tree reports optimal light.
5. Housing and light read electric blue; the Grow Lamp's gauge looks full.
6. Unpowered: dark, and the plants complain.
7. Change power/lux in the options, restart: the build menu and overlay follow.
8. Without the Frosty Planet Pack: the Grow Lamp still builds and lights.
