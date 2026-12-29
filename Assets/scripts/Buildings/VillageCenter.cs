/// <summary>
/// The heart of a village: the city hall on its paved square. Villagers settle around it, see HomeSiteChooser.
/// </summary>
public class VillageCenter : PublicBuilding
{
  public override void Initialize(Tile tile, BuildingData buildingData)
  {
    base.Initialize(tile, buildingData);
    foreach (Tile paved in GridEnvironment.Instance.GetSquare(tile, buildingData))
    {
      if (!paved.CanGrowAnything())
        paved.SetBareGround(GroundType.Paved);
    }
  }
}
