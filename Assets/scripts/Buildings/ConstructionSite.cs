using UnityEngine;

public class ConstructionSite : Building
{
  public float Progress { get; private set; } = 0f; // 0 to 1
  public bool IsFinished { get; private set; }
  public BuildingData TargetData { get; private set; }

  // The agent this home is being built for. Null when nobody claims it (public building, or owner gone).
  public Agent Owner { get; private set; }

  /// <summary>Raised once, with the finished building.</summary>
  public event System.Action<ConstructionSite, Building> Completed;

  public override bool IsOperational() => false;

  /// <summary>
  /// Opens a site on a tile that has already been checked and paid for. No owner = public building.
  /// </summary>
  public static ConstructionSite Create(BuildingData targetData, Tile tile, Agent owner)
  {
    GameObject siteObject = Instantiate(targetData.constructionSitePrefab, tile.transform.position, Quaternion.identity, tile.transform);
    ConstructionSite site = siteObject.GetComponent<ConstructionSite>();
    site.TargetData = targetData;
    site.SetOwner(owner);
    tile.SetBuilding(site);
    foreach (Tile covered in GridEnvironment.Instance.GetFootprint(tile, targetData.FootprintRadius))
      covered.Cover(targetData.ClearsLand);
    return site;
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

    Completed?.Invoke(this, newBuilding);
  }
}
