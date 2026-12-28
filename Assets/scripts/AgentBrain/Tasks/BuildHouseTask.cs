/// <summary>
/// Gets the agent a home: claim a free house or an unfinished one nearby, else build a new one.
/// The site belongs to the agent (Agent.homeSite), so an interrupted builder goes back to it
/// instead of gathering the wood again.
/// </summary>
public class BuildHouseTask : CompositeTask
{
  public override TaskName name => TaskName.BuildHouse;

  private bool isConstructing = false;

  public BuildHouseTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
    BuildingData house = agent.Brain.Config.buildings.house;
    this.context.Set("buildingData", house);

    if (agent.HasHomeSite())
      return; // Straight to construction, see Perform

    subTasks.Enqueue(new ClaimAbandonedHomeTask(agent, this.context));
    // Wood first: choosing the tile before would mean walking there, back to the trees, and there again
    subTasks.Enqueue(new ChopWoodTask(agent, house.GetCost(ResourceType.Wood), this.context));
    subTasks.Enqueue(new ChooseHomePositionTask(agent, this.context));
    subTasks.Enqueue(new SetConstructionSiteTask(agent, this.context));
  }

  protected override void Perform()
  {
    // As soon as the agent has a site, claimed or placed, the only step left is to build on it
    if (!isConstructing && agent.HasHomeSite())
    {
      isConstructing = true;
      subTasks.Clear();
      subTasks.Enqueue(new ConstructBuildingTask(agent, agent.homeSite, context));
    }

    base.Perform();
  }

  protected override bool CheckIfComplete()
  {
    // Goal: the agent has a home. Also stop if nothing is left to do, so that the need starts over.
    return agent.HasHome() || (subTasks.Count == 0 && !agent.HasHomeSite());
  }
}
