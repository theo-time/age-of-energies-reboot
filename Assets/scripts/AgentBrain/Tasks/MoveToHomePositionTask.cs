
using UnityEngine;
public class MoveToHomePositionTask : Task
{
  public override TaskName name => TaskName.MoveToHomePosition;

  public MoveToHomePositionTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Optionnel : initialisation ou log
    // Debug.Log("[INFO] MoveToHomePositionTask initialized.");
  }

  protected override void Perform()
  {
    if (agent.targetHomeTile != null && agent.currentTile != null &&
        agent.currentTile.GridPosition == agent.targetHomeTile.GridPosition)
    {
      agent.stopMoving();
      return;
    }

    agent.moveTowardsTile(agent.targetHomeTile);
  }

  protected override bool CheckIfComplete()
  {
    if (agent.targetHomeTile == null || agent.currentTile == null)
    {
      return false; // L'agent n'a pas encore choisi de foyer
    }
    return agent.currentTile.GridPosition == agent.targetHomeTile.GridPosition;
  }
}
