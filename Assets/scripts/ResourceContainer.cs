
using System.Collections.Generic;

public class ResourceContainer
{
  private Dictionary<string, int> resources = new Dictionary<string, int>();

  // Constructor to initialize with a dictionary of resources
  public ResourceContainer(Dictionary<string, int> initialResources = null)
  {
    if (initialResources != null)
    {
      foreach (var kvp in initialResources)
      {
        resources[kvp.Key] = kvp.Value;
      }
    }
  }

  public int GetAmount(string resource)
  {
    return resources.ContainsKey(resource) ? resources[resource] : 0;
  }

  public Dictionary<string, int> getResources()
  {
    return new Dictionary<string, int>(resources);
  }

  public void Add(string resource, int amount)
  {
    if (!resources.ContainsKey(resource))
      resources[resource] = 0;
    resources[resource] += amount;
  }

  public bool Remove(string resource, int amount)
  {
    if (GetAmount(resource) >= amount)
    {
      resources[resource] -= amount;
      return true;
    }
    return false;
  }

  public bool HasResources(Dictionary<string, int> requiredResources)
  {
    foreach (var kvp in requiredResources)
    {
      if (!resources.ContainsKey(kvp.Key) || resources[kvp.Key] < kvp.Value)
        return false;
    }
    return true;
  }

  public void Consume(Dictionary<string, int> requiredResources)
  {
    foreach (var kvp in requiredResources)
    {
      if (resources.ContainsKey(kvp.Key))
      {
        resources[kvp.Key] -= kvp.Value;
        if (resources[kvp.Key] <= 0)
          resources.Remove(kvp.Key);
      }
    }
  }

  public Dictionary<string, int> GetAll() => new Dictionary<string, int>(resources);
}
