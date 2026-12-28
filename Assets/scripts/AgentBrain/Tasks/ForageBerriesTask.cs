using UnityEngine;

/// <summary>
/// Task for foraging berries and eating them to reduce hunger.
/// Similar to ChopWoodTask but consumes berries to satisfy hunger need.
/// </summary>
public class ForageBerriesTask : Task
{
  public override TaskName name => TaskName.ForageBerries;

  private const int maxBerriesPerHarvest = 50;

  private const int minimumBerriesLeftOnTile = 5; // Minimum berries to leave on tile after harvesting

  // Do not go toward a tile if there is not enough berries to harvest (considering minimum left on tile and hunger reduction)
  private const int minimumBerriesPerHarvest = minimumBerriesLeftOnTile + 10; // Minimum berries required on a tile to consider harvesting from it

  public ForageBerriesTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
  }

  protected override void Perform()
  {

    // Priority 1: If agent has berries in inventory and is hungry, eat them
    if (agent.resources.GetAmount(ResourceType.Berries) > 0 && agent.hunger > 0)
    {
      int berriesEaten = EatAction.EatOwnFood(agent);
      agent.stopMoving();
      agent.logger?.LogInfo($" Ate {berriesEaten} berries to reduce hunger to {agent.hunger}.");

      return;
    }

    // Priority 2: If current tile has berries, collect them
    if (CanHarvest(agent.currentTile))
    {
      int numberBerriesHarvested = Mathf.Min(maxBerriesPerHarvest, agent.currentTile.GetResourceAmount(ResourceType.Berries) - minimumBerriesLeftOnTile);
      GatherAction.Execute(agent, agent.currentTile, ResourceType.Berries, numberBerriesHarvested);
      agent.stopMoving();
      agent.logger?.LogInfo($" Harvested {numberBerriesHarvested} berries from current tile. Remaining hunger: {agent.hunger}.");
      return;
    }

    // Priority 3: If target tile has berries, move toward it
    if (CanHarvest(agent.targetTile))
    {
      agent.moveTowardsTile(agent.targetTile);
      agent.logger?.LogInfo($"Moving towards target tile {agent.targetTile.name} with {agent.targetTile.GetResourceAmount(ResourceType.Berries)} berries..");
      return;
    }

    agent.logger?.LogInfo($"No berries on target tile {agent.targetTile?.name}. Searching for nearby berries.");
    // Priority 4: Find a new tile with berries
    Tile found = agent.Brain.FindResource(ResourceType.Berries, minimumBerriesPerHarvest);

    // Priority 5: Nothing nearby after searching for a while, so eat from the common store
    if (found == null && agent.hunger >= agent.StoreMealHungerThreshold)
    {
      int foodEaten = EatAction.EatFromStore(agent);
      if (foodEaten > 0)
        agent.logger?.LogInfo($"Ate {foodEaten} food from the common store.");
    }
  }

  // The law is checked at every step: a tile can be closed while the villager is on the way
  private bool CanHarvest(Tile tile)
  {
    return (object)tile != null && tile.GetResourceAmount(ResourceType.Berries) > minimumBerriesPerHarvest && agent.MayUseTile(tile);
  }

  protected override bool CheckIfComplete()
  {
    // Task completes when hunger is satisfied (below need threshold)
    return agent.hunger < agent.HungerThreshold;
  }
}
