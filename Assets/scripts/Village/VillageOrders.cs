using UnityEngine;

/// <summary>
/// Everything a ruler can decide. This is the only way to change a village's policy: the player interface
/// calls it today, an AI ruler can call the same methods later, and a sandbox simply never does.
/// Orders are checked here, so no ruler can bypass the rules of the game.
/// </summary>
public class VillageOrders
{
  private readonly VillagePolicy policy;
  private readonly GameConfig config;

  public float MaxTaxRate => config.village.maxTaxRate;

  public VillageOrders(VillagePolicy policy, GameConfig config)
  {
    this.policy = policy;
    this.config = config;
  }

  public void SetTaxRate(float rate)
  {
    policy.TaxRate = Mathf.Clamp(rate, 0f, MaxTaxRate);
  }

  /// <summary>Forest law: closes a tile, or opens it again.</summary>
  public void SetClosed(Vector2Int gridPosition, bool closed)
  {
    policy.SetClosed(gridPosition, closed);
  }
}
