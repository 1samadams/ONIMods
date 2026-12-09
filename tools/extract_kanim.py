"""Extract vanilla kanims (sprite sheet + build + anim) from the game's files.

    python tools/extract_kanim.py <OxygenNotIncluded_Data folder> <output folder> <name> [<name> ...]

<name> is the kanim name without "_kanim", e.g. mercurylight ceilinglight.
Writes <output>/<name>_kanim/<name>_0.png, <name>_build.bytes, <name>_anim.bytes,
the three files a mod ships in mod/anim/assets/<name>/.

Needs UnityPy (pip install UnityPy). Base-game art is in sharedassets*.assets;
each DLC's is in StreamingAssets/<dlc>_bundle (compressed, so a text search
will not find it). The output is Klei's art: keep it out of git.
"""
import glob, os, sys
import UnityPy

game, out, names = sys.argv[1], sys.argv[2], set(sys.argv[3:])
wanted = {n + suffix: n for n in names for suffix in ("_0", "_build", "_anim")}
found = set()
sources = sorted(glob.glob(os.path.join(game, "sharedassets*.assets"))) \
    + sorted(glob.glob(os.path.join(game, "StreamingAssets", "*_bundle")))
for path in sources:
    if found == set(wanted):
        break
    for obj in UnityPy.load(path).objects:
        if obj.type.name not in ("TextAsset", "Texture2D"):
            continue
        data = obj.read()
        name = getattr(data, "m_Name", "")
        if name not in wanted or name in found:
            continue
        folder = os.path.join(out, wanted[name] + "_kanim")
        os.makedirs(folder, exist_ok=True)
        if obj.type.name == "Texture2D":
            data.image.save(os.path.join(folder, name + ".png"))
            detail = f"{data.m_Width}x{data.m_Height}"
        else:
            raw = data.m_Script
            raw = raw.encode("utf-8", "surrogateescape") if isinstance(raw, str) else raw
            open(os.path.join(folder, name + ".bytes"), "wb").write(raw)
            detail = f"{len(raw)} bytes"
        found.add(name)
        print(f"{os.path.basename(path)}: {name} ({detail})")
missing = set(wanted) - found
if missing:
    sys.exit("not found: " + ", ".join(sorted(missing)))
