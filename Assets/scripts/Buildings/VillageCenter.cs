using UnityEngine;

/// <summary>
/// The heart of a village: a paved square with a well. Villagers settle around it, see HomeSiteChooser.
/// </summary>
public class VillageCenter : PublicBuilding
{
  [SerializeField] private Sprite paving;

  public override void Initialize(Tile tile, BuildingData buildingData)
  {
    base.Initialize(tile, buildingData);
    foreach (Tile paved in GridEnvironment.Instance.GetFootprint(tile, buildingData.FootprintRadius))
      paved.SetOrdinaryGround(paving);
  }
}
