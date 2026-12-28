using System.Collections.Generic;
using System;
using UnityEngine;

public class Tile : MonoBehaviour
{
  public Vector2Int GridPosition { get; private set; }
  private ResourceContainer Resources { get; set; } = new ResourceContainer();

  // Pre-populate canGrowResource for zero-check access
  private Dictionary<ResourceType, bool> canGrowResource = new Dictionary<ResourceType, bool>();

  private bool isTarget { get; set; }
  private bool isHovered { get; set; }

  private SpriteRenderer tileRenderer;
  private Sprite ordinaryGround;
  private Sprite groundOverride;

  private Building currentBuilding;

  [SerializeField] private bool isConstructible = true;
  [SerializeField] private bool hasTree = false;

  [Header("Resource Visuals")]
  [SerializeField] private GameObject woodAsset;
  [SerializeField] private GameObject targetFlagAsset;
  [SerializeField] private GameObject berriesAsset;

  [SerializeField] private GameObject tileAsset;

  [SerializeField] private GameObject tileHighlightAsset;
  [SerializeField] private GameConfig config;

  private bool hasAgentOnIt { get; set; }


  private SpriteRenderer woodAssetRenderer;
  private SpriteRenderer berriesAssetRenderer;

  private SpriteRenderer targetFlagRenderer;

  private SpriteRenderer tileHighlightRenderer;

  public bool IsTarget => isTarget;
  public bool HasAgentOnIt => hasAgentOnIt;


  private void Awake()
  {
    SubscribeToResources(Resources);
  }


  private void OnDestroy()
  {
    UnsubscribeFromResources(Resources);
  }


  public void Initialize(Vector2Int position)
  {
    GridPosition = position;
    name = $"Tile_{position.x}_{position.y}";


    if (tileAsset != null)
    {
      tileRenderer = tileAsset.GetComponent<SpriteRenderer>();
      ordinaryGround = tileRenderer.sprite;
    }
    else
    {
      Debug.LogError($"tileRenderer not found in {name}");
    }

    // Initialize resource visuals as hidden

    if (tileHighlightAsset != null)
      tileHighlightRenderer = tileHighlightAsset.GetComponent<SpriteRenderer>();
    else
      Debug.LogError("tileHighlightRenderer not found in " + name);

    if (woodAsset != null)
      woodAssetRenderer = woodAsset.GetComponent<SpriteRenderer>();

    if (berriesAsset != null)
      berriesAssetRenderer = berriesAsset.GetComponent<SpriteRenderer>();

    if (targetFlagAsset != null)
      targetFlagRenderer = targetFlagAsset.GetComponent<SpriteRenderer>();


    // Randomly select one tree variant from the Tree child object
    Transform treeParent = transform.Find("Trees");
    if (treeParent != null && treeParent.childCount > 0)
    {
      // Disable all tree variants first
      for (int i = 0; i < treeParent.childCount; i++)
      {
        treeParent.GetChild(i).gameObject.SetActive(false);
      }

      // Enable one random tree variant
      int randomIndex = UnityEngine.Random.Range(0, treeParent.childCount);
      treeParent.GetChild(randomIndex).gameObject.SetActive(true);
      woodAssetRenderer = treeParent.GetChild(randomIndex).GetComponent<SpriteRenderer>();
    }

    // Pre-populate all resource types for zero-check access
    foreach (ResourceType resourceType in Enum.GetValues(typeof(ResourceType)))
    {
      canGrowResource[resourceType] = false;
    }

    // Set sorting order for isometric rendering (must be called after renderers are initialized)
    UpdateSortingOrder();
    UpdateTargetVisual();
    UpdateAgentHighlightVisual();
    UpdateResourceVisuals();
  }

  private void UpdateResourceVisuals()
  {
    if (config == null) return;

    int woodVisualThreshold = Mathf.RoundToInt(config.environment.woodAmount * 0.2f);
    int berriesVisualThreshold = Mathf.RoundToInt(config.environment.berriesAmount * 0.2f);

    // Update wood asset visibility (enable/disable based on 20% threshold)
    if (woodAssetRenderer != null)
    {
      int woodAmount = Resources.GetAmount(ResourceType.Wood);
      woodAssetRenderer.enabled = woodAmount > woodVisualThreshold;
    }

    // Update berries asset visibility (enable/disable based on 20% threshold)
    if (berriesAssetRenderer != null)
    {
      int berriesAmount = Resources.GetAmount(ResourceType.Berries);
      berriesAssetRenderer.enabled = berriesAmount > berriesVisualThreshold;
    }
  }

  private void UpdateTargetVisual()
  {
    if (targetFlagRenderer != null)
    {
      targetFlagRenderer.enabled = isTarget;
    }
    else
    {
      Debug.LogWarning($"Target flag renderer not found for {name}");
    }
  }

  private void UpdateAgentHighlightVisual()
  {
    if (tileHighlightRenderer != null)
    {
      tileHighlightRenderer.gameObject.SetActive(hasAgentOnIt || isHovered);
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
    UpdateResourceVisuals();
  }

  /// <summary>Shows another ground, such as snow, or the ordinary one again with null.</summary>
  public void SetGroundOverride(Sprite ground)
  {
    groundOverride = ground;
    UpdateGround();
  }

  /// <summary>Changes the ground for good, such as paving. Snow still covers it.</summary>
  public void SetOrdinaryGround(Sprite ground)
  {
    ordinaryGround = ground;
    UpdateGround();
  }

  private void UpdateGround()
  {
    tileRenderer.sprite = groundOverride != null ? groundOverride : ordinaryGround;
  }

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
    UpdateResourceVisuals();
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

  public void SetTarget(bool value)
  {
    if (isTarget == value)
    {
      return;
    }

    isTarget = value;
    UpdateTargetVisual();
  }

  public void SetHasAgentOnIt(bool value)
  {
    if (hasAgentOnIt == value)
    {
      return;
    }

    hasAgentOnIt = value;
    UpdateAgentHighlightVisual();
  }

  public void SetHovered(bool value)
  {
    if (isHovered == value)
    {
      return;
    }

    isHovered = value;
    UpdateAgentHighlightVisual();
  }

  /// <summary>
  /// Marks this tile as a target (shows target flag visual).
  /// </summary>
  public void SetTarget()
  {
    SetTarget(true);
  }

  /// <summary>
  /// Clears this tile as a target (hides target flag visual).
  /// </summary>
  public void ClearTarget()
  {
    SetTarget(false);
  }

  /// <summary>
  /// Updates the sorting order for proper isometric overlap rendering.
  /// Objects further "back" in the isometric view render first.
  /// </summary>
  private void UpdateSortingOrder()
  {
    int sortingOrder = IsometricUtils.CalculateSortingOrder(transform.position) - 1;
    if (tileRenderer != null)
    {
      tileRenderer.sortingOrder = sortingOrder;
    }
    else
    {
      Debug.LogWarning($"Tile renderer not found for {name} when setting sorting order");
    }


    woodAssetRenderer.sortingOrder = sortingOrder + 1;
    berriesAssetRenderer.sortingOrder = sortingOrder + 1;
    targetFlagRenderer.sortingOrder = sortingOrder + 2;
    // Above the ground of every tile and the closed land overlay, still below trees and buildings (Agent layer)
    tileHighlightRenderer.sortingLayerName = "Ground";
    tileHighlightRenderer.sortingOrder = short.MaxValue;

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
