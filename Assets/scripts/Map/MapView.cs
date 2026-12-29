using System.Collections.Generic;
using UnityEngine;

/// <summary>What the season does to a plant.</summary>
public enum PlantLook
{
  Green,
  Autumn,
  Snowy
}

public enum BushState
{
  None,
  Picked,
  Ripe
}

/// <summary>
/// Draws what lies or grows on the map: ground, fields, trees. Tiles tell it what they look like, it never reads the simulation.
/// Buildings and villagers are few and draw themselves.
/// </summary>
public class MapView : MonoBehaviour
{
  [System.Serializable]
  public class GroundLook
  {
    [Tooltip("Pictures of a whole tile. Each tile picks one.")]
    public Sprite[] tiles;
    [Tooltip("What spreads over the neighbours, in the order of GroundEdges.Masks. Leave empty if it never spreads.")]
    public Sprite[] edges;
  }

  [System.Serializable]
  public class TreeLook
  {
    public Sprite green;
    [Tooltip("Leave empty for a tree that stays green")]
    public Sprite autumn;
    public Sprite snowy;

    public Sprite Get(PlantLook look)
    {
      if (look == PlantLook.Snowy)
        return snowy;
      return look == PlantLook.Autumn && autumn != null ? autumn : green;
    }
  }

  [System.Serializable]
  public class BushLook
  {
    public Sprite ripe;
    public Sprite picked;
    public Sprite ripeSnowy;
    public Sprite pickedSnowy;

    public Sprite Get(BushState state, bool isSnowy)
    {
      if (state == BushState.None)
        return null;
      if (state == BushState.Ripe)
        return isSnowy ? ripeSnowy : ripe;
      return isSnowy ? pickedSnowy : picked;
    }
  }

  [SerializeField] private Shader shader;

  [Header("Ground")]
  [Tooltip("One per GroundType, in the same order")]
  [SerializeField] private GroundLook[] grounds;

  [Header("Plants (pivot of the sprites where they touch the ground)")]
  [SerializeField] private TreeLook[] trees;
  [SerializeField] private BushLook[] bushes;

  [Header("Highlight")]
  [SerializeField] private Sprite highlight;
  [SerializeField] private Color highlightColor = new Color(1f, 0.95f, 0.6f, 0.5f);

  // Sorting orders in the Ground sorting layer. Trees, buildings and villagers are in the Agent layer, above all of them.
  private const int GroundOrder = 0;
  private const int EdgeOrder = GroundOrder + FlatLayer.OrderRange; // One range per GroundType
  private const int GroundTypeCount = (int)GroundType.Snow + 1;
  private const int FieldOrder = EdgeOrder + GroundTypeCount * FlatLayer.OrderRange;
  public const int ClosedLandOrder = FieldOrder + FlatLayer.OrderRange;
  private const int HighlightOrder = ClosedLandOrder + FlatLayer.OrderRange;

  // What is over this waits for the next frame, so that a change of the whole map does not freeze the game
  private const double MaxMillisecondsPerFrame = 2;
  private readonly System.Diagnostics.Stopwatch frameTime = new System.Diagnostics.Stopwatch();
  private bool isDrawn;

  private readonly SpriteShapes shapes = new SpriteShapes();
  private readonly List<MapLayer> layers = new List<MapLayer>();
  private GroundMap groundMap;
  private MapLayer ground;
  private readonly MapLayer[] edges = new MapLayer[GroundTypeCount];
  private MapLayer fields;
  private MapLayer highlights;
  private MapLayer forest;
  private MapLayer undergrowth;

  public int TreeVariantCount => trees.Length;

  /// <summary>Call this before any tile is created.</summary>
  public void Initialize(int width, int height)
  {
    groundMap = new GroundMap(width, height);
    ground = AddFlatLayer("Ground", GroundOrder, Color.white);
    for (int type = 0; type < GroundTypeCount; type++)
    {
      if (grounds[type].edges.Length > 0)
        edges[type] = AddFlatLayer($"{(GroundType)type} edges", EdgeOrder + type * FlatLayer.OrderRange, Color.white);
    }
    fields = AddFlatLayer("Fields", FieldOrder, Color.white);
    highlights = AddFlatLayer("Highlight", HighlightOrder, highlightColor);
    forest = AddStandingLayer("Trees", 0);
    // Just behind what stands on the same tile, so that a villager picking berries hides the bush, not the other way round
    undergrowth = AddStandingLayer("Bushes", -1);
  }

  // After the simulation and the interface, so that all changes of a frame are drawn together
  void LateUpdate()
  {
    frameTime.Restart();
    while (HasTimeLeft() && groundMap.TryTakeOutdated(out Vector2Int position))
      UpdateEdges(position);

    // One chunk of each layer in turn, so that the ground and the plants of a place change at about the same time
    bool isUpToDate = false;
    while (!isUpToDate && HasTimeLeft())
    {
      isUpToDate = true;
      foreach (MapLayer layer in layers)
        isUpToDate &= !layer.RefreshOldest();
    }
    isDrawn = true;
  }

  // The first frame draws the whole map
  private bool HasTimeLeft() => !isDrawn || frameTime.Elapsed.TotalMilliseconds < MaxMillisecondsPerFrame;

  void OnDestroy()
  {
    foreach (MapLayer layer in layers)
      layer.Destroy();
  }

  /// <summary>Adds a layer lying flat on the map, below trees, buildings and villagers.</summary>
  public MapLayer AddFlatLayer(string layerName, int sortingOrder, Color color)
  {
    var layer = new FlatLayer(transform, shapes, shader, layerName, sortingOrder, color);
    layers.Add(layer);
    return layer;
  }

  private MapLayer AddStandingLayer(string layerName, int orderOffset)
  {
    var layer = new StandingLayer(transform, shapes, shader, layerName, orderOffset);
    layers.Add(layer);
    return layer;
  }

  public void SetGround(Vector2Int position, GroundType type)
  {
    if (!groundMap.Set(position, type))
      return;
    Sprite[] tiles = grounds[(int)type].tiles;
    ground.Set(position, tiles[GetVariant(position, tiles.Length)]);
  }

  private void UpdateEdges(Vector2Int position)
  {
    for (int type = 0; type < GroundTypeCount; type++)
    {
      if (edges[type] == null)
        continue;
      int picture = groundMap.GetEdge(position, (GroundType)type);
      edges[type].Set(position, picture >= 0 ? grounds[type].edges[picture] : null);
    }
  }

  // Always the same for a tile
  private static int GetVariant(Vector2Int position, int count)
  {
    uint hash = (uint)(position.x * 73856093) ^ (uint)(position.y * 83492791);
    hash = (hash ^ (hash >> 13)) * 1274126177u;
    return (int)((hash >> 16) % (uint)count);
  }

  /// <summary>Shows worked land over the ground, snow included, or removes it with null.</summary>
  public void SetField(Vector2Int position, Sprite field) => fields.Set(position, field);

  public void SetHighlight(Vector2Int position, bool isOn) => highlights.Set(position, isOn ? highlight : null);

  public void SetTree(Vector2Int position, bool isStanding, int variant, PlantLook look)
  {
    forest.Set(position, isStanding ? trees[variant].Get(look) : null);
  }

  /// <param name="variant">Any number: it is brought back to the bushes there are</param>
  public void SetBush(Vector2Int position, BushState state, int variant, bool isSnowy)
  {
    undergrowth.Set(position, bushes[variant % bushes.Length].Get(state, isSnowy));
  }
}
