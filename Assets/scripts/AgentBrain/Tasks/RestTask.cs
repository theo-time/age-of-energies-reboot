using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Composite task for resting to restore energy.
/// If agent has a home: goes to home, enters, rests inside, then exits.
/// If no home: rests in place.
/// </summary>
public class RestTask : CompositeTask
{
  public override TaskName name => TaskName.Rest;

  private GameConfig config;

  public RestTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
    config = agent.Brain.Config;

    // If agent has a home, go there to rest
    if (agent.HasHome())
    {
      if (agent.homeBuilding.Tile == null)
      {
        Debug.LogWarning("RestTask initialization failed: Agent has home flag but homeBuilding.Tile is null.");
        return;
      }
      // Add home tile to context for MoveToTileTask
      this.context.Set("TargetTile", agent.homeBuilding.Tile);

      // Somebody who had a meal at home is still inside
      if (!agent.isInHome)
      {
        subTasks.Enqueue(new MoveToTileTask(agent, this.context, "TargetTile"));
        subTasks.Enqueue(new EnterHomeTask(agent, this.context));
      }
      subTasks.Enqueue(new PerformRestTask(agent, this.context));
      subTasks.Enqueue(new ExitHomeTask(agent, this.context));

      agent.logger?.LogInfo("Rest strategy: Going home to rest");
    }
    else
    {
      // No home, rest in place
      subTasks.Enqueue(new PerformRestTask(agent, this.context));
      agent.logger?.LogInfo("Rest strategy: Resting in place (no home)");
    }
  }

  protected override bool CheckIfComplete()
  {
    // Goal: agent is fully rested
    bool isFullyRested = RestAction.IsFullyRested(agent, config);

    // Safety: ensure resting flag is cleared when goal achieved
    if (isFullyRested && agent.isResting)
    {
      RestAction.StopResting(agent);
      agent.logger?.LogInfo("RestTask complete, clearing resting flag.");
    }

    return isFullyRested;
  }
}
