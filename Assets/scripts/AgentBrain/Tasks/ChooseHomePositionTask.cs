
using UnityEngine;
public class ChooseHomePositionTask : Task
{
  public ChooseHomePositionTask(Agent agent) : base(agent) { }

  protected override void Perform()
  {
    // Debug.Log("1. Agent cherche un foyer...");
    // TODO: animation, timer, etc.
    agent.ChooseHomePosition();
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
