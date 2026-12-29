using UnityEngine;

/// <summary>
/// Tiredness that has become serious: the villager goes to rest while there is still enough energy for the way home,
/// rather than collapse on the way.
/// </summary>
public class ExhaustionNeed : Need
{
  private readonly GameConfig config;

  public ExhaustionNeed(GameConfig config) : base(NeedPriority.Exhaustion)
  {
    this.config = config;
  }

  public override string Name => "Exhaustion";

  public override bool IsFulfilled(Agent agent)
  {
    GameConfig.AgentConfig settings = config.agent;
    if (agent.energy >= settings.energyThreshold)
      return true;

    float energyToGoHome = 0f;
    if (agent.HasHome())
    {
      float distance = Vector2.Distance(agent.gridPosition, agent.homeBuilding.Tile.GridPosition);
      energyToGoHome = distance / agent.Rates.WalkPerTick * agent.Rates.EnergyLossPerTick;
    }
    return agent.energy >= settings.exhaustedEnergy + energyToGoHome;
  }
}
