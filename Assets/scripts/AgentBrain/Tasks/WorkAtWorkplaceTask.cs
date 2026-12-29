/// <summary>
/// Goes to the agent's workplace and works there until there is nothing left to do for now.
/// </summary>
public class WorkAtWorkplaceTask : Task
{
  public override TaskName name => TaskName.WorkAtWorkplace;

  public WorkAtWorkplaceTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
  }

  protected override void Perform()
  {
    Tile workTile = agent.workplace.GetWorkTile(agent);
    if (!agent.IsOnTile(workTile))
    {
      agent.moveTowardsTile(workTile);
      return;
    }

    if (agent.IsMoving)
      agent.stopMoving();
    agent.ShowWork(VillagerPose.Pick);
    agent.workplace.Work(agent);
  }

  protected override bool CheckIfComplete()
  {
    return !agent.HasWorkplace() || !agent.workplace.HasWorkFor(agent);
  }
}
