using UnityEngine;

public abstract class Building : MonoBehaviour
{
  public Tile Tile { get; private set; }
  public int HousingCapacity { get; protected set; } = 0;
  public ResourceContainer ConstructionMaterials { get; protected set; }

  private BuildingData _buildingData;

  private string name;

  public virtual void Initialize(Tile tile)
  {
    Tile = tile;
    ConstructionMaterials = new ResourceContainer();
  }

  public virtual void Initialize(Tile tile, BuildingData buildingData)
  {
    _buildingData = buildingData;
    name = buildingData.name;
    HousingCapacity = buildingData.HousingCapacity;
    Tile = tile;
    ConstructionMaterials = new ResourceContainer(buildingData.GetCostDictionary());
  }

  public virtual bool IsOperational()
  {
    return true;
  }

  public BuildingData GetBuildingData()
  {
    return _buildingData;
  }

  public string GetName()
  {
    return name;
  }
}
