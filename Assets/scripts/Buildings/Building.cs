using System.Collections.Generic;
using UnityEngine;

public abstract class Building : MonoBehaviour
{
  /// <summary>Its entrance: where villagers go to enter it or work on it. The rest of its land is in Footprint.</summary>
  public Tile Tile { get; private set; }
  public int HousingCapacity { get; protected set; } = 0;
  public ResourceContainer ConstructionMaterials { get; protected set; }

  private BuildingData _buildingData;
  private SpriteRenderer assetRenderer;
  private bool isSnowy;

  private string name;

  private List<Agent> inhabitants = new List<Agent>();
  public IReadOnlyList<Agent> Inhabitants => inhabitants.AsReadOnly();

  private List<Agent> agentsInside = new List<Agent>();
  public IReadOnlyList<Agent> AgentsInside => agentsInside.AsReadOnly();

  // Only houses have one
  public Hearth Hearth { get; private set; }

  private int remainingHousingCapacity;
  public int RemainingHousingCapacity => remainingHousingCapacity;

  /// <summary>Puts the picture of a building or of its site on the map, in the middle of its land.</summary>
  public static T Create<T>(GameObject prefab, Tile entrance, BuildingData data) where T : Building
  {
    Vector2 center = IsometricUtils.GridToIso(new Footprint(entrance.GridPosition, data.Size).Center);
    var position = new Vector3(center.x, center.y, entrance.transform.position.z);
    return Instantiate(prefab, position, Quaternion.identity, entrance.transform).GetComponent<T>();
  }

  public virtual void Initialize(Tile tile)
  {
    if (tile == null)
    {
      Debug.LogError("Building initialization failed: tile is null.");
      return;
    }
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
    if (HousingCapacity > 0)
      Hearth = new Hearth();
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

  /// <summary>What it looks like now, or null to keep the sprite of the prefab.</summary>
  protected virtual BuildingLook GetLook() => _buildingData != null ? _buildingData.look : null;

  public void SetSnowy(bool snowy)
  {
    isSnowy = snowy;
    UpdateLook();
  }

  protected void UpdateLook()
  {
    BuildingLook look = GetLook();
    if (look == null || look.plain == null)
      return;
    assetRenderer.sprite = look.Get(isSnowy);
    // Prefabs place and scale their own sprite
    assetRenderer.transform.localPosition = Vector3.zero;
    assetRenderer.transform.localScale = Vector3.one;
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

  /// <summary>
  /// How much of a resource the people living here carry in total.
  /// </summary>
  public int CountInhabitantsResource(ResourceType resourceType)
  {
    int total = 0;
    foreach (Agent inhabitant in inhabitants)
      total += inhabitant.resources.GetAmount(resourceType);
    return total;
  }

  /// <summary>
  /// Takes up to the given amount from what the people living here carry. Returns what was taken.
  /// </summary>
  public int TakeFromInhabitants(ResourceType resourceType, int amount)
  {
    int missing = amount;
    foreach (Agent inhabitant in inhabitants)
    {
      if (missing == 0)
        break;
      int taken = Mathf.Min(missing, inhabitant.resources.GetAmount(resourceType));
      if (taken > 0 && inhabitant.resources.Remove(resourceType, taken))
        missing -= taken;
    }
    return amount - missing;
  }

  public bool AddAgentInside(Agent agent)
  {
    if (!agentsInside.Contains(agent))
    {
      agentsInside.Add(agent);
      return true;
    }
    Debug.LogWarning($"Agent {agent.gameObject.name} is already inside building {name}");
    return false;
  }

  public bool RemoveAgentInside(Agent agent)
  {
    if (agentsInside.Remove(agent))
    {
      return true;
    }
    Debug.LogWarning($"Trying to remove agent {agent.gameObject.name} from inside building {name} but not found.");
    return false;
  }
}
