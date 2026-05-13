
using UnityEngine;
public class ChooseHomePositionTask : Task
{
  public override TaskName name => TaskName.ChooseHomePosition;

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
      return false; // L'agent n'a pas encore choisi de foyer
    }
    return agent.targetHomeTile != null;
  }
}
