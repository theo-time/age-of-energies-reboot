using UnityEngine;

public class ConstructionSite : Building
{
  public float Progress { get; private set; } = 0f; // 0 to 1
  public bool IsFinished { get; private set; }
  public BuildingData TargetData { get; private set; }

  // The agent this home is being built for. Null when nobody claims it (public building, or owner gone).
  public Agent Owner { get; private set; }

  public override bool IsOperational() => false;

  public void Setup(BuildingData targetData, Agent owner)
  {
    TargetData = targetData;
    SetOwner(owner);
  }

  /// <summary>
  /// Links the site and its future inhabitant both ways. Pass null to release it.
  /// </summary>
  public void SetOwner(Agent owner)
  {
    if ((object)Owner != null)
      Owner.homeSite = null;
    Owner = owner;
    if ((object)owner != null)
      owner.homeSite = this;
  }

  public void WorkOn(float amount)
  {
    if (IsFinished)
      return;

    Progress = Mathf.Min(Progress + amount, 1f);
    if (Progress >= 1f)
      CompleteConstruction();
  }

  private void CompleteConstruction()
  {
    IsFinished = true;
    Agent owner = Owner;
    SetOwner(null);

    GameObject newBuildingGO = Instantiate(TargetData.prefab, Tile.transform.position, Quaternion.identity, Tile.transform);
    Building newBuilding = newBuildingGO.GetComponent<Building>();
    newBuilding.Initialize(Tile, TargetData);
    Tile.ReplaceBuilding(newBuilding); // Also destroys this site

    // The owner moves in at once, so nobody else can take the house first
    if ((object)owner != null && newBuilding.HousingCapacity > 0 && !owner.HasHome())
      SetHomeAction.Execute(owner, newBuilding);
  }
}
