/// <summary>
/// Chops wood until the people of the house carry enough to heat it until spring.
/// </summary>
public class GatherHeatingWoodTask : ChopWoodTask
{
  public override TaskName name => TaskName.GatherHeatingWood;

  public GatherHeatingWoodTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null)
    : base(agent, 0, context, fulfilledNeed)
  {
  }

  protected override bool CheckIfComplete()
  {
    if (!agent.HasHome())
      return true;

    float needed = HeatingSystem.GetWoodNeededUntilSpring(agent.Brain.Config, TimeManager.Instance.Calendar);
    return HeatingSystem.IsHeatedByStore(agent.Village, needed) || agent.homeBuilding.CountInhabitantsResource(ResourceType.Wood) >= needed;
  }
}
