using UnityEngine;

// Stub task - replace Perform() with actual food-gathering logic when ready
public class ForageTask : Task
{
  public override TaskName name => TaskName.Forage;

  public ForageTask(Agent agent, TaskContext context = null) : base(agent, context) { }

  protected override void Perform()
  {
    // TODO: implement food-gathering behaviour
    Debug.LogWarning($"<{agent.name}>: ForageTask is not yet implemented.");
    agent.hunger -= 50f; // Simulate hunger reduction for testing purposes
  }

  protected override bool CheckIfComplete()
  {
    return agent.hunger < 70f;
  }
}
