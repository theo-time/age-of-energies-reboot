using UnityEngine;

/// <summary>
/// Eating, from the villager's own food or from the common store. One unit of food removes one point of hunger.
/// </summary>
public static class EatAction
{
  /// <returns>Food eaten</returns>
  public static int EatOwnFood(Agent agent)
  {
    int eaten = Mathf.Min(agent.resources.GetAmount(ResourceType.Berries), Mathf.CeilToInt(agent.hunger));
    if (eaten > 0)
      agent.resources.Remove(ResourceType.Berries, eaten);
    return Eat(agent, eaten);
  }

  /// <summary>Eats from the common store, if the ruler's distribution allows it.</summary>
  /// <param name="isNeedy">The villager has nothing left and finds nothing</param>
  /// <returns>Food eaten</returns>
  public static int EatFromStore(Agent agent, bool isNeedy)
  {
    if (!agent.Village.Policy.GetDistribution(ResourceType.Berries).Allows(isNeedy))
      return 0;
    return Eat(agent, agent.Village.Store.Withdraw(ResourceType.Berries, Mathf.CeilToInt(agent.hunger)));
  }

  private static int Eat(Agent agent, int food)
  {
    if (food > 0)
      agent.hunger = Mathf.Max(0f, agent.hunger - food);
    return food;
  }
}
