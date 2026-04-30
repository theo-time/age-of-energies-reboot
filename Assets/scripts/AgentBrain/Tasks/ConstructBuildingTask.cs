// using System.Diagnostics;
using UnityEngine;

public class ConstructBuildingTask : Task
{
  private Tile targetTile;
  private bool isMoving = false;

  private float workAmountPerTick;

  private BuildingData targetBuildingData;

  private ConstructionSite constructionSite;

  public ConstructBuildingTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    this.workAmountPerTick = agent.GetBuildingSpeed();
  }

  protected override void Perform()
  {
    this.targetTile = context.Get<Tile>("TargetTile");
    this.targetBuildingData = context.Get<BuildingData>("buildingData");
    this.constructionSite = context.Get<Tile>("TargetTile").GetBuilding() as ConstructionSite;

    if (targetTile == null) return;

    // Vérifie si l'agent est déjà sur la bonne tile
    if (!agent.IsOnTile(targetTile))
    {
      if (!isMoving)
      {
        agent.moveTowardsTile(targetTile);
        isMoving = true;
      }
      return;
    }

    if (this.constructionSite == null)
      return;

    // Si déjà sur place, travailler
    Debug.Log($"[ConstructBuildingTask] Agent {agent.name} travaille sur le chantier de construction {constructionSite?.name} sur la tile {targetTile.name} pour construire {targetBuildingData.name}.");
    constructionSite.WorkOn(workAmountPerTick);
  }

  protected override bool CheckIfComplete()
  {

    Debug.Log($"[ConstructBuildingTask] Vérification de l'achèvement sur la tile {targetTile?.name} pour {targetBuildingData?.name} : {targetTile?.GetBuilding().GetName()}");
    return targetTile &&
           targetTile.HasBuilding() &&
           targetTile.GetBuilding().GetName() == targetBuildingData.name;
  }
}
