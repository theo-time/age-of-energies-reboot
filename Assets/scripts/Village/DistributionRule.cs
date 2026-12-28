/// <summary>Who receives a resource from the common store, day after day.</summary>
public enum DistributionRule
{
  Nobody,   // The store is only for what the ruler builds and gives
  Needy,    // Those who have none left and find none
  Everyone  // Everybody lives from the store first
}

public static class DistributionRuleExtensions
{
  public static bool Allows(this DistributionRule rule, bool isNeedy)
  {
    return rule == DistributionRule.Everyone || (isNeedy && rule == DistributionRule.Needy);
  }
}
