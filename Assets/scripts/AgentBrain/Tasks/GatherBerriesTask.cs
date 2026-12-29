/// <summary>
/// Base of the tasks that go out for berries: harvest here, else walk to the tile already found, else search.
/// What is worth a trip is decided by GameConfig.knowledge.minimumBerries.
/// </summary>
public abstract class GatherBerriesTask : Task
{
  private const int BerriesLeftOnTile = 5;

  protected GatherBerriesTask(Agent agent, TaskContext context, Need fulfilledNeed) : base(agent, context, fulfilledNeed)
  {
  }

  /// <summary>One step of gathering.</summary>
  /// <returns>InSight as long as there are berries here or close by</returns>
  protected SearchResult GatherBerries()
  {
    if (CanHarvestHere())
    {
      agent.stopMoving();
      GatherAction.Work(agent, agent.currentTile, ResourceType.Berries, BerriesLeftOnTile);
      return SearchResult.InSight;
    }

    if (CanHarvest(agent.targetTile))
    {
      agent.moveTowardsTile(agent.targetTile);
      return SearchResult.InSight;
    }

    return agent.Knowledge.Search(ResourceType.Berries);
  }

  /// <summary>A bush that was worth stopping for is picked to the end, even once it is no longer worth a trip.</summary>
  protected bool CanHarvestHere()
  {
    Tile tile = agent.currentTile;
    return CanHarvest(tile)
      || agent.Gathering.IsOn(tile, ResourceType.Berries)
        && tile.GetResourceAmount(ResourceType.Berries) > BerriesLeftOnTile && agent.MayUseTile(tile);
  }

  // The law is checked at every step: a tile can be closed while the villager is on the way
  protected bool CanHarvest(Tile tile)
  {
    return (object)tile != null && GridEnvironment.Instance.Land.IsWorthwhile(ResourceType.Berries, tile.GetResourceAmount(ResourceType.Berries)) && agent.MayUseTile(tile);
  }
}
