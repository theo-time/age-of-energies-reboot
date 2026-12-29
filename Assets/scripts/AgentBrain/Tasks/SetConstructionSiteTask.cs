/// <summary>
/// Places the construction site of the agent's future home, and picks another tile if the
/// chosen one was taken in the meantime.
/// </summary>
public class SetConstructionSiteTask : Task
{
  public override TaskName name => TaskName.SetConstructionSite;

  private readonly BuildingData buildingData;

  public SetConstructionSiteTask(Agent agent, TaskContext context) : base(agent, context)
  {
    buildingData = context.Get<BuildingData>("buildingData");
  }

  protected override void Perform()
  {
    if (!BuildingPlacementService.Validate(agent.targetHomeTile, buildingData).IsValid)
      agent.ChooseHomePosition();

    if (!SetConstructionSiteAction.Execute(agent, agent.targetHomeTile, buildingData))
      agent.logger?.LogWarning("Failed to place construction site");
  }

  protected override bool CheckIfComplete()
  {
    return agent.HasHomeSite();
  }
}
