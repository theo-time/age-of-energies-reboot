# Age of Energies Reboot

Agent-based strategy/simulation game in Unity. Autonomous agents forage, rest, build homes, reproduce and die on a procedurally generated isometric grid. Today it is a simulation with debug panels: there are no player actions yet beyond moving the camera and changing the speed.

- Unity **6000.4.5f1**, URP 2D (17.4.0), C#. Packages: `Packages/manifest.json`.
- One assembly (`Assembly-CSharp`), no asmdefs, no namespaces, no automated tests.
- Input: both backends are enabled; game code uses the legacy `Input` API and IMGUI (`OnGUI`).
- Last documented 2026-12-28, after the `feat/opti-move-2` performance work was merged into `main`.

## Read this first

- **The scene with all the managers is a recovery scene, not `SampleScene`.** `Assets/Scenes/SampleScene.unity` (the only scene in Build Settings) has no `NaturalResourceManager`, `StatisticsManager` or `TileSelectionManager`, so in it resources never regrow and there is no statistics panel. The complete scenes are `Assets/_Recovery/0*.unity`; `0 (3).unity` is the newest. Until one is promoted to `Assets/Scenes/`, check which scene is open before judging behaviour.
- **`Assets/GameConfig.asset` holds the live values.** Defaults in `GameConfig.cs` differ from it and only apply to a new asset.
- `Assets/Logs/Runs/` is about 1.1 GB of git-ignored run logs. Exclude it from searches, along with `Library/`, `Temp/` and `build/`.
- `.instructions.md` (Copilot) is partly out of date: resources are now an enum, not strings; tasks run on brain ticks, not every `Update`; needs, rest and reproduction have changed. This file wins.
- Move, rename or delete assets together with their `.meta` file. Prefer the Unity Editor for scene and prefab edits.

## Code map (`Assets/scripts/`)

| Area | Files | Role |
|---|---|---|
| Time | `TimeManager.cs` | Fixed-tick loop, speed slider, `OnSimulationTick`, left debug panel |
| World | `GridEnvironment.cs`, `Tile.cs`, `IsometricUtils.cs` | Tile grid, Perlin resources, closest-tile search, projection |
| Regrowth | `NaturalResourceManager.cs` | Batched wood and berry replenishment |
| Resources | `ResourceType.cs`, `ResourceContainer.cs`, `ResourceAmount.cs` | `Wood`, `Berries`; inventories for tiles and agents |
| Agents | `Population.cs`, `Agent.cs` | Spawning and deaths; body state, movement, life cycle |
| AI | `AgentBrain/` | Needs, strategies, tasks, per-agent logger |
| Actions | `Actions/` | Static one-shot state changes (enter, exit, rest, set home, place site) |
| Buildings | `Buildings/` | `Building` base, `ConstructionSite`, `FarmHouse`, `BuildingData`, placement rules |
| Stats | `StatisticsManager.cs` | Snapshots every 60 ticks, right debug panel, CSV export (`SaveCSV` has no caller) |
| Input | `CameraController.cs`, `TileSelectionManager.cs` | Pan and zoom; tile hover (its `Update` is commented out) |
| Debug | `GridToIsoTester.cs`, `Assets/script.cs` | Projection markers; `script.cs` is an unused experiment |

Data: `Assets/GameConfig.asset`, `Assets/Resources/Buildings/FarmHouse.asset` (500 wood, houses 2).
Loaded by path from `Resources/`: `Prefabs/Blob` (the agent) and `Buildings/FarmHouse`. Renaming either breaks the game.

## Simulation loop

1. `TimeManager.Update` runs ticks until the target for the frame or 80% of the frame budget is reached. Each tick calls `SimTick()` on every agent, then `OnSimulationTick` (regrowth, statistics).
2. `Agent.SimTick`: age, hunger and energy, reproduction roll, brain tick if due, `Move()`, death check.
3. `Agent.LateUpdate` does rendering only: grid to iso position and sorting order.

Simulation logic belongs in ticks, never in `Update` or `Time.deltaTime`, or it will not scale with game speed (1 to 10,000 ticks/s).

**Brain ticks**: `AgentBrain.Tick()` runs every `brainTickRate` (5) simulation ticks with a random offset per agent, and on every tick when hunger is at least 90% of max or energy at most 10%. Work inside `Task.Perform()` therefore happens per *brain* tick. `buildingSpeed` and the `energyRestorePerTick*` settings are labelled "per tick" but apply per brain tick, as does chopping (1 wood).

A day is 300 ticks and is only displayed; nothing depends on it.

## Grid and rendering

- Simulation is in **grid space** (`gridPosition`, `Tile.GridPosition`). Isometric coordinates are for rendering only. Tile N covers N-0.5 to N+0.5.
- Convert with `IsometricUtils.GridToIso`, `IsoToGrid`, and `GridDirToIsoDir` for directions. The projection is 2:1.
- Sorting order is `-round(isoY * 1000)`. Sorting layers: `Default`, `Ground`, `Agent`.
- Movement is a straight line to the target. There is no pathfinding and there are no obstacles.
- For searches use `GridEnvironment.FindClosestTile(center, radius, predicate)`. It skips the center tile. `GetTileAtGridPos*` throws when out of bounds.
- Script order: `GridEnvironment` -100, `NaturalResourceManager` -50, `TimeManager` 0, `Population` and `StatisticsManager` 100. Managers are singletons via `Instance`.

## Agent AI: Need → Strategy → Task → Action

- **Need**: `IsFulfilled(agent)`. Intended order: Hunger, Rest, Shelter.
- **Strategy**: maps one need (matched by the string `FulfilledNeedName`) to a root task.
- **Task**: `Execute()` checks completion, calls `Perform()`, checks again. Override `Perform` and `CheckIfComplete`, not `Execute`.
- **CompositeTask**: queue of subtasks sharing a `TaskContext`; its own `CheckIfComplete` is the goal and can end it early.
- **Action**: static `Execute(...)` returning a success bool.

| Need | Unmet when (current config) | Root task |
|---|---|---|
| Hunger | hunger ≥ 30 | `ForageBerriesTask`: eat, else harvest, else go to target, else search |
| Rest | energy < 30 | `RestTask`: go home and sleep inside, or rest on the spot if homeless |
| Shelter | no `homeBuilding` | `BuildHouseTask`: claim a house with a free slot within 10 tiles, else choose a tile within 5, walk, chop 500 wood, place site, construct |

- Search is `AgentBrain.FindResource`: radius 4, otherwise random exploration that re-checks every 60 ticks and turns after 800.
- Interrupted tasks restart from scratch, because no task overrides `isResumable`. Collected wood stays in the inventory.
- `ForageTask` (stub), `SetHomeTask` and `MoveToHome` are not used by any strategy.

**To add a behaviour**: add a `TaskName`, write the task, add a `Need` and `Strategy` if required and register both in the `AgentBrain` constructor, then map the name in `StatisticsManager.GetTaskCategory`.
**To add a resource**: extend `ResourceType` at the end (values are serialized as integers), then update `GridEnvironment.GenerateEnvironment`, `NaturalResourceManager.InitializeResourceMaxAmounts`, `StatisticsManager.resourceTypes` and `Tile` visuals.
**To add a building**: subclass `Building`, create a `BuildingData` asset, and give both prefabs a child named `asset` with a `SpriteRenderer`. `BuildHouseTask` and `ChopWoodTask` are hard-coded to `FarmHouse`.

## Current model values (`GameConfig.asset`)

- Map 100×100, 10 starting agents in tiles 40 to 60. Wood 50 and berries 100 per tile where Perlin noise > 0.5.
- Hunger and energy both change by 0.005/tick. Death at hunger 100, energy 0, or age 1,000,000 ticks.
- Reproduction: one agent, 0.0001 chance per tick while hunger < 30. No parents, cost, age limit or population cap.
- Regrowth: each tile is checked every 6,000 ticks; it refills to max with probability equal to the 3×3 neighbourhood's fill ratio. Only tiles seeded at world generation regrow, and not under buildings.

## Assets

- Ground tiles: 32×32 px at 32 PPU, point filtered (`Sprites/isometric tileset`). Trees: Pixel Art Tree Pack, 100 PPU, point filtered.
- `house.png` and `constructionSite.png`: 100 PPU, bilinear, so not in the same pixel style.
- Agent: LPC male sprites with idle and walk in four directions, a blend tree driven by `MoveX`, `MoveY` and `isRunning`. The pack also has unused frames for slash, thrust, watering, sit and more.
- LPC art needs attribution (OGA-BY, CC-BY-SA or GPL, per file): keep its `credits/` folder. Check the other packs' terms before release.

## Conventions

- Two-space indent, braces on their own line. PascalCase types and methods, camelCase fields. Comments are mixed French and English.
- Tunable numbers go in `GameConfig`. Some still sit in tasks and `AgentBrain` as constants.
- Hot paths use `(object)x == null` to skip Unity's null check. That does not detect destroyed objects, so use it only where that cannot happen.
- Agent logs: `agent.logger?.LogInfo(...)`. Switch on file logs in `GameConfig > debug`; each run writes `Assets/Logs/Runs/<timestamp>/Agent_N.txt`. File logs grow very fast.
- Commits: `feat:`, `fix:`, `opti:`, `refacto:`, `improve:`.

## Known issues (found by reading the code, not by running it; 2026-12-28)

1. Fixed 2026-12-28: needs did not interrupt each other because each subclass redeclared `_priority`. Priority is now set only through the `Need` constructor; never redeclare it in a subclass.
2. **An agent can get stuck building.** If another agent finishes a house on the chosen tile first, `SetConstructionSiteTask` can neither place a site nor complete. Hunger and rest interrupt it, but it then returns to the same tile.
3. `ConstructBuildingTask.Perform` reads `agent.targetHomeTile.GetBuilding()` before its null check on `targetHomeTile`.
4. `AgentBrain.currentNeed` is never set, so state logs always show `Need=none`.
5. `TimeManager` backlog fields (`tickAccumulator`, `droppedTicks`) are never updated.
6. `FarmHouse.asset` still stores the cost as `resourceName: Wood`. The field is now `resourceType`, so it only works because `Wood` is enum value 0. Re-save the asset.

The owner's own backlog is `Assets/todo.txt`.
