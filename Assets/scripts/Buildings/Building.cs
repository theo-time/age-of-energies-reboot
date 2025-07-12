using UnityEngine;

public abstract class Building : MonoBehaviour
{
  public Tile Tile { get; private set; }
  public int HousingCapacity { get; protected set; } = 0;
  public ResourceContainer ConstructionMaterials { get; protected set; }

  public virtual void Initialize(Tile tile)
  {
    Tile = tile;
    ConstructionMaterials = new ResourceContainer();
  }

  public virtual void Initialize(Tile tile, BuildingData buildingData)
  {
    HousingCapacity = buildingData.HousingCapacity;
    Tile = tile;
    ConstructionMaterials = new ResourceContainer(buildingData.GetCostDictionary());
  }

  public virtual bool IsOperational()
  {
    return true;
  }
}
