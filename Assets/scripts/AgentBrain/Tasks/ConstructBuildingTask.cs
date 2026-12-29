using UnityEngine;

/// <summary>
/// Walks to a construction site and works on it until the building is finished.
/// Works for any site: the agent's own house or a site shared by several builders.
/// </summary>
public class ConstructBuildingTask : Task
{
  public override TaskName name => TaskName.ConstructBuilding;

  private readonly ConstructionSite site;

  public ConstructBuildingTask(Agent agent, ConstructionSite site, TaskContext context = null, Need fulfilledNeed = null)
    : base(agent, context, fulfilledNeed)
  {
    this.site = site;
  }

  protected override void Perform()
  {
    if (!agent.IsOnTile(site.Tile))
    {
      agent.moveTowardsTile(site.Tile);
      return;
    }

    if (agent.IsMoving)
      agent.stopMoving();

    agent.ShowWork(VillagerPose.Build, new Vector2(1f, 0f)); // From the entrance towards the building
    site.WorkOn(agent.Rates.GetWorkPerTick(site.TargetData.WorkDays) * agent.Brain.ElapsedTicks);
  }

  protected override bool CheckIfComplete()
  {
    // IsFinished stays readable once the site object is destroyed. A site that disappeared
    // without being finished (cancelled) also ends the task.
    return site.IsFinished || site == null;
  }
}
