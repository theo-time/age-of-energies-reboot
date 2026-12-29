# Age of Energies Reboot

Agent-based strategy/simulation game in Unity. Autonomous villagers forage, rest, build homes, keep warm, work, reproduce, die or leave on a procedurally generated isometric grid. The player is the sovereign: they set the tax, close land and place public buildings, but never control a villager. Win: someone still lives in the village after year 10; the player can then continue with the same village (`GameSession.Continue`), until nobody is left. Loss: nobody is left.

- Unity **6000.4.5f1**, URP 2D (17.4.0), C#. Packages: `Packages/manifest.json`.
- One assembly (`Assembly-CSharp`), no asmdefs, no namespaces. EditMode tests in `Assets/Editor/Tests/` cover the plain classes (calendar, hearth, store, policy, crop, loyalty, end of game).
- Input: both backends are enabled; game code uses the legacy `Input` API. The game interface is UI Toolkit (`Assets/UI/`); the IMGUI debug panels are hidden, F1 or the "Stats" button shows them.
- Last documented 2026-12-29, with version 1 (cards V1-1 to V1-10), on the stacked branches `chore/main-scene` to `feat/v1-10-win-and-loss`, then the playtest adjustments: `fix/camera-jump`, `feat/village-log`, `feat/village-health`, `feat/winter-snow`, `feat/statistics-shortcut`, `feat/store-distribution`, `feat/village-centre`, `feat/bigger-forest`, `feat/continue-after-win`, `opti/map-rendering`, `feat/villager-knowledge`, then the time scales: `feat/balance-tools`, `feat/time-units`, `feat/berry-picking`, `feat/time-scales`, `feat/sensitivity-table`.

## Read this first

- **The game scene is `Assets/Scenes/Main.unity`**, the only one in Build Settings. It was promoted from `Assets/_Recovery/0 (3).unity` and has every manager. `SampleScene.unity` and the recovery scenes are older and incomplete or unused: don't judge behaviour in them.
- **`Assets/GameConfig.asset` holds the live values.** Defaults in `GameConfig.cs` differ from it and only apply to a new asset.
- `Assets/Logs/Runs/` is about 1.1 GB of git-ignored run logs. Exclude it from searches, along with `Library/`, `Temp/` and `build/`.
- `.instructions.md` (Copilot) is partly out of date: resources are now an enum, not strings; tasks run on brain ticks, not every `Update`; needs, rest and reproduction have changed. This file wins.
- Move, rename or delete assets together with their `.meta` file. Prefer the Unity Editor for scene and prefab edits.

## Code map (`Assets/scripts/`)

| Area | Files | Role |
|---|---|---|
| Time | `TimeManager.cs`, `GameCalendar.cs`, `SimulationRates.cs` | Fixed-tick loop, pause, `OnSimulationTick`; days, seasons, years and their events; settings converted to amounts per tick |
| Session | `GameSession.cs`, `GameReport.cs` | Win, loss, restart, story of the game for the end screen |
| World | `GridEnvironment.cs`, `Tile.cs`, `IsometricUtils.cs` | Tile grid, resources, closest-tile search, footprints, list of buildings, projection |
| Map drawing | `Map/` | `MapView` draws ground, fields, trees, bushes, closed land and highlight in grouped meshes (`MapLayer`, `MapChunk`) |
| Regrowth | `NaturalResourceManager.cs` | Batched wood and berry replenishment, scaled by season |
| Resources | `ResourceType.cs`, `ResourceContainer.cs`, `ResourceAmount.cs` | `Wood`, `Berries` (shown as "food"); inventories |
| Village | `Village/` | Policy, orders, common store and its distribution, gifts, public works, tax, loyalty, production totals |
| Agents | `Population.cs`, `Agent.cs` | Spawning, deaths and departures; body state, movement, life cycle |
| AI | `AgentBrain/` | Needs, strategies, tasks, per-agent logger |
| Knowledge | `Knowledge/` | `LandMap` (truth, summed up by place), `PlaceMemory` (what one villager believes), `VillagerKnowledge` (look, talk, search), `PlaceChooser`, `VillagersByPlace` |
| Actions | `Actions/`, `GatheringWork.cs` | Static one-shot state changes (gather, eat, enter, rest, set home, place site) |
| Buildings | `Buildings/`, `HeatingSystem.cs` | `Building` base, sites, `FarmHouse` (home), `PublicBuilding` (granary), `Workplace` and `CropField` (farm), `VillageCenter`, `HomeSiteChooser`, `Hearth`, placement rules |
| Interface | `UI/` | `SovereignPanel` (left and top), `VillagePanel` (bars and charts, right), `VillageLog` (bottom right), `EndScreen`, `LineChart`, map tools, closed land overlay |
| Stats | `StatisticsManager.cs`, `VillageHistory.cs` | Snapshots every 60 ticks, one record per day for the charts, right debug panel, CSV export (`SaveCSV` has no caller) |
| Paths | `FootPaths.cs`, `Map/GroundWear.cs` | Grass becomes a path where villagers often walk, and grows back, rendering only |
| Season look | `SnowCover.cs` | Autumn leaves, snow on ground and plants in winter, rendering only |
| Input | `CameraController.cs`, `DragGesture.cs`, `TileSelectionManager.cs` | Pan and zoom; tile hover (its `Update` is commented out) |
| Balance tools | `Assets/Editor/Balance/` | Coherence sheet, comparison runs, sensitivity table (Window > Game Balance) |
| Debug | `GridToIsoTester.cs`, `Assets/script.cs` | Projection markers; `script.cs` is an unused experiment |

Data: `Assets/GameConfig.asset`, `Assets/Resources/Buildings/`: `FarmHouse.asset` (the villagers' home: 200 wood, houses 2), `Granary.asset` (500 wood, +2,000 food storage), `CropField.asset` (the farm: 300 wood, 3x3 cleared tiles), `VillageCenter.asset` (free, 3x3, set in `GameConfig.buildings.villageCenter`). `GameConfig.buildings` lists them.
Loaded by path from `Resources/`: `Prefabs/Blob` (the agent). Renaming it breaks the game.

## Simulation loop

1. `TimeManager.Update` runs ticks until the target for the frame or 80% of the frame budget is reached. Each tick advances the calendar (its events fire first), calls `SimTick()` on every agent, then `OnSimulationTick` (regrowth, heating, statistics, end of game). `TimeManager.RunTicks(n)` runs ticks at once, for tests and balance runs.
2. `Agent.SimTick`: age, hunger, energy and warmth, daily loyalty, reproduction roll, brain tick if due, `Move()`, death check.
3. `Agent.LateUpdate` does rendering only: grid to iso position and sorting order.

Simulation logic belongs in ticks, never in `Update` or `Time.deltaTime`, or it will not scale with game speed (1 to 10,000 ticks/s).

**Brain ticks**: `AgentBrain.Tick()` runs every `brainTickRate` (5) simulation ticks with a random offset per agent. Work done inside `Task.Perform()` must be proportional to `agent.Brain.ElapsedTicks`, so that changing `brainTickRate` does not change how fast villagers work.

**Time units**: settings are in hours, days, years and waking days, never in ticks. `SimulationRates` (`TimeManager.Instance.Rates`, `agent.Rates`) is the only place that converts them. A waking day is the time one villager is awake in a day: use it for work (`GetWorkPerTick`, `GetGatheringPerTick`, `BuildingData.WorkDays`).

A day is 2,400 ticks (100 per hour), a season 5 days, a year 20 days (48,000 ticks). There is no night: each villager sleeps about once a day, when tired. Subscribe to `TimeManager.Instance.Calendar` events for anything seasonal.

## Balance tools

**Window > Game Balance**. Change a setting, then check in this order:

1. **Coherence** (`BalanceSheet`): durations side by side, the yearly time budget and the rules between settings. `BalanceSheetTests` checks the same rules on `GameConfig.asset`: add a rule for every new duration.
2. **Runs** (`BalanceRunner`): plays 6 standard maps in Play Mode without a player and saves a report in `BalanceReports/`, to compare with another. Same seed and settings give the same result. From the command line: `BalanceRunner.Run(new BalancePlan { name = "...", maps = BalancePlan.StandardMaps() })`.
3. **Sensitivity**: moves each setting of `BalancePlan.MainSettings` by 20% and shows what follows.

Runs change `GameConfig` in memory and put it back. Leave Play Mode first: they replace the current game.

## Grid and rendering

- Simulation is in **grid space** (`gridPosition`, `Tile.GridPosition`). Isometric coordinates are for rendering only. Tile N covers N-0.5 to N+0.5.
- Convert with `IsometricUtils.GridToIso`, `IsoToGrid`, and `GridDirToIsoDir` for directions. The projection is 2:1.
- Sorting order is `-round((isoY - middle of the map) * 1000)`, with less precision on maps above about 125 tiles, because Unity keeps it on 16 bits (`IsometricUtils.SetMapSize`). Sorting layers: `Default`, `Ground`, `Agent`.
- A `Tile` has no sprites of its own: it tells `MapView` what it looks like. `FlatLayer` groups 16x16 tiles in one mesh; `StandingLayer` groups trees, and bushes in a second one, by row (same x + y, so same depth), so that villagers still pass in front and behind. Never add a `SpriteRenderer` per tile: with 80x80 tiles that cost 22 ms per frame zoomed out, against 2.5 ms now. Buildings and villagers are few and keep their own `SpriteRenderer`.
- All sprites of a layer must be in `Assets/Sprites/MainAtlas.spriteatlasv2` (no rotation, no compression). Ground is a `GroundType` per tile (looks only): `MapView` picks one of 4 pictures, then each type spreads over the edge of those before it in the enum with a picture chosen by `GroundMap` and `GroundEdges`. `MapView` redraws for at most 2 ms per frame; the rest waits. After switching branches, repack the atlas if sprites are missing. Redraw both with `ArtSource/ground.py`. What stands on it (trees, bushes) has its pivot where it touches the ground.
- Unity's tilemaps were tried: about 5 ms at every zoom, because what is off screen is drawn too.
- Villagers go straight to their target if nothing is in the way, else `WalkMap` (A* on the tiles) finds the turns. `Walk` follows them and searches again when something is built. Buildings with `BlocksWay` block all their tiles but the entrance, and water blocks too. Whoever stands on a blocked tile can walk out of it; without any way they go straight through, so nobody gets stuck.
- A building stands on a square of `BuildingData.Size` tiles (`Footprint`): squares only, because one sorting order per picture is only right for squares. `building.Tile` is its entrance, in the middle of the side of low x (front left on screen): villagers enter, build and live there. The tile in front stays free, and so does the paved square around the city hall (`Tile.IsKeptFree`). `WalkMap.CanBlock` refuses a building that would close off any place. The object itself is in the middle of the square.
- `BuildingData.look` and `siteLooks` (construction stages) hold the pictures, plain and snowy, drawn by `ArtSource/` for the size of the building. A building without them keeps the sprite of its prefab.
- For searches use `GridEnvironment.FindClosestTile(center, radius, predicate)`. It skips the center tile. `GetTileAtGridPos*` throws when out of bounds.
- Script order: `GridEnvironment` -100, `NaturalResourceManager` -50, `TimeManager` 0, `Population` and `StatisticsManager` 100. Managers are singletons via `Instance`.

## Village and ruler

- **`VillageOrders` is the only way to change a village** (`SetTaxRate`, `SetClosed`, `SetDistribution`, `Give`, `PlaceBuilding`). The player interface calls it; an AI ruler would call the same methods; a sandbox calls nothing (`GameConfig.session.endless` removes win and loss). Checks belong there, not in the interface.
- Villagers only see the read-only `IVillagePolicy`, and reach their village through `agent.Village`, never `Village.Instance`.
- `GatherAction` is the only way to take resources from the land: it pays the tax into `CommonStore`. A full store leaves the rest to the villager.
- The common store is the ruler's. Villagers only take from it what the `DistributionRule` of the resource allows (Nobody by default, Needy, Everyone): `EatAction.EatFromStore` and `HeatingSystem` check it. `Gifts` gives a share to everybody and raises loyalty, once per 5 days and resource.
- The village centre (`PublicWorks.Center`) is placed once through `PlaceBuilding`, free and at once. `SovereignPanel` pauses the game at the start until it is placed. `HomeSiteChooser` scores home sites around it; without a centre, villagers settle near where they stand.
- `PublicWorks` holds the open sites and the `Workplace`s. Building effects come from `BuildingData` (`FoodStorage`, `Size`, `BlocksWay`, `ClearsLand`) or from a `Workplace` subclass.
- `Loyalty` moves once a day. Below 40 a villager ignores closed land and pays no tax; below 20 they walk off the map (counted as a departure, not a death). `agent.MayUseTile` and `GatherAction` are the two places that check it.
- Whatever tells the story of the village listens to `Population.Born`, `Died`, `Departed`, `PublicWorks.Finished` and the calendar events, as `VillageLog` does.
- To add a curve: add a `VillageMetric`, record it in `VillageHistory`, then list it in `VillagePanel.CreatePages`.
- Map tools: subclass `MapTool` and give it to `MapToolController.Select`. Register anything that blocks the mouse with `PointerOverUI`.

## Agent AI: Need → Strategy → Task → Action

- **Need**: `IsFulfilled(agent)`. The order is the `NeedPriority` enum; pass it to the `Need` constructor and never redeclare it.
- **Strategy**: maps one need (matched by the string `FulfilledNeedName`) to a root task.
- **Task**: `Execute()` checks completion, calls `Perform()`, checks again. Override `Perform` and `CheckIfComplete`, not `Execute`.
- **CompositeTask**: queue of subtasks sharing a `TaskContext`; its own `CheckIfComplete` is the goal and can end it early.
- **Action**: static `Execute(...)` returning a success bool.

| Need | Unmet when (current config) | Root task |
|---|---|---|
| Departure | loyalty < 20 | `LeaveMapTask`: walk to the closest edge and leave for good |
| Starvation | hunger ≥ 60 | same as Hunger |
| Exhaustion | energy < 10 + what the walk home needs (`agent.EnergyToReachHome`), so the trip home starts earlier when far away | same as Rest |
| Hunger | hunger ≥ 18 (`daysBetweenMeals` = 1) | `ForageBerriesTask`: eat, else harvest, else go to target, else search; eats from the store first (rule Everyone), or from hunger 50 when nothing is near (rule Needy) |
| Rest | energy fell below 30 and is not full again (`agent.IsTired`) | `RestTask`: go home and sleep inside, or rest on the spot if homeless |
| Warmth | not enough heating wood at home (autumn, winter) | `GatherHeatingWoodTask` |
| Shelter | no `homeBuilding` | `BuildHouseTask`: go back to own site, else claim a house or orphan site within 10 tiles, else chop 200 wood, choose a tile, place site, construct |
| FoodReserve | autumn, carries less than 90 food (5 days) | `StockFoodTask`: gather; after a third of a day of fruitless search, give up for 2 days |
| Job | own workplace has work, or one is hiring | `WorkAtWorkplaceTask` |
| PublicWork | the village has an open site | `ConstructBuildingTask` on the closest site |

- Search is `agent.Knowledge.Search(resource)`. A place is 5x5 tiles. On entering a place, a villager sees it and the 8 around it, and exchanges memories with up to 3 villagers there (newest news wins; newborns learn from their parent that way). Search goes to the closest tile in sight, else to the place with the lowest price in `PlaceChooser` (distance, home, age of the news, unknown or empty), else explores. Nothing is computed between two places.
- Villagers only read `LandMap` for places in sight. Tiles report every change to it, so totals and tile counts are free: never scan all tiles on a regular basis (statistics did, and took most of the tick time).
- Berries are picked one by one (`GatherAction.Work`), with an animation (`Agent.ShowWork`). After a meal, villagers keep picking until they carry 2 days of food (`provisionDays`), if the bush has it.
- At 0 energy a villager collapses: asleep on the spot, brain stopped, until energy is back to 30. Nobody dies of exhaustion.
- Interrupted tasks restart from scratch, because no task overrides `isResumable`. Collected wood stays in the inventory, and an unfinished home stays linked to its builder (`agent.homeSite`).
- `ForageTask` (stub), `SetHomeTask` and `MoveToHome` are not used by any strategy.

**To add a behaviour**: add a `TaskName`, write the task, add a `Need` (at its place in `NeedPriority`) and `Strategy` if required and register both in the `AgentBrain` constructor, then map the name in `StatisticsManager.GetTaskCategory`.
**To add a resource**: extend `ResourceType` at the end (values are serialized as integers), then update `KnowledgeConfig.GetMinimumAmounts`, `GridEnvironment.GenerateEnvironment`, `NaturalResourceManager.InitializeResourceMaxAmounts`, `StatisticsManager.resourceTypes` and `Tile` visuals.
**To add a public building**: create a `BuildingData` asset, use `PublicBuilding` on the prefab (or subclass `Workplace` if it needs workers), give both prefabs a child named `asset` with a `SpriteRenderer`, and add the asset to `GameConfig.buildings.publicBuildings`. The panel shows its button by itself.

## Current model values (`GameConfig.asset`)

First guesses, to be tuned by playing.

- Map 80×80, 20 starting villagers in tiles 35 to 45. 1,600 tiles with wood (50) and 1,000 with berries (100), on the densest noise. 350 desert and 250 rock tiles where nothing grows, looks only and drawn without changing the random numbers of the simulation. Water exists, villagers walk around it, but it stays at 0 for now.
- 360 food a year (18 a day), one meal a day. Awake 16 hours, asleep 8 (12 without a home). Death at hunger 100 (5.6 days), warmth 0, or 55 years.
- In a waking day: walk 64 tiles, pick 500 berries, or chop 250 wood. Any building takes one villager 1.5 waking days.
- Reproduction: one agent, 0.22 children a year while no meal is late (`Agent.IsFertile`). No parents, cost, age limit or population cap.
- Regrowth: each tile is checked 3 times a year; it refills to max with a probability that goes from 3% on bare land (`bareLandRegrowthChance`) to 100% with the 3×3 neighbourhood's fill ratio (`Regrowth`), times the season multiplier (0 in winter). Only tiles seeded at world generation regrow, and not under buildings.
- Winter: a lived-in house burns 150 wood over the season, from its people's inventories, and from the store as the distribution rule allows. 3.7 days without a fire kill.
- Gifts: 20 food or 25 wood each, +5 loyalty. Homes: within 12 tiles of the centre.
- Store: 500 food, wood unlimited. Tax starts at 20%, 50% at most.
- Farm: 2 workers, 4 waking days of work each in spring and summer, up to 1,440 food over the autumn. What the store has no room for by winter is lost.
- Loyalty: starts at 70; +3 a day fed, warm and housed; -6 when hunger > 60; -0.15 per tax point above 20%.

## Assets

- Ground, trees and bushes: `Sprites/Nature`, 64 PPU, made with `ArtSource/` (see its README): never edit them by hand, export them again. The Pixel Art Tree Pack, `Sprites/Berries`, `Sprites/Seasons` and `ground_paved.png` are no longer used.
- `house.png` and `constructionSite.png`: 100 PPU, bilinear, so not in the same pixel style.
- `ChimneySmoke`, on a child of `Farm.prefab`, shows while the `Hearth` of the house is lit. Its place is the top of the chimney in `ArtSource/models.py`: move both together.
- Villagers: 4 looks, one texture each in `Assets/Sprites/Villagers/`, cut by `VillagerSheet` (8 directions, 21 frames: idle, walk, chop, build, pick). `VillagerView` on the child of `Blob.prefab` plays them; tasks and actions call `agent.ShowWork`. There is no Animator.
- The LPC male sprites and their animations are no longer used. They need attribution (OGA-BY, CC-BY-SA or GPL, per file) if they come back: keep their `credits/` folder. Check the other packs' terms before release.

## Conventions

- Two-space indent, braces on their own line. PascalCase types and methods, camelCase fields. Comments are mixed French and English.
- Rules that can live without a scene go in plain classes (`GameCalendar`, `Crop`, `Loyalty`, `CommonStore`) with an EditMode test.
- Tunable numbers go in `GameConfig`. Some still sit in tasks and `AgentBrain` as constants.
- Hot paths use `(object)x == null` to skip Unity's null check. That does not detect destroyed objects, so use it only where that cannot happen.
- Agent logs: `agent.logger?.LogInfo(...)`. Switch on file logs in `GameConfig > debug`; each run writes `Assets/Logs/Runs/<timestamp>/Agent_N.txt`. File logs grow very fast.
- Commits: `feat:`, `fix:`, `opti:`, `refacto:`, `improve:`.

## Known issues (2026-12-29)

1. With scarce resources, most deaths are starvation of housed villagers: homes stay where they are when the land around is picked bare. Without a ruler, ordinary maps grow to 80 to 90 villagers in 8 to 10 years, then start to decline when the berries are picked bare; scarce maps lose about 90% of theirs around years 6 and 7 (`BalanceReports/fewer-births-10-years.json`; `new-values-10-years.json` is the same with births at 0.27). The sensitivity table (`BalanceReports/sensitivity.json`, births at 0.27, 3 ordinary maps, so small differences are noise) points to food against births: 20% less food eaten, fewer children, slower walking, faster regrowth or more berry tiles soften the crash. Starving villagers look for food before resting, so they collapse often.
2. `AgentBrain.currentNeed` is never set, so state logs always show `Need=none`.
3. `TimeManager` backlog fields (`tickAccumulator`, `droppedTicks`) are never updated.
4. Harmless warning now and then: "already inside a building".
5. When an agent dies or leaves, the next one in the list misses one tick (`TimeManager.RunSimulationTick` iterates while the list shrinks).

The owner's own backlog is `Assets/todo.txt`.
