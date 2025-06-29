
using System.Collections.Generic;

public class ResourceContainer
{
  private Dictionary<string, int> resources = new Dictionary<string, int>();
        resources["Wood"] = 10;
        resources["Stone"] = 5;

  public int GetAmount(string resource)
  {
    return resources.ContainsKey(resource) ? resources[resource] : 0;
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

  public Dictionary<string, int> GetAll() => new Dictionary<string, int>(resources);
}
