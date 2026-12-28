using System.Collections.Generic;

/// <summary>
/// Everything a village has produced since the start: gathered on the land or harvested on its farms,
/// whoever kept it. Only counts, the resources themselves are elsewhere.
/// </summary>
public class Production
{
  private readonly Dictionary<ResourceType, int> totals = new Dictionary<ResourceType, int>();

  public int GetTotal(ResourceType resourceType) => totals.TryGetValue(resourceType, out int total) ? total : 0;

  public void Record(ResourceType resourceType, int amount)
  {
    totals[resourceType] = GetTotal(resourceType) + amount;
  }
}
