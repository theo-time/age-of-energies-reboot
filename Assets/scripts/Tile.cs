using UnityEngine;

public class Tile : MonoBehaviour
{
  public Vector2Int GridPosition { get; private set; }
  public Vector2 WorldPosition;
  public ResourceContainer Resources = new ResourceContainer();
  public bool isTarget = false;

  public bool isConsidered = false;
  private SpriteRenderer squareRenderer;
  private GameObject homeTargetFlagGO;

  private Building currentBuilding;

  [SerializeField] private bool isConstructible = true;
  [SerializeField] private bool hasTree = false;

  [Header("Resource Visuals")]
  [SerializeField] private GameObject woodAsset;
  [SerializeField] private GameObject berriesAsset;
  [SerializeField] private GameConfig config;

  private SpriteRenderer woodAssetRenderer;
  private SpriteRenderer berriesAssetRenderer;


  public void Initialize(Vector2Int position, Vector2 worldposition)
  {
    GridPosition = position;
    WorldPosition = worldposition;
    name = $"Tile_{position.x}_{position.y}";

    Transform square = transform.Find("Square");
    Transform homeTargetFlag = transform.Find("HomeTargetFlag");

    if (square != null)
    {
      squareRenderer = square.GetComponent<SpriteRenderer>();
      UpdateSquareColor(); // Apply color based on wood level
    }
    else
    {
      Debug.LogWarning($"Square not found in {name}");
    }

    if (homeTargetFlag != null)
    {
      homeTargetFlagGO = homeTargetFlag.gameObject;
      homeTargetFlag.gameObject.SetActive(false); // Hide by default
    }
    else
    {
      Debug.LogWarning($"HomeTargetFlag not found in {name}");
    }

    // Initialize resource visuals as hidden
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
  }

  public void Update()
  {
    // Update square color based on wood level
    UpdateSquareColor();

    // If the tile is a target, set HomeTargetFlag as visible
    if (isTarget && squareRenderer != null)
    {
      homeTargetFlagGO.SetActive(true);
    }

    // Update resource visuals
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

  private void SetSpriteAlpha(SpriteRenderer renderer, float alpha)
  {
    Color color = renderer.color;
    color.a = alpha;
    renderer.color = color;
  }


  public void UpdateSquareColor()
  {
    if (squareRenderer == null) return;

    int woodAmount = Resources.GetAmount(ResourceType.Wood);
    float t = Mathf.Clamp01(woodAmount / 100f);

    // Marron (wood=0): RGB(0.4, 0.26, 0.13) → Vert (wood=100): RGB(0.13, 0.5, 0.13)
    Color brown = new Color(0.4f, 0.26f, 0.13f);
    Color green = new Color(0.13f, 0.5f, 0.13f);

    if (isConsidered)
    {
      // If the tile is considered, use a lighter color
      brown = new Color(0.6f, 0.4f, 0.2f);
      green = new Color(0.2f, 0.7f, 0.2f);
    }

    squareRenderer.color = Color.Lerp(green, brown, t);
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
    currentBuilding.Initialize(this);
  }

  public void ReplaceBuilding(Building newBuilding)
  {
    if (currentBuilding != null)
    {
      Destroy(currentBuilding.gameObject);
    }
    Debug.Log($"Replacing building on tile {name} with {newBuilding.GetName()}");
    currentBuilding = newBuilding;
    currentBuilding.Initialize(this);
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
}
