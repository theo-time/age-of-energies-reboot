using UnityEngine;

public abstract class Building : MonoBehaviour
{
  public Tile Tile { get; private set; }
  public int HousingCapacity { get; protected set; } = 0;
  public ResourceContainer ConstructionMaterials { get; protected set; }

  private BuildingData _buildingData;
  private SpriteRenderer assetRenderer;

  private string name;

  public virtual void Initialize(Tile tile)
  {
    Tile = tile;
    ConstructionMaterials = new ResourceContainer();
    InitializeRenderer();
  }

  public virtual void Initialize(Tile tile, BuildingData buildingData)
  {
    _buildingData = buildingData;
    name = buildingData.name;
    HousingCapacity = buildingData.HousingCapacity;
    Tile = tile;
    ConstructionMaterials = new ResourceContainer(buildingData.GetCostDictionary());
    InitializeRenderer();
  }

  private void InitializeRenderer()
  {
    Transform assetTransform = transform.Find("asset");
    if (assetTransform != null)
      assetRenderer = assetTransform.GetComponent<SpriteRenderer>();

    if (assetRenderer == null)
      Debug.LogError($"Asset child not found for building {name} on tile {Tile.name}");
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

  public void SetSortingOrder(int sortingOrder)
  {
    Debug.Log($"Setting sorting order {sortingOrder} for building {name} on tile {Tile.name}");
    assetRenderer.sortingOrder = sortingOrder;
  }
}
