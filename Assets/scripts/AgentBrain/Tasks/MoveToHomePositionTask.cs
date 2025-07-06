
using UnityEngine;
public class MoveToHomePositionTask : Task
{
  public MoveToHomePositionTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Optionnel : initialisation ou log
    // Debug.Log("[INFO] MoveToHomePositionTask initialized.");
  }

  protected override void Perform()
  {
    // Debug.Log("2. Agent va vers son futur foyer...");
    // TODO: animation, timer, etc.
    agent.moveTowardsTile(agent.targetHomeTile);
  }

  protected override bool CheckIfComplete()
  {
    // Debug.Log($"Agent ison tile {agent.currentTile?.name ?? "null"} and target tile {agent.targetHomeTile?.name ?? "null"}");
    if (agent.targetHomeTile == null || agent.currentTile == null)
    {
      // Debug.LogWarning("[WARNING] Agent n'a pas de foyer cible.");
      return false; // L'agent n'a pas encore choisi de foyer
    }
    if (agent.currentTile.GridPosition == agent.targetHomeTile.GridPosition)
      Debug.Log("[SUCCESS] Agent a atteint son foyer.");
    return agent.currentTile.GridPosition == agent.targetHomeTile.GridPosition; // agent.resources.GetAmount("wood") > 20;
  }
}
