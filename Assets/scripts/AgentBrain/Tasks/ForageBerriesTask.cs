using UnityEngine;

/// <summary>
/// Task for foraging berries and eating them to reduce hunger.
/// Similar to ChopWoodTask but consumes berries to satisfy hunger need.
/// </summary>
public class ForageBerriesTask : Task
{
  public override TaskName name => TaskName.ForageBerries;

  private const float HungerReductionPerBerry = 4f;
  private const int BerriesPerHarvest = 50;

  private const int minimumBerriesLeftOnTile = 5; // Minimum berries to leave on tile after harvesting

  public ForageBerriesTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
  }

  protected override void Perform()
  {

    // Priority 1: If agent has berries in inventory and is hungry, eat them
    if (agent.resources.GetAmount(ResourceType.Berries) > 0 && agent.hunger > 0)
    {
      int berriesToEat = Mathf.Min(agent.resources.GetAmount(ResourceType.Berries), Mathf.CeilToInt(agent.hunger / HungerReductionPerBerry));
      agent.resources.Remove(ResourceType.Berries, berriesToEat);
      agent.hunger = Mathf.Max(0, agent.hunger - berriesToEat * HungerReductionPerBerry);
      agent.stopMoving();
      agent.logger?.LogInfo($" Ate {berriesToEat} berries to reduce hunger to {agent.hunger}.");

      return;
    }

    // Priority 2: If current tile has berries, collect them
    if (agent.currentTile.GetResourceAmount(ResourceType.Berries) > (minimumBerriesLeftOnTile + BerriesPerHarvest))
    {
      int numberBerriesHarvested = Mathf.Min(BerriesPerHarvest, agent.currentTile.GetResourceAmount(ResourceType.Berries) - minimumBerriesLeftOnTile);
      if (numberBerriesHarvested > 0)
      {
        agent.resources.Add(ResourceType.Berries, numberBerriesHarvested);
        agent.currentTile.RemoveResource(ResourceType.Berries, numberBerriesHarvested);
      }
      agent.stopMoving();
      agent.logger?.LogInfo($" Harvested {numberBerriesHarvested} berries from current tile. Remaining hunger: {agent.hunger}.");
      return;
    }

    // Priority 3: If target tile has berries, move toward it
    if (agent.targetTile?.GetResourceAmount(ResourceType.Berries) > (minimumBerriesLeftOnTile + BerriesPerHarvest))
    {
      agent.moveTowardsTile(agent.targetTile);
      agent.logger?.LogInfo($"Moving towards target tile {agent.targetTile.name} with {agent.targetTile.GetResourceAmount(ResourceType.Berries)} berries..");
      return;
    }

    agent.logger?.LogInfo($"No berries on target tile {agent.targetTile?.name}. Searching for nearby berries.");
    // Priority 4: Find a new tile with berries
    agent.Brain.FindResource(ResourceType.Berries, minimumBerriesLeftOnTile + BerriesPerHarvest);
  }

  protected override bool CheckIfComplete()
  {
    // Task completes when hunger is satisfied (below need threshold)
    return agent.hunger < agent.HungerThreshold;
  }
}
