using UnityEngine;

/// <summary>
/// Base of the tasks that go out for berries: harvest here, else walk to the tile already found, else search.
/// </summary>
public abstract class GatherBerriesTask : Task
{
  private const int MaxBerriesPerHarvest = 50;
  private const int BerriesLeftOnTile = 5;
  // Not worth going to a tile with less than this
  private const int MinimumBerriesOnTile = BerriesLeftOnTile + 10;

  protected GatherBerriesTask(Agent agent, TaskContext context, Need fulfilledNeed) : base(agent, context, fulfilledNeed)
  {
  }

  /// <summary>One step of gathering.</summary>
  /// <returns>False when no berries are known nearby: the villager wanders in search of some</returns>
  protected bool GatherBerries()
  {
    if (CanHarvest(agent.currentTile))
    {
      int harvested = Mathf.Min(MaxBerriesPerHarvest, agent.currentTile.GetResourceAmount(ResourceType.Berries) - BerriesLeftOnTile);
      GatherAction.Execute(agent, agent.currentTile, ResourceType.Berries, harvested);
      agent.stopMoving();
      agent.logger?.LogInfo($" Harvested {harvested} berries from current tile. Remaining hunger: {agent.hunger}.");
      return true;
    }

    if (CanHarvest(agent.targetTile))
    {
      agent.moveTowardsTile(agent.targetTile);
      return true;
    }

    return agent.Brain.FindResource(ResourceType.Berries, MinimumBerriesOnTile) != null;
  }

  // The law is checked at every step: a tile can be closed while the villager is on the way
  private bool CanHarvest(Tile tile)
  {
    return (object)tile != null && tile.GetResourceAmount(ResourceType.Berries) > MinimumBerriesOnTile && agent.MayUseTile(tile);
  }
}
