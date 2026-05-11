using UnityEngine;

public class Tile : MonoBehaviour
{
  public Vector2Int GridPosition { get; private set; }
  public Vector2 WorldPosition;
  private ResourceContainer Resources { get; set; } = new ResourceContainer();
  private bool isTarget { get; set; }

  private SpriteRenderer tileRenderer;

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


  public void Initialize(Vector2Int position, Vector2 worldposition)
  {
    GridPosition = position;
    WorldPosition = worldposition;
    name = $"Tile_{position.x}_{position.y}";


    if (tileAsset != null)
    {
      tileRenderer = tileAsset.GetComponent<SpriteRenderer>();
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
    {
      woodAssetRenderer = woodAsset.GetComponent<SpriteRenderer>();
      if (woodAssetRenderer != null)
      {
        SetSpriteAlpha(woodAssetRenderer, 0f);
      }
    }

    if (berriesAsset != null)
    {
      berriesAssetRenderer = berriesAsset.GetComponent<SpriteRenderer>();
      if (berriesAssetRenderer != null)
      {
        SetSpriteAlpha(berriesAssetRenderer, 0f);
      }
    }

    if (targetFlagAsset != null)
    {
      targetFlagRenderer = targetFlagAsset.GetComponent<SpriteRenderer>();
      if (targetFlagRenderer != null)
      {
        SetSpriteAlpha(targetFlagRenderer, 0f); // Hide by default
      }
    }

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
      int randomIndex = Random.Range(0, treeParent.childCount);
      treeParent.GetChild(randomIndex).gameObject.SetActive(true);
      woodAssetRenderer = treeParent.GetChild(randomIndex).GetComponent<SpriteRenderer>();
    }

    // Set sorting order for isometric rendering (must be called after renderers are initialized)
    UpdateSortingOrder();

    // Sync visuals once renderers are ready.
    UpdateTargetVisual();
    UpdateAgentHighlightVisual();
    UpdateResourceVisuals();
  }

  private void UpdateResourceVisuals()
  {
    if (config == null) return;

    int threshold = config.environment.resourceVisualThreshold;

    // Update wood asset transparency
    if (woodAssetRenderer != null)
    {
      int woodAmount = Resources.GetAmount(ResourceType.Wood);
      if (woodAmount >= threshold)
      {
        float alpha = Mathf.Clamp01((float)woodAmount / config.environment.woodAmount);
        SetSpriteAlpha(woodAssetRenderer, alpha);
      }
      else
      {
        SetSpriteAlpha(woodAssetRenderer, 0f);
      }
    }

    // Update berries asset transparency
    if (berriesAssetRenderer != null)
    {
      int berriesAmount = Resources.GetAmount(ResourceType.Berries);
      if (berriesAmount >= threshold)
      {
        float alpha = Mathf.Clamp01((float)berriesAmount / config.environment.berriesAmount);
        SetSpriteAlpha(berriesAssetRenderer, alpha);
      }
      else
      {
        SetSpriteAlpha(berriesAssetRenderer, 0f);
      }
    }
  }

  private void UpdateTargetVisual()
  {
    if (targetFlagRenderer != null)
    {
      SetSpriteAlpha(targetFlagRenderer, isTarget ? 1f : 0f);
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
      SetSpriteAlpha(tileHighlightRenderer, hasAgentOnIt ? 1f : 0f);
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

  private void SetSpriteAlpha(SpriteRenderer renderer, float alpha)
  {
    Color color = renderer.color;
    color.a = alpha;
    renderer.color = color;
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
    UpdatebuildingSortingOrder();
  }

  public void ReplaceBuilding(Building newBuilding)
  {
    if (currentBuilding != null)
    {
      Destroy(currentBuilding.gameObject);
    }
    currentBuilding = newBuilding;
    if (currentBuilding.Tile != this)
    {
      currentBuilding.Initialize(this);
    }
    UpdatebuildingSortingOrder();
  }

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

  public int GetResourceAmount(string resourceType)
  {
    return Resources.GetAmount(resourceType);
  }

  public void AddResource(string resourceType, int amount)
  {
    Resources.Add(resourceType, amount);
  }

  public bool RemoveResource(string resourceType, int amount)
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
}
