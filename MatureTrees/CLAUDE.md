# Project: ONI "Mature Trees" mod

## Goal
Make the four branch-growing tree families (Arbor, Bonbon, Ovagro, Tower Kelp)
grow their children in fully grown. Default scope is template pastes only; the
options screen can widen it. Origin: `../ONI_Mature_On_Debug_Spawn_Design_Spec.md`.
The user then asked for the scope choices (pasted / every tree once / every tree
always) to be toggles rather than a single fixed design, so the spec's
"paste-only, no global modes" rule is superseded by those toggles. The spec's
other rules still hold: never create a branch the game would not, never hardcode a
maturity value, never persist session state.

## Read first
`docs/implementation-notes.md` has every verified hook, the native topology of
each family, and what is still unverified. Re-check it against the assembly after
a game update; it was written against build 764025.

## Design rules
- **Native spawners only.** Branches come from `SpawnRandomBranch` (Arbor, Bonbon)
  or each SMI's own `SpawnBranchOnCell` (Ovagro, Tower Kelp). The mod changes the
  growth they are born with and, for `PlantBranchGrower`, how many happen per
  update. It never instantiates a branch prefab.
- **Options are read at decision time** (`Options.Current`), not snapshotted, so
  nothing is `[RestartRequired]` and no patch uses `Prepare()`. Keep it that way;
  if a future option must act at prefab construction, it needs `[RestartRequired]`
  and a load-time read before `base.OnLoad`.
- **Marks are transient**, keyed by `KPrefabID.InstanceID`, cleared when
  `Game.Instance` changes. Do not make them a component: an unknown component type
  in a save is a load hazard once the mod is removed.

## Build
`dotnet build ONIMods.sln` (Debug), PowerShell tool. PLib is ILRepacked in via
`ILRepack.targets`, copied from Lumen; that file's existence is load-bearing in
Release.

## Status
Playtested in game by the user on 2026-12-09 and approved for Workshop
upload.
Package with `tools/package.ps1 MatureTrees`.
