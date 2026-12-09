# Mature Trees

Arbor Trees, Bonbon Trees, Ovagro Nodes and Tower Kelp grow their branches,
vines and stalks in fully grown.

The problem it was written for: pasting a tree from a template (debug **Paste
Template** or the sandbox paste screen) gives you a mature trunk and *no*
branches. The game throws away the branches stored in the template and then
regrows them one at a time from zero. With this mod a pasted tree comes out
complete.

## Options (Mods menu → gear icon)

**Which trees.** These stack; turn on any combination.

| Option | Default | Effect |
|---|---|---|
| Pasted trees grow in fully grown | on | Only trees created by a template paste. Trunk and every branch/vine/stalk mature once; afterwards a normal plant. |
| Every tree: new branches grow in fully grown | off | Every tree of an enabled type. The trunk grows at normal speed; once mature, its branches appear fully grown. Harvest regrowth is normal. |
| First fruit and nectar ready | on | Whenever a tree grows in fully grown under the options above, its first harvest is ready too: Ovagro/Tower Kelp segments are born with ripe fruit, a Bonbon's nectar is full when its first branches appear. Once only; afterwards normal speed. (Arbor's harvest is the branch itself, so nothing extra.) |
| Every tree: instant regrowth (cheat) | off | The above (including a ready first harvest), plus harvested branches (Arbor, Bonbon), fruit (Ovagro, Tower Kelp) and Bonbon nectar refill about a second after harvest. |

**Tree families.** Arbor, Bonbon, Ovagro, Tower Kelp, each on/off. A DLC you do
not own is simply never touched.

**Verbose logging** writes a line to `Player.log` for every tree and branch the
mod matures.

Settings live in the game's shared `mods\config\` folder, so updates do not reset
them, and they take effect without a restart.

## What it will not do

- Place a branch anywhere the game would not. Every branch is still created by
  the game's own code; blocked or invalid positions stay empty.
- Touch ordinary plants, seeds, or any other kind of tree.
- Save anything. The "this tree was pasted" marker is in memory only and expires
  after 300 game seconds.

## Known limitations

- **Ovagro and Tower Kelp still take about a minute.** Each segment is born
  mature, but the game only lets a segment spawn the next one on its own
  4-second update.
- **Arbor templates that include explicit branches** may leave those branch
  entities behind as unattached props that block a position. Use a trunk-only
  Arbor template. (Bonbon branches remove themselves; Arbor's are not started by
  the game. See `docs/implementation-notes.md`.)
- Playtested in game by the author on 2026-12-09. The checklist below is what to re-run after a game update.

## Build and install

```sh
dotnet build ONIMods.sln          # or just this project
```

The build stages `MatureTrees/dist/MatureTrees/` and copies it into
`Documents\Klei\OxygenNotIncluded\mods\Local\MatureTrees`. Enable **Mature
Trees** in the Mods menu and restart. To roll back, disable it there or delete
that folder.

## Test checklist (disposable save)

1. Paste a Bonbon template in a cold, lit, open spot. Expect all 5 branches at
   100% within ~4 s of unpausing.
2. Same for Arbor, with a trunk-only template and with an explicit-branch one.
3. Paste Ovagro and Tower Kelp with room to grow. Expect the chain to fill to its
   limit, each segment mature.
4. Harvest a branch: it regrows at normal speed (instant regrowth off).
4a. With "First fruit and nectar ready" on: pasted Ovagro/Tower Kelp segments
   show harvest-ready within ~4 s of being born; a pasted Bonbon shows ready for
   harvest as its branches appear. After that first harvest, fruit and nectar
   regrow at normal speed. With it off, they start empty as before.
4b. With instant regrowth on: harvest Bonbon nectar (by hand and by pipe); it
   refills about a second later.
5. Plant a tree from a seed: nothing changes (every-tree options off).
6. Paste a template with ordinary plants: nothing changes.
7. Save, reload: no errors; nothing further happens to the pasted trees.
