/// <summary>
/// Need to leave a village that has lost the villager's loyalty.
/// </summary>
public class DepartureNeed : Need
{
  public DepartureNeed() : base(NeedPriority.Departure) { }

  public override string Name => "Departure";

  public override bool IsFulfilled(Agent agent) => !agent.Loyalty.WantsToLeave;
}
