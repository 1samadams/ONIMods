# Mature Trees: implementation notes

Everything here was read out of the installed `Assembly-CSharp.dll` (game build
764025 era, decompiled with ilspycmd 10.1.1) on 2026-12-04. Nothing was taken
from memory. Re-verify after a game update before trusting any line of it.

## Branch reset hypothesis: CONFIRMED (by code reading)

The spec's hypothesis was that the game resets or replaces branch state supplied
by a template. The actual mechanism is simpler and worse:

- A `PlantBranchGrower` trunk (Arbor, Bonbon) keeps its branches in a serialized
  `Ref<KPrefabID>[] branches` on the trunk's SMI. `TemplateLoader.PlaceOtherEntities`
  only instantiates the prefab and applies `amounts`/`other_values`. It never
  restores that array.
- A branch's own `Trunk` reference is an SMI parameter, which a template also does
  not carry. `PlantBranch.Instance.StartSM` finds no trunk, logs
  `"Tree Branch loaded with missing trunk reference. Destroying..."` and destroys
  itself.
- The trunk, now mature (its `Maturity` came from the template), is in state
  `growingBranches` and calls `SpawnRandomBranch()` once per `SIM_4000ms`. That
  creates one new branch at 0% every four seconds. This is the "branches appear
  after the tree spawns, at ~0 growth" that was observed.

**Exception, untested:** `ForestTreeBranchConfig` sets
`PlantBranch.Def.preventStartSMIOnSpawn = true`. A pasted *Arbor* branch may
therefore never run `StartSM`, never destroy itself, and keep its cell occupied
(`Grid.Objects[cell, 5]`), which would block the trunk's real branch there. If an
Arbor paste from an explicit-branch template comes out with dead-looking branches
or missing positions, use a trunk-only template. The mod deliberately does not
delete those entities.

## Native topology per family

| Family | Root prefab | Child prefab | Native mechanism | Limit |
|---|---|---|---|---|
| Arbor | `ForestTree` | `ForestTreeBranch` | `PlantBranchGrower`, 7 offsets | `MAX_BRANCH_COUNT = 5` |
| Bonbon | `SpaceTree` | `SpaceTreeBranch` | `PlantBranchGrower`, 5 offsets | 5 |
| Ovagro | `VineMother` | `VineBranch` | `VineMother` spawns left+right; each `VineBranch` spawns the next once `IsGrown` | `MAX_BRANCH_COUNT = 24`, `MaxBranchNumberReached` at 12 per side |
| Tower Kelp | `SeaTree` | `SeaTreeBranch` | `SeaTreeRoot` spawns one at (0,2); each `SeaTreeBranch` spawns the next once `IsGrown` | 8 (`MaxBranchNumberReached => MyBranchNumber >= 8`) |

Those six config classes are every use of `PlantBranchGrower.Def`, `VineMother.Def`,
`VineBranch.Def`, `SeaTreeRoot.Def` and `SeaTreeBranch.Def` in the assembly
(grep over a full decompile). `BuddingTrunk`/`TreeBud` are the legacy Arbor
system, kept only to translate old saves.

## Hooks

| Patch | Target (verified) | Why |
|---|---|---|
| Prefix + Finalizer | `StampTool.Stamp(Vector2)` (private) | The paste tool. Used by `DebugBaseTemplateButton` and `PasteBaseTemplateScreen` (sandbox). |
| Prefix | `TemplateLoader.Stamp(TemplateContainer, Vector2, Action)` | Registers the template if called from inside `StampTool.Stamp`. World gen, story traits (`SandboxStoryTraitTool`) and `LargeImpactorLandingSequence` also call it, but not through `StampTool`, so they are never attributed. |
| Prefix + Finalizer | `TemplateLoader.BuildPhase4(int,int,TemplateContainer,Action)` (private) | Phases 1–3 are asynchronous (sim callbacks); phase 4 places `otherEntities` synchronously. A registered template turns on the "inside paste" flag for its duration. |
| Postfix | `TemplateLoader.PlaceOtherEntities(Prefab,int)` | Every plant in a template is placed here. Marks an allowlisted root and, a game tick later, brings its maturity to max via `IManageGrowingStates.OverrideMaturityLevel(1f)` if the template left it short. |
| Prefix | `PlantBranchGrower.Instance.SpawnRandomBranch(float growth_percentage)` | Raises `growth_percentage` to 1. This is the native "born grown" path that world generation uses (`WorldGenUpdate`), so the branch is registered, matured and `StartSM`'d by the game. |
| Postfix | `PlantBranchGrower.GrowBranchUpdate(Instance smi, float dt)` | Keeps calling native `SpawnRandomBranch()` until it refuses (bounded by the offset count), so every legal position fills in one update instead of one per 4 s. |
| Postfix | `VineMother.Instance`, `VineBranch.Instance`, `SeaTreeRoot.Instance`, `SeaTreeBranch.Instance` `.SpawnBranchOnCell(int)` (all private) | The single point where each chain segment is created. Matures the new segment (`OverrideMaturityLevel(1f)`) and passes the paste mark down the chain. |
| Prefix + Postfix | `PlantBranchGrower.GrowBranchUpdate` (same patch as above) | "First fruit and nectar ready": the prefix records the branch count before the native spawn; if it was 0 and the tree is a Bonbon, the trunk's `Storage` is topped up with its `def.productElement` exactly as `SpaceTreePlant.Instance.ProduceUpdate` does (temperature `max(T, lowTemp + 8)`). `OnStorageChange` → `RefreshFullnessVariable` raises `Fullness`; `production` has `ParamTransition(Fullness, harvest, IsGTEOne)` and parameter transitions are evaluated on state entry (`TryEvaluateTransitions`), so this works whether the trunk is already in `production` or reaches it later. |
| (in the chain postfix) | `…SpawnBranchOnCell` | Same option: the new segment's `Maturity2` (fruit) is filled to max. Entering `mature` does not reset `Maturity2`; only `harvest`/`selfHarvestFromOld` call `ResetFruitGrowProgress`. Roots (`VineMother`, `SeaTreeRoot`) carry no fruit. |
| Postfix | `SpaceTreePlant.UnsetReadyToHarvest(Instance)` (static) | Instant regrowth for Bonbon nectar: the only `Enter` of `harvestCompleted`, reached when `Fullness` drops below 1 after a farmer harvest or a pipe draw. Refill scheduled a game-second later. |
| Postfix | `Growing.ResetGrowth`, `SpaceTreeBranch.Instance.ResetGrowth`, `VineBranch.Instance.ResetFruitGrowProgress`, `SeaTreeBranch.Instance.ResetFruitGrowProgress` | "Instant regrowth" option only: refill `Maturity` (branches) or `Maturity2` (fruit) one game-second later. |

### Why the chain plants still take a little time

Each Ovagro/Tower Kelp segment spawns its successor from its own state machine:
`undevelopedBranch` → `mature` on `GameHashes.Grow` or a `SIM_4000ms` check, then
`SpawnBranchIfPossible` on `SIM_4000ms`. The mod makes each new segment mature at
birth but does not drive the chain itself, so a full Tower Kelp (8) or one Ovagro
side (12) takes roughly 4–8 game seconds per segment. Speeding that up would mean
calling the segments' spawn methods from outside their state machines, which was
judged not worth the risk for a first version.

The native world-gen chain (`GameHashes.NewGameSpawn`, `IsNewGameSpawned`) was
considered and rejected: it re-randomises each segment's maturity
(`OnSpawnedByDiscovery`) and fruit, and consults `worldGenSpawner` for cell
availability.

## Attribution and lifetime

- Marks are `KPrefabID.InstanceID → expiry` in a static dictionary, never saved.
  Expiry is 300 game seconds. A `PlantBranchGrower` trunk is unmarked as soon as
  all its positions are filled.
- InstanceIDs survive save/load, so every mark is tied to the `Game` instance
  that created it and the table is cleared when `Game.Instance` changes (load,
  new game, return to menu). A reload therefore never inherits a stale mark.
- `GameScheduler` runs on game time: nothing happens while paused.

## Known unknowns (need in-game testing)

1. Whether `OverrideMaturityLevel(1f)` on a chain segment immediately after
   `SetActive(true)` survives that segment's `OnSpawn`. Native
   `SpawnRandomBranch` does the same thing before `StartSM`, and template
   amounts are written at the same point and survive, so it is expected to hold.
2. Arbor explicit-branch templates (see the exception above).
3. "Instant regrowth": duplicants with auto-harvest on will harvest continuously.
   That is the point of the option, but the yield rate has not been measured.
