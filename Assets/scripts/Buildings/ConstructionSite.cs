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

  private int Stage => Mathf.Min((int)(Progress * TargetData.siteLooks.Length), TargetData.siteLooks.Length - 1);

  protected override BuildingLook GetLook() => TargetData.siteLooks.Length > 0 ? TargetData.siteLooks[Stage] : null;

  /// <summary>
  /// Opens a site on a tile that has already been checked and paid for. No owner = public building.
  /// </summary>
  public static ConstructionSite Create(BuildingData targetData, Tile tile, Agent owner)
  {
    ConstructionSite site = Create<ConstructionSite>(targetData.constructionSitePrefab, tile, targetData);
    site.TargetData = targetData;
    site.SetOwner(owner);
    tile.SetBuilding(site);
    GridEnvironment.Instance.TakeLand(tile, targetData);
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

    int stage = Stage;
    Progress = Mathf.Min(Progress + amount, 1f);
    if (Progress >= 1f)
      CompleteConstruction();
    else if (Stage != stage)
      UpdateLook();
  }

  private void CompleteConstruction()
  {
    IsFinished = true;
    Agent owner = Owner;
    SetOwner(null);

    Building newBuilding = Create<Building>(TargetData.prefab, Tile, TargetData);
    newBuilding.Initialize(Tile, TargetData);
    Tile.ReplaceBuilding(newBuilding); // Also destroys this site

    // The owner moves in at once, so nobody else can take the house first
    if ((object)owner != null && newBuilding.HousingCapacity > 0 && !owner.HasHome())
      SetHomeAction.Execute(owner, newBuilding);

    Completed?.Invoke(this, newBuilding);
  }
}
