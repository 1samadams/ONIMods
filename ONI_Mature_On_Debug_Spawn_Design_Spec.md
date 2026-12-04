# ONI Universal Debug — Mature on Spawn

## Design and implementation specification for Claude Code

**Target:** Oxygen Not Included (ONI), Windows/Steam; Base Game and relevant DLCs.  
**Project type:** Standalone, optional C# companion mod for the ONI Universal Debug Library.  
**Status:** Implementation requested; exact game API and patch targets must be established against the installed build.  
**Primary repository:** `https://github.com/1samadams/ONI-Universal-Debug-Library`  
**Suggested separate mod repository/directory:** `ONI-MatureOnDebugSpawn` (do not alter the existing YAML library as part of this implementation unless explicitly requested).

## 1. Objective

When a supported multi-entity plant is created through ONI's native **Debug Paste Template** operation, initialize the plant and its native child branches, vines, or stalks to full maturity, once. Let the game create, attach, and expand the plant using its existing mechanics. After the initial spawn operation, the plant must behave exactly like an ordinary plant.

This is **not** a general fast-growth mod, a farming balance modification, or an alternative template loader. It fixes an initial-state restoration problem for a narrowly scoped group of plants. The existing Debug YAML library remains fully usable without this mod.

### Success scenario

The player pastes a Bonbon Tree template into a suitable location. The game creates its trunk and generates its five branch positions. As each valid branch is created and attached, the mod initializes its maturity to the game's native maximum. The player receives a mature tree with mature branches, without waiting through normal initial branch growth. Harvested branches subsequently regrow at the normal rate. Other trees already in the colony are unaffected.

## 2. Background and evidence

### Confirmed in-game observations

- Ordinary live plants have been successfully spawned fully grown using the current Debug YAML library, according to the user. The mod must not interfere with them. The specific set of tested ordinary plants has not been enumerated; do not claim universal runtime certification for every species.
- Bonbon Tree captures include one `SpaceTree` parent and five `SpaceTreeBranch` entities, each with its own `amounts` list and `Maturity` value.
- A mature Bonbon Tree capture contains `Maturity: 4.5` on the trunk and all five branches.
- A later capture of a nearly mature tree contains branch maturities of approximately 4.243825–4.250501, corresponding to 94.31–94.46% of the native 4.5 maximum.
- A capture of newly growing branches contains approximately 0.006833–0.013500, corresponding to 0.15–0.30% of the same maximum.
- The user pasted multiple Bonbon variants, including a candidate containing explicit mature branches. The branches always started at approximately zero growth and visibly appeared after the tree spawned. The exact initialization path is not confirmed.
- A native Arbor Tree capture contains one `ForestTree` and five `ForestTreeBranch` entities. The trunk and mature branches use `Maturity: 4.5`; immature branches use 2.94815159 and 4.39478016. Arbor branches also contain `OldAge` in the native capture; this field is not part of the requested change.
- A native Starnacle and Pinpoket placement problem was resolved by providing natural backwalls. This is an environmental dependency, not a target for this mod.

### Working hypothesis

The game creates or reinitializes tree children during or after parent initialization, potentially replacing or resetting the child state supplied by the native template. The visible appearance of the branches and the near one-second growth offsets in native captures are consistent with sequential generation, but do not establish an exact engine call sequence. Verify the hypothesis against the installed assembly before implementing a patch.

The native captures establish a cycle-equivalent serialized maturity scale for the two observed tree types. Source configuration values may be expressed in simulation seconds, and existing ordinary-plant templates may use larger values that the runtime clamps. **Do not hardcode a universal conversion, use 100 as a maturity value, or change the existing ordinary-plant templates.** Read the actual maximum from the runtime maturity amount for the specific entity.

## 3. Scope

### Supported families (initial allowlist)

| Family | DLC | Parent prefab ID | Expected child prefab ID | Expected maximum children | Topology |
|---|---|---|---|---:|---|
| Arbor Tree | Base Game | `ForestTree` | `ForestTreeBranch` | 5 | Fixed branch positions |
| Bonbon Tree | Frosty Planet Pack | `SpaceTree` | `SpaceTreeBranch` | 5 | Fixed branch positions |
| Ovagro Node | Prehistoric Planet Pack | `VineMother` | `VineBranch` | 24 | Progressive horizontal expansion, up to 12 per side |
| Tower Kelp | Aquatic Planet Pack | `SeaTree` | `SeaTreeBranch` | 8 | Progressive vertical expansion |

`ForestTree`/`ForestTreeBranch` and `SpaceTree`/`SpaceTreeBranch` are confirmed by native captures. Ovagro and Tower Kelp child identifiers, native limits, growth component types, and topology must be checked against the local game assemblies and prefab registrations. The table is a design allowlist, not authority to create a child prefab manually or force a specific number of children. Native runtime limits take precedence over these expected counts.

Bonbon is the only family for which a branch-reset failure has been directly reported. The other three are candidates based on their independently generated child entities. Confirm their runtime behavior as part of implementation. A missing DLC must simply disable the relevant family; it must not cause loading failures.

### In scope

- Native Debug Paste Template operations that create one or more supported parent plants, including templates with explicit child entities and parent-only templates.
- Initial parent maturity, where a valid runtime maturity amount exists.
- Initial child maturity after native attachment/registration has completed.
- Recursively completing native expansion for progressive plants, within valid native placement and environmental constraints.
- Multiple independent trees in the same template paste, multiple paste operations, and successive paste operations in different worlds.
- Diagnostics and optional configuration without global simulation modifications.

### Explicitly out of scope

- Ordinary plant maturity; existing YAML already handles the user's tested plants.
- Conventionally planted, naturally grown, or existing plants; seeds; ordinary harvest regrowth; plants generated by critters.
- Other Debug spawning entry points unless their support is explicitly enabled later. Do not silently broaden scope from template paste to all plant creation.
- Permanent growth multipliers, altered crop yields, artificial fertilizer/irrigation, changes to light or temperature requirements, infinite production, or changes to plant `OldAge`, `Fertilization`, `Illumination`, health, or genetics.
- Forcing child creation into obstructed or invalid cells; creating additional children beyond native limits; bypassing native placement or attachment rules.
- New YAML fields, changes to the template file format, changes to saves, or a fork of the native Debug loader.
- Supporting other branching plant mods or future DLC automatically without explicit review. Generic mechanisms are desirable, but the initial allowlist is intentional.

## 4. Local development reconnaissance (mandatory)

Start by examining the user's actual Steam installation rather than relying on stale online class signatures.

Typical paths:

```text
C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\
    OxygenNotIncluded_Data\Managed\Assembly-CSharp.dll
    OxygenNotIncluded_Data\StreamingAssets\templates\
C:\Users\1sama\github\ONI_Universal_Debug_Library\
```

Resolve the actual installation path from Steam configuration if different. Inspect existing local mod projects and build tooling before introducing new dependencies. Use ILSpy/ilspycmd or another local .NET assembly inspection tool. Inspect the shipped Klei mod API, Harmony version, target framework, and available Unity assemblies. Reference the installed game assemblies; do not redistribute them. Do not download or substitute game binaries.

The following names are **investigation leads, not confirmed signatures**:

- `TemplateLoader` and its placement phases (including `BuildPhase3` if present).
- Actual Debug paste entry point and lifecycle/completion signals.
- Plant prefab config classes for the four parent families and corresponding children.
- `PlantBranch`, `PlantBranchGrower` / `PlantBranchGrower.Def`, or equivalent components/state machines.
- `Growing`, `Db.Get().Amounts.Maturity`, and the runtime amount instance/getter/setter and maximum APIs.
- Native branch attachment, parent references, occupancy tracking, growth-completion events, and sequential expansion methods.

Before coding, establish and document:

1. Which call path unambiguously identifies a native Debug template paste rather than an ordinary spawn or save load?
2. Is paste synchronous or spread across queued phases/ticks? Where is each newly created parent identifiable, and when is placement complete?
3. How does each supported parent create children? How are the child and exact owning parent associated, and what signal establishes valid attachment?
4. At what point is maturity initialized/reset? Which supported setter updates the amount and triggers the normal grown/harvest-ready state transition?
5. Which native mechanism schedules the next vine/stalk or branch? What are its actual limits, valid positions, and completion/blocking states?
6. How does the engine handle explicit child entities in a template when the parent also generates its own children? Identify duplicate/preexisting-child behavior; do not destroy entities speculatively.
7. How do cleanup, destruction, uprooting, world switching, saving, loading, and ordinary harvesting affect these callbacks?

Produce `docs/implementation-notes.md` with the actual discovered signatures, assembly/build identifiers, hook rationale, and uncertainty. If an essential API cannot be verified, stop that feature with a clear diagnostic rather than inventing a method name.

## 5. Architecture

Use small, separable components. Names below are suggested internal design names, not game API names.

| Component | Responsibility |
|---|---|
| `ModEntry` | Initialize the mod, resolve supported game APIs, register guarded Harmony patches, load config. |
| `DebugPasteContext` | Identify a specific native paste operation, track its lifecycle and actual newly created supported parents, then end attribution. |
| `PlantFamilyRegistry` | Explicit allowlist; family-specific adapters only where necessary. Resolve DLC availability and native parent/child identity. |
| `SpawnMaturationCoordinator` | Manage one bounded maturation session per newly created eligible parent; queue work safely on simulation thread. |
| `PlantRuntimeAdapter` | Read maturity instance/max, verify native attachment and parent identity, invoke normal maturity setter/state transition, query expansion state. |
| `BranchSession` | Track parent identity, world, paste token, children/slots processed, progress, deadlines and terminal reason. |
| `ModDiagnostics` | Optional structured logs, compatibility checks, bounded warning messages, session summaries. |

Prefer one reusable branch lifecycle implementation, with narrow family-specific adapters if the native component model differs. Do not implement four unrelated sets of growth hacks.

### 5.1 Attribution and ownership

The most important correctness requirement is attribution. A child must be matured only if it belongs to a parent actually created by the targeted Debug paste.

- Establish an operation token/context at the verified Debug entry point; carry it through the actual placement lifecycle, including asynchronous phases if applicable.
- Register supported parent instances at their actual creation/placement, not merely from template IDs or area overlap. A prefix/postfix on a method returning before queued work completes is insufficient unless the queued placement is explicitly correlated.
- Use stable runtime instance identity and world identity; avoid position-only matching. Do not infer ownership from nearby cells, prefab names alone, or a global time window.
- Continue tracking only those eligible parents after paste completion while native children initialize. Child ancestry must be verified using native ownership/attachment relationships (including indirect vine/stalk ancestry where necessary).
- Ordinary plant creation occurring during the same period must never be attributed to the paste.
- If ownership cannot be determined reliably, leave that entity untouched and emit a bounded diagnostic.

### 5.2 Deferred processing

Do not try to mature child entities in a generic prefab constructor or before they have a valid runtime maturity amount and native parent attachment. The previous YAML attempts suggest that an early write can be reset later.

Use the game's appropriate lifecycle callback or simulation scheduler to defer until attachment and initialization are stable. Prefer an event-driven hook and a bounded follow-up queue over polling; if polling is required, poll only active sessions at a modest simulation cadence. Do not use wall-clock sleeps, background threads, or a full-world scan. Do not manipulate Unity objects outside the game/simulation thread.

### 5.3 Mature once, using runtime state

For each eligible parent or attached child:

1. Verify session active, same world, valid entity, native parent/child relationship, and expected allowlisted family.
2. Resolve the actual runtime Maturity amount and its current legal maximum. Reject absent, zero, non-finite, or otherwise unsupported maximums; never substitute guessed values.
3. If it is already mature, record it as complete without modifying it.
4. Otherwise, set it to its legal maximum through the game's normal supported amount API, allowing its standard state machine and events to transition to mature/harvest-ready (where applicable).
5. Observe the result after the native initialization/transition boundary. If initialization resets it before it ever reaches a stable mature state, allow a narrowly bounded retry. Once the entity reaches stable maturity, mark it processed and never mature it again for that session.
6. Do not directly modify harvest flags, manually emit guessed events, patch global amount definitions, or set a permanent growth multiplier. If the normal setter alone is insufficient, discover the actual game completion path and use it only for the tracked entity.

Maturity and production readiness are distinct: the mod may initialize growth but must not create a harvest, force resin/nectar output, or mark an otherwise nonproductive entity as harvestable. Preserve native environmental/production gating. If native expansion is blocked by environment or geometry, stop at the legal extent and report it.

### 5.4 Progressive expansion

A fixed branch tree should normally produce a finite set of children. Ovagro and Tower Kelp may require a chain of child maturity transitions before further native children can appear. The coordinator must therefore be able to mature a child, permit the engine to generate its next child, verify attachment, and repeat.

- Let native code determine which child positions are legal and when new children are created.
- Do not spawn child prefab instances manually, use direct grid writes, bypass occupancy checks, or force the expected count.
- Track child identities and, where the native model exposes them, logical branch slots/segments. Do not mature replacement children created by harvest, uprooting, or ordinary regrowth. A previously processed logical slot must not be treated as an initial-spawn slot again.
- When a branch is harvested or removed during an active session, terminate that parent session if reliable distinction between initial expansion and regrowth is not possible. Do not chase replacement children indefinitely.
- Maintain a hard upper bound on session lifetime, retries, and work, with a progress-based stall detector. Use native completion/blocked signals when available; do not assume that an empty queue immediately means sequential expansion has finished.
- Session timeout is a safety ceiling, not the growth mechanism. Choose bounds after inspecting the actual native scheduling behavior; test that bounds accommodate all legal children without waiting through full natural grow cycles. Do not silently override native expansion intervals if they cannot be accelerated through normal completion transitions.

## 6. Session state machine

```text
Native Debug paste begins
  -> Attributed supported parent created
  -> WAIT_PARENT_READY
  -> MATURE_PARENT_ONCE (if applicable)
  -> WAIT_NATIVE_CHILDREN
  -> MATURE_NEW_ATTACHED_CHILDREN
  -> WAIT_NATIVE_EXPANSION
       -> new legal child: repeat child maturity step
       -> native complete / native blocked: finish
       -> no progress / unsupported state / safety limit: stop with reason
  -> COMPLETE or PARTIAL or CANCELLED
  -> discard session, subscriptions and attribution
```

Any state can transition to `CANCELLED` on invalid parent, destruction/uprooting, relevant harvest or ambiguous regrowth, world unload, save/load boundary, config disablement, or game shutdown. Session data must be transient; do not persist it into the colony save. The plant retains whatever legitimate native maturity values were set before cancellation.

During initial paste, the engine may also instantiate the explicit branch entities present in a YAML capture. Process only the branches that are actually registered as valid owned children after native initialization. If duplicate or orphan entities are detected, log the observation and stop that session rather than deleting or reparenting entities arbitrarily. Determine during reconnaissance whether such templates require an optional library recommendation to use parent-only templates; do not silently rewrite the user's templates.

## 7. Configuration and safety defaults

The mod should be functional without configuration edits. Use the locally compatible mod configuration mechanism; a simple file is sufficient, no mandatory options-screen framework.

Conceptual settings (adapt syntax to the actual mod framework):

```json
{
  "Enabled": true,
  "DebugTemplatePasteOnly": true,
  "Families": {
    "ArborTree": true,
    "BonbonTree": true,
    "OvagroNode": true,
    "TowerKelp": true
  },
  "VerboseLogging": false
}
```

Internal safety bounds must remain active irrespective of configuration. Do not expose a global growth-rate multiplier. Do not implement `DebugTemplatePasteOnly: false` as a broad unrestricted patch: if false is unsupported, reject the setting or omit the option entirely. Runtime maximum values are not configurable by species.

Compatibility behavior: if an essential hook or API for a family changes in a future game build, disable that family (or the whole mod if attribution fails) and log a clear compatibility warning. Do not fall back to global maturation or unsafe reflection writes. Avoid patching other mods or modifying original assembly files.

## 8. Logging and performance

Normal logs should report concise session results, not every frame or branch tick. Example (illustrative only):

```text
[MatureOnDebugSpawn] paste=42 family=BonbonTree parent=<id> world=<id>
[MatureOnDebugSpawn] completed: parent=4.5/4.5 children=5 mature=5 retries=0
[MatureOnDebugSpawn] partial: family=TowerKelp reason=native-placement-blocked
```

Verbose mode may include detected prefab ID, native ownership, attachment readiness, current/max maturity before/after, retries, slot progress, and termination reason. Avoid log spam on unsupported plants or absent DLC. Maintain no active global scanning when no tracked sessions exist. Do not depend on render frame rate or running the game in fast-forward. Test normal, accelerated, and paused/resumed simulation behavior.

## 9. Implementation sequence

1. Inspect local assembly/API, identify real hook signatures, verify installed DLCs, and document findings.
2. Set up a minimal independently buildable ONI mod with narrowly scoped paste attribution and family availability detection. Confirm ordinary plant creation is not attributed.
3. Implement the coordinator/runtime adapter for Bonbon first, because the reset is directly observed. Confirm maturity remains stable after initialization and normal subsequent growth.
4. Reuse that mechanism for Arbor, then progressive Ovagro and Tower Kelp. Add only the adapters needed by actual native topology.
5. Add cancellation, limits, duplicate/ownership guards, config, compatibility behavior, and structured diagnostics. Do not ship unbounded behavior even in an early prototype.
6. Build against the actual installed assemblies, deploy to an opt-in local mod directory, and provide test/rollback instructions. Preserve the existing YAML repository and user captures; do not enable the mod globally or edit game binaries.

## 10. Acceptance criteria

Use existing native/library templates and ordinary game operations on a disposable save. Do not add temporary diagnostic YAML libraries back into the production repository. Automated tests should cover pure attribution/session/state-machine logic where possible; native runtime behavior still requires in-game verification.

| ID | Scenario | Expected result |
|---|---|---|
| AC-01 | Bonbon paste in valid cold, illuminated, unobstructed habitat | Parent and all five native attached branches reach native maximum maturity; no resets after stable completion. |
| AC-02 | Arbor paste in valid habitat | Parent and all five native attached branches mature; native harvest/age mechanics remain intact. |
| AC-03 | Ovagro paste with sufficient legal space | Native horizontal expansion progresses to the legal maximum with mature attached vines, respecting actual constraints and native cap. |
| AC-04 | Tower Kelp paste with sufficient legal space | Native vertical expansion progresses to the legal maximum with mature attached stalks, respecting actual constraints and native cap. |
| AC-05 | Parent-only template vs existing explicit-child template | Correct native ownership and child count; no added duplicates/orphans caused by the mod. If an engine limitation prevents one case, document and fail safely. |
| AC-06 | Harvest one matured branch after completion | Regrowth starts at its normal value and proceeds at the vanilla rate; no further mod maturation. |
| AC-07 | Plant a supported tree conventionally or allow a wild/natural spawn | Entire plant develops at native rates. Existing trees nearby unaffected. |
| AC-08 | Paste ordinary live plants and seeds | Behavior unchanged from the native template library; no mod intervention. |
| AC-09 | Paste two or more supported parents, then perform another paste | Each session correctly attributed to its own actual parent/world; no cross-tree effects. |
| AC-10 | Obstruct a branch/vine/stalk position or use unsuitable habitat | No forced illegal placement, no resource/environmental bypass, no runaway retries. Partial/cancelled result logged if applicable. |
| AC-11 | Destroy, uproot or harvest during an active session | Safe cancellation or correctly bounded initial expansion; no replacement/regrowth maturation and no dangling callbacks. |
| AC-12 | Pause/resume, save/reload, world switch, game shutdown | No stale session, exception, persistent hook side effect, or unintended maturity action after load. Completed native maturity survives normal save/reload where the game supports it. |
| AC-13 | Disable mod or run without a relevant DLC | Vanilla behavior; no load failure, no cross-DLC assumptions. |
| AC-14 | Simulate missing/changed essential API | Fail closed, clear compatibility log, no global fallback. |
| AC-15 | Large multi-plant paste | Bounded per-session and aggregate work, no full-world scans or material performance regression. |

Record each as `PASS`, `FAIL`, `PARTIAL`, or `NOT TESTED`, with installed game build, enabled DLCs, relevant logs, and caveats. Do not report a successful compilation as proof of in-game success. If only Bonbon is verified, clearly distinguish it from the other family implementations.

## 11. Deliverables

- Buildable C# source code, project/solution, compatible `mod.yaml` / `mod_info.yaml` or actual metadata files required by the installed ONI mod loader, and a local build/deploy script or documented commands.
- Minimal dependency set; use installed game/Harmony references and document versions. Do not redistribute proprietary assemblies.
- README covering installation, settings, exact scope, local mod location, activation/deactivation, known limitations, and safe test procedure.
- `docs/implementation-notes.md` containing actual verified game symbols and lifecycle details, including whether the branch reset hypothesis was confirmed.
- Automated tests for separable pure logic, where feasible, plus an acceptance report distinguishing actual runtime observations from assumptions.
- Optional compiled mod artifact after successful local build, with clear version/build compatibility notes. Do not automatically publish to Workshop or push to the existing YAML repository.

## 12. Definition of done

A supported plant pasted with the optional mod active reaches full initial maturity, including all native legally generated child entities, while subsequent growth is vanilla. No ordinary plant, existing tree, conventionally planted tree, or unrelated world is modified. The implementation is scoped to the four allowlisted families and to native Debug paste attribution, and fails safely when ownership or lifecycle cannot be established.

If a native expansion delay, attachment mechanism, or other game restriction prevents immediate full initial maturity without bypassing normal placement/production rules, document that as a limitation rather than introducing an unrestricted fast-growth patch. The core YAML library must remain mod-free.

---

### Instructions to Claude Code

Implement against the local game installation and existing development environment. Begin with reconnaissance and a short implementation plan based on actual assembly inspection. Prefer proven runtime APIs and minimal, reversible patches. Make sensible local implementation decisions without repeatedly requesting approval; ask only if an essential dependency, game installation, or genuinely ambiguous requirement blocks progress. Do not claim an API exists or a feature works without verifying it. Keep the implementation in a separate project, preserve existing user work, and report all unresolved issues and actual test results at completion.
