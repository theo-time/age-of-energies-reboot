/// <summary>
/// Tiredness that has become serious: the villager goes to rest while there is still enough energy for the way home,
/// rather than collapse on the way.
/// </summary>
public class ExhaustionNeed : Need
{
  public ExhaustionNeed() : base(NeedPriority.Exhaustion) { }

  public override string Name => "Exhaustion";

  public override bool IsFulfilled(Agent agent) => agent.energy >= agent.EnergyToReachHome;
}
