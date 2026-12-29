/// <summary>
/// The only way villagers take resources from the land. The village's share goes to the common store,
/// the rest to the villager. When the store is full, the villager keeps everything.
/// </summary>
public static class GatherAction
{
  /// <summary>One moment of work on a tile. Units come one by one, at the pace set in GameConfig.</summary>
  /// <param name="leaveOnTile">What must stay on the tile</param>
  public static void Work(Agent agent, Tile tile, ResourceType resourceType, int leaveOnTile = 0)
  {
    float work = agent.Rates.GetGatheringPerTick(resourceType) * agent.Brain.ElapsedTicks;
    agent.ShowWork(resourceType == ResourceType.Berries ? VillagerPose.Pick : VillagerPose.Chop);
    int units = agent.Gathering.Work(tile, resourceType, work);
    int available = tile.GetResourceAmount(resourceType) - leaveOnTile;
    Execute(agent, tile, resourceType, units < available ? units : available);
  }

  /// <returns>True if something was gathered</returns>
  public static bool Execute(Agent agent, Tile tile, ResourceType resourceType, int amount)
  {
    if (amount <= 0 || !tile.RemoveResource(resourceType, amount))
      return false;

    agent.Village.Production.Record(resourceType, amount);

    // Villagers who no longer obey keep everything
    float taxRate = agent.Loyalty.Obeys ? agent.Village.Policy.TaxRate : 0f;
    int taxDue = agent.TaxAccount.GetTaxDue(resourceType, amount, taxRate);
    int taxPaid = agent.Village.Store.Deposit(resourceType, taxDue);

    agent.resources.Add(resourceType, amount - taxPaid);
    return true;
  }
}
