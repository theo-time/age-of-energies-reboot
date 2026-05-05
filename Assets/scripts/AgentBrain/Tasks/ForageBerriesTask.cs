using UnityEngine;

/// <summary>
/// Task for foraging berries and eating them to reduce hunger.
/// Similar to ChopWoodTask but consumes berries to satisfy hunger need.
/// </summary>
public class ForageBerriesTask : Task
{
  public override string Name => "ForageBerries";

  private const float HungerReductionPerBerry = 1f;
  private const int BerriesPerHarvest = 100;

  public ForageBerriesTask(Agent agent, TaskContext context = null) : base(agent, context)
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
      return;
    }

    // Priority 2: If current tile has berries, collect them
    if (agent.currentTile.Resources.GetAmount(ResourceType.Berries) > 0)
    {
      int numberBerriesHarvested = Mathf.Min(BerriesPerHarvest, agent.currentTile.Resources.GetAmount(ResourceType.Berries));
      agent.resources.Add(ResourceType.Berries, numberBerriesHarvested);
      agent.currentTile.Resources.Remove(ResourceType.Berries, numberBerriesHarvested);
      agent.stopMoving();
      return;
    }

    // Priority 3: If target tile has berries, move toward it
    if (agent.targetTile?.Resources.GetAmount(ResourceType.Berries) > 0)
    {
      agent.moveTowardsTile(agent.targetTile);
      return;
    }

    // Priority 4: Find a new tile with berries
    agent.findResource(ResourceType.Berries);
    // agent.stopMoving();
  }

  protected override bool CheckIfComplete()
  {
    // Task completes when hunger is satisfied (below need threshold)
    // Access threshold from Agent's config if available, otherwise use a safe default
    return agent.hunger < 70f; // TODO: Could be made configurable via GameConfig
  }
}
