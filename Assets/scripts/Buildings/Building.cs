using System.Collections.Generic;
using UnityEngine;

public abstract class Building : MonoBehaviour
{
  public Tile Tile { get; private set; }
  public int HousingCapacity { get; protected set; } = 0;
  public ResourceContainer ConstructionMaterials { get; protected set; }

  private BuildingData _buildingData;
  private SpriteRenderer assetRenderer;

  private string name;

  private List<Agent> inhabitants = new List<Agent>();

  public IReadOnlyList<Agent> Inhabitants => inhabitants.AsReadOnly();

  private int remainingHousingCapacity;
  public int RemainingHousingCapacity => remainingHousingCapacity;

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
    remainingHousingCapacity = HousingCapacity;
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
    assetRenderer.sortingOrder = sortingOrder;
  }

  public bool AddInhabitant(Agent agent)
  {
    if (remainingHousingCapacity <= 0)
    {
      Debug.LogWarning($"Trying to add inhabitant {agent.gameObject.name} to building {name} on tile {Tile.name} but no remaining capacity.");
      return false;
    }

    inhabitants.Add(agent);
    remainingHousingCapacity--;
    return true;
  }

  public bool RemoveInhabitant(Agent agent)
  {
    if (inhabitants.Remove(agent))
    {
      remainingHousingCapacity++;
      return true;
    }
    Debug.LogWarning($"Trying to remove inhabitant {agent.gameObject.name} from building {name} on tile {Tile.name} but not found.");
    return false;
  }
}
