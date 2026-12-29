using System.Collections.Generic;
using System;
using UnityEngine;

public class Tile : MonoBehaviour
{
  public Vector2Int GridPosition { get; private set; }
  private ResourceContainer Resources { get; set; } = new ResourceContainer();

  // Pre-populate canGrowResource for zero-check access
  private Dictionary<ResourceType, bool> canGrowResource = new Dictionary<ResourceType, bool>();

  // What the tile looks like. MapView draws it.
  private MapView map;
  private LandMap land;
  private int[] reportedAmounts; // What the land map knows, by resource
  private Sprite bareGround;
  private int treeVariant;
  private bool isHovered;
  private bool isSnowy;
  private bool showsTree;
  private bool showsBerries;

  private Building currentBuilding;

  [SerializeField] private bool isConstructible = true;
  [SerializeField] private bool hasTree = false;

  [SerializeField] private GameConfig config;

  private void Awake()
  {
    SubscribeToResources(Resources);
  }


  private void OnDestroy()
  {
    UnsubscribeFromResources(Resources);
  }


  public void Initialize(Vector2Int position, MapView mapView, LandMap landMap)
  {
    GridPosition = position;
    name = $"Tile_{position.x}_{position.y}";

    map = mapView;
    land = landMap;
    reportedAmounts = new int[landMap.ResourceCount];
    treeVariant = UnityEngine.Random.Range(0, map.TreeVariantCount);

    // Pre-populate all resource types for zero-check access
    foreach (ResourceType resourceType in Enum.GetValues(typeof(ResourceType)))
    {
      canGrowResource[resourceType] = false;
    }

    UpdateGround();
  }

  // Trees and berries are drawn above 20% of the most a tile can hold
  private void UpdateResourceVisuals()
  {
    bool hasTree = Resources.GetAmount(ResourceType.Wood) > Mathf.RoundToInt(config.environment.woodAmount * 0.2f);
    if (hasTree != showsTree)
    {
      showsTree = hasTree;
      map.SetTree(GridPosition, showsTree, treeVariant);
    }

    bool hasBerries = Resources.GetAmount(ResourceType.Berries) > Mathf.RoundToInt(config.environment.berriesAmount * 0.2f);
    if (hasBerries != showsBerries)
    {
      showsBerries = hasBerries;
      UpdateGround();
    }
  }

  private void SubscribeToResources(ResourceContainer container)
  {
    if (container == null)
    {
      return;
    }

    container.OnChanged += HandleResourcesChanged;
  }

  private void UnsubscribeFromResources(ResourceContainer container)
  {
    if (container == null)
    {
      return;
    }

    container.OnChanged -= HandleResourcesChanged;
  }

  private void HandleResourcesChanged()
  {
    ReportToLandMap();
    UpdateResourceVisuals();
  }

  private void ReportToLandMap()
  {
    for (int i = 0; i < reportedAmounts.Length; i++)
    {
      int amount = Resources.GetAmount((ResourceType)i);
      if (amount == reportedAmounts[i])
        continue;
      land.RecordChange(GridPosition, (ResourceType)i, reportedAmounts[i], amount);
      reportedAmounts[i] = amount;
    }
  }

  public void SetSnowy(bool snowy)
  {
    if (isSnowy == snowy)
      return;
    isSnowy = snowy;
    UpdateGround();
  }

  /// <summary>Changes the ground for good, such as paving. Snow still covers it.</summary>
  public void SetBareGround(Sprite ground)
  {
    bareGround = ground;
    UpdateGround();
  }

  /// <summary>Shows worked land on the tile. Snow does not cover it.</summary>
  public void SetField(Sprite field) => map.SetField(GridPosition, field);

  private void UpdateGround() => map.SetGround(GridPosition, bareGround, showsBerries, isSnowy);

  public Building GetBuilding()
  {
    return currentBuilding;
  }

  public void SetBuilding(Building building)
  {
    if (currentBuilding != null)
    {
      Debug.LogWarning("Tile already has a building. Use ReplaceBuilding instead.");
      return;
    }
    currentBuilding = building;
    if (currentBuilding.Tile != this)
    {
      currentBuilding.Initialize(this);
    }
    GridEnvironment.Instance.RegisterBuilding(currentBuilding);
    UpdatebuildingSortingOrder();
  }

  public void ReplaceBuilding(Building newBuilding)
  {
    if (currentBuilding != null)
    {
      GridEnvironment.Instance.UnregisterBuilding(currentBuilding);
      Destroy(currentBuilding.gameObject);
    }
    currentBuilding = newBuilding;
    if (currentBuilding.Tile != this)
    {
      currentBuilding.Initialize(this);
    }
    GridEnvironment.Instance.RegisterBuilding(currentBuilding);
    UpdatebuildingSortingOrder();
  }

  // Land of a building that is wider than one tile. The building itself is on its center tile.
  private bool isCovered;

  /// <summary>Takes the tile into the land of a building. ClearLand also removes what grows on it, for good.</summary>
  public void Cover(bool clearLand)
  {
    isCovered = true;
    if (!clearLand)
      return;

    foreach (ResourceType resourceType in Enum.GetValues(typeof(ResourceType)))
    {
      canGrowResource[resourceType] = false;
      Resources.Remove(resourceType, Resources.GetAmount(resourceType));
    }
  }

  /// <summary>Whether something stands here, even if its center is on another tile.</summary>
  public bool IsOccupied() => isCovered || HasBuilding();

  public bool HasBuilding()
  {
    return currentBuilding != null;
  }

  public bool IsConstructible()
  {
    return isConstructible;
  }

  public bool HasTree()
  {
    return hasTree;
  }

  public void SetResources(ResourceContainer newResources)
  {
    if (ReferenceEquals(Resources, newResources))
    {
      return;
    }

    UnsubscribeFromResources(Resources);
    Resources = newResources ?? new ResourceContainer();
    SubscribeToResources(Resources);
    HandleResourcesChanged();
  }

  public ResourceContainer GetResources()
  {
    return Resources;
  }

  public int GetResourceAmount(ResourceType resourceType)
  {
    return Resources.GetAmount(resourceType);
  }

  public void AddResource(ResourceType resourceType, int amount)
  {
    Resources.Add(resourceType, amount);
  }

  public bool RemoveResource(ResourceType resourceType, int amount)
  {
    return Resources.Remove(resourceType, amount);
  }

  public void SetHovered(bool value)
  {
    if (isHovered == value)
    {
      return;
    }

    isHovered = value;
    map.SetHighlight(GridPosition, isHovered);
  }

  private void UpdatebuildingSortingOrder()
  {
    if (currentBuilding != null)
    {
      int sortingOrder = IsometricUtils.CalculateSortingOrder(transform.position);
      currentBuilding.SetSortingOrder(sortingOrder + 1);
    }
    else
    {
      Debug.LogError($"No Building found for Tile {name}");
    }
  }

  public void SetCanGrowResource(ResourceType resourceType, bool canGrow)
  {
    canGrowResource[resourceType] = canGrow; // Direct access, no check needed
  }

  public bool GetCanGrowResource(ResourceType resourceType)
  {
    return canGrowResource[resourceType]; // Direct access, guaranteed safe
  }
}
