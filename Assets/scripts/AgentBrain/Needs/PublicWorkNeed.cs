/// <summary>
/// Need to take part in the common works. Comes last: villagers give the village the time they have left
/// once their own needs are covered.
/// </summary>
public class PublicWorkNeed : Need
{
  public PublicWorkNeed() : base(4) { }  // After Hunger, Rest, Warmth and Shelter

  public override string Name => "PublicWork";

  public override bool IsFulfilled(Agent agent)
  {
    return agent.Village.Works.OpenSites.Count == 0;
  }
}
