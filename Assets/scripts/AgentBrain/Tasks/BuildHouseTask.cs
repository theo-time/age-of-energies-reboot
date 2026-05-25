
using System.Collections.Generic;
using UnityEngine;

public class BuildHouseTask : CompositeTask
{
  public override TaskName name => TaskName.BuildHouse;

  private BuildingData buildingData = Resources.Load<BuildingData>("Buildings/FarmHouse");

  public BuildHouseTask(Agent agent, TaskContext context = null, Need fulfilledNeed = null) : base(agent, context, fulfilledNeed)
  {
    this.context.Set("buildingData", buildingData);

    // Try to claim an abandoned home first
    subTasks.Enqueue(new ClaimAbandonedHomeTask(agent, this.context));

    // If no abandoned home found, build a new one
    subTasks.Enqueue(new ChooseHomePositionTask(agent, this.context));
    subTasks.Enqueue(new MoveToHomePositionTask(agent, this.context));
    subTasks.Enqueue(new ChopWoodTask(agent, this.context));
    subTasks.Enqueue(new SetConstructionSiteTask(agent, this.context));
    subTasks.Enqueue(new ConstructBuildingTask(agent, this.context));
    // subTasks.Enqueue(new SetHomeTask(agent, this.context));
  }

  protected override bool CheckIfComplete()
  {
    // Goal: agent has acquired a home
    return agent.HasHome();
  }
}
