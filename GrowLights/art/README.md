# Grow Lights art: recolouring Klei's lamps

`klei-extracted/` holds untouched copies of two vanilla kanims, and `work/` holds
the sprite sheets to paint. Both folders are gitignored, because their contents
are Klei's art. Recreate them with:

```
python tools/extract_kanim.py "<Steam>\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data" GrowLights/art/klei-extracted mercurylight ceilinglight
```

(needs `pip install UnityPy`; the Mercury light needs the Frosty Planet Pack files.)

## What to paint
| Work file | From | Size | Main pieces on the sheet |
|---|---|---|---|
| `work/growlamp_0.png` | `mercurylight_0.png` | 1024x512 | grey housing bar; orange glass bowl (lit and unlit shades); yellow glow outlines and blobs; small preview icon top right |
| `work/growbulb_0.png` | `ceilinglight_0.png` | 256x256 | brass fitting; yellow lit bulb; white unlit bulb; grey shadow; yellow glow dot; preview icon |

## Rules (the sheet is an atlas)
The `_build.bytes` file records where every piece sits on the sheet, in pixels.
So:
- **Recolour in place only.** Don't move, resize, rotate, crop or add pieces.
- **Keep the canvas size** and the transparent areas transparent. Save as 32-bit PNG with alpha.
- Hue/saturation shifts and painting over the existing pixels are all safe.

Then hand it back. The repack step (rename to `growlamp_kanim`, ship it in
`mod/anim/assets/`, point the building at it) is code, and not done yet.
