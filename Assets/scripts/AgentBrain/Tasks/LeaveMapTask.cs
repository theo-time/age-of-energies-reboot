/// <summary>
/// Walks to the closest edge of the map, and out of the game. There is no turning back.
/// </summary>
public class LeaveMapTask : Task
{
  public override TaskName name => TaskName.LeaveMap;

  private readonly Tile edgeTile;

  public LeaveMapTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
    edgeTile = GridEnvironment.Instance.GetClosestEdgeTile(agent.currentTile);
  }

  protected override void Perform()
  {
    if (agent.IsOnTile(edgeTile))
      agent.LeaveMap();
    else
      agent.moveTowardsTile(edgeTile);
  }

  // The agent leaves the game with this task
  protected override bool CheckIfComplete() => false;
}
