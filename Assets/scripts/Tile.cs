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
  private GroundType bareGround = GroundType.Grass;
  private int plantVariant;
  private bool isHovered;
  private bool isSnowy;
  private bool isTrodden;
  private bool hasAutumnLeaves;
  private bool showsTree;
  private BushState shownBush;
  private Sprite field;
  private Sprite snowyField;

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
    plantVariant = UnityEngine.Random.Range(0, map.TreeVariantCount);

    // Pre-populate all resource types for zero-check access
    foreach (ResourceType resourceType in Enum.GetValues(typeof(ResourceType)))
    {
      canGrowResource[resourceType] = false;
    }

    UpdateGround();
  }

  // Trees and berries are drawn above 20% of the most a tile can hold. A picked bush stays, to show where berries will grow back.
  private void UpdateResourceVisuals()
  {
    bool hasTree = Resources.GetAmount(ResourceType.Wood) > Mathf.RoundToInt(config.environment.woodAmount * 0.2f);
    if (hasTree != showsTree)
    {
      showsTree = hasTree;
      UpdateTree();
    }

    bool hasBerries = Resources.GetAmount(ResourceType.Berries) > Mathf.RoundToInt(config.environment.berriesAmount * 0.2f);
    BushState bush = hasBerries ? BushState.Ripe : canGrowResource[ResourceType.Berries] ? BushState.Picked : BushState.None;
    if (bush != shownBush)
    {
      shownBush = bush;
      UpdateBush();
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
    UpdateTree();
    UpdateBush();
    UpdateField();
    if (currentBuilding != null)
      currentBuilding.SetSnowy(snowy);
  }

  public void SetAutumnLeaves(bool autumnLeaves)
  {
    if (hasAutumnLeaves == autumnLeaves)
      return;
    hasAutumnLeaves = autumnLeaves;
    UpdateTree();
  }

  /// <summary>Changes the ground for good, such as paving. Snow still covers it, except on water.</summary>
  public void SetBareGround(GroundType ground)
  {
    bareGround = ground;
    if (ground == GroundType.Water)
      isConstructible = false;
    UpdateGround();
  }

  /// <summary>Shows worked land on the tile, instead of the ground.</summary>
  public void SetField(Sprite plain, Sprite snowy)
  {
    field = plain;
    snowyField = snowy;
    UpdateField();
  }

  private void UpdateField() => map.SetField(GridPosition, isSnowy ? snowyField : field);

  /// <summary>Shows a path where grass was, or lets the grass grow back. Other grounds do not wear out.</summary>
  public void SetTrodden(bool trodden)
  {
    isTrodden = trodden;
    UpdateGround();
  }

  private void UpdateGround()
  {
    GroundType ground = isTrodden && bareGround == GroundType.Grass ? GroundType.Path : bareGround;
    map.SetGround(GridPosition, isSnowy && bareGround != GroundType.Water ? GroundType.Snow : ground);
  }

  private void UpdateTree()
  {
    PlantLook look = isSnowy ? PlantLook.Snowy : hasAutumnLeaves ? PlantLook.Autumn : PlantLook.Green;
    map.SetTree(GridPosition, showsTree, plantVariant, look);
  }

  private void UpdateBush() => map.SetBush(GridPosition, shownBush, plantVariant, isSnowy);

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
    currentBuilding.SetSnowy(isSnowy);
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
    currentBuilding.SetSnowy(isSnowy);
  }

  /// <summary>The entrance of the building whose land this is, or null. The building itself is on its entrance.</summary>
  public Tile Entrance { get; private set; }

  /// <summary>Whether nothing can be built here: the way to an entrance, or the village square.</summary>
  public bool IsKeptFree { get; private set; }

  public void KeepFree() => IsKeptFree = true;

  /// <summary>Takes the tile into the land of a building. ClearLand also removes what grows on it, for good.</summary>
  public void Cover(Tile entrance, bool clearLand)
  {
    Entrance = entrance;
    if (!clearLand)
      return;

    foreach (ResourceType resourceType in Enum.GetValues(typeof(ResourceType)))
    {
      canGrowResource[resourceType] = false;
      Resources.Remove(resourceType, Resources.GetAmount(resourceType));
    }
    UpdateResourceVisuals();
  }

  /// <summary>Whether this is the land of a building, even if its entrance is on another tile.</summary>
  public bool IsOccupied() => (object)Entrance != null;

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
      int sortingOrder = IsometricUtils.CalculateSortingOrder(currentBuilding.transform.position);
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
    UpdateResourceVisuals();
  }

  public bool CanGrowAnything() => canGrowResource.ContainsValue(true);

  public bool GetCanGrowResource(ResourceType resourceType)
  {
    return canGrowResource[resourceType]; // Direct access, guaranteed safe
  }
}
