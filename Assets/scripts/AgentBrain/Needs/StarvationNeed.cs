/// <summary>
/// Hunger that has become dangerous: food comes before anything else, even for somebody who can hardly stand.
/// </summary>
public class StarvationNeed : Need
{
  private readonly GameConfig config;

  public StarvationNeed(GameConfig config) : base(NeedPriority.Starvation)
  {
    this.config = config;
  }

  public override string Name => "Starvation";

  public override bool IsFulfilled(Agent agent) => agent.hunger < config.agent.starvingHunger;
}
