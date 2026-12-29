using UnityEngine;

/// <summary>
/// Base of the tasks that go out for berries: harvest here, else walk to the tile already found, else search.
/// What is worth a trip is decided by GameConfig.knowledge.minimumBerries.
/// </summary>
public abstract class GatherBerriesTask : Task
{
  private const int MaxBerriesPerHarvest = 50;
  private const int BerriesLeftOnTile = 5;

  protected GatherBerriesTask(Agent agent, TaskContext context, Need fulfilledNeed) : base(agent, context, fulfilledNeed)
  {
  }

  /// <summary>One step of gathering.</summary>
  /// <returns>InSight as long as there are berries here or close by</returns>
  protected SearchResult GatherBerries()
  {
    if (CanHarvest(agent.currentTile))
    {
      int harvested = Mathf.Min(MaxBerriesPerHarvest, agent.currentTile.GetResourceAmount(ResourceType.Berries) - BerriesLeftOnTile);
      GatherAction.Execute(agent, agent.currentTile, ResourceType.Berries, harvested);
      agent.stopMoving();
      agent.logger?.LogInfo($" Harvested {harvested} berries from current tile. Remaining hunger: {agent.hunger}.");
      return SearchResult.InSight;
    }

    if (CanHarvest(agent.targetTile))
    {
      agent.moveTowardsTile(agent.targetTile);
      return SearchResult.InSight;
    }

    return agent.Knowledge.Search(ResourceType.Berries);
  }

  // The law is checked at every step: a tile can be closed while the villager is on the way
  protected bool CanHarvest(Tile tile)
  {
    return (object)tile != null && GridEnvironment.Instance.Land.IsWorthwhile(ResourceType.Berries, tile.GetResourceAmount(ResourceType.Berries)) && agent.MayUseTile(tile);
  }
}
