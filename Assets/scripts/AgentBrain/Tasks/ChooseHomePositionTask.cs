
using UnityEngine;
public class ChooseHomePositionTask : Task
{
  public ChooseHomePositionTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Optionnel : initialisation ou log
    // Debug.Log("[INFO] ChooseHomePositionTask initialized.");
  }

  protected override void Perform()
  {
    // Debug.Log("1. Agent cherche un foyer...");
    // TODO: animation, timer, etc.
    agent.ChooseHomePosition();

    // Si l'agent a trouvé un foyer, on set targetTile dans le contexte
    if (agent.targetHomeTile != null)
      context.Set("TargetTile", agent.targetHomeTile);
  }

  protected override bool CheckIfComplete()
  {
    if (agent.targetHomeTile == null)
    {
      Debug.LogWarning("[WARNING] Agent n'a pas trouvé de foyer.");
      return false; // L'agent n'a pas encore choisi de foyer
    }
    else
      Debug.Log("[SUCCESS] Agent a choisi un foyer.");
    return agent.targetHomeTile; // agent.resources.GetAmount("wood") > 20;
  }
}
