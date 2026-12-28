/// <summary>
/// The only way villagers take resources from the land. The village's share goes to the common store,
/// the rest to the villager. When the store is full, the villager keeps everything.
/// </summary>
public static class GatherAction
{
  /// <returns>True if something was gathered</returns>
  public static bool Execute(Agent agent, Tile tile, ResourceType resourceType, int amount)
  {
    if (amount <= 0 || !tile.RemoveResource(resourceType, amount))
      return false;

    int taxDue = agent.TaxAccount.GetTaxDue(resourceType, amount, agent.Village.Policy.TaxRate);
    int taxPaid = agent.Village.Store.Deposit(resourceType, taxDue);

    agent.resources.Add(resourceType, amount - taxPaid);
    return true;
  }
}
