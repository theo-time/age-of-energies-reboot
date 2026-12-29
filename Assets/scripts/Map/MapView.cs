using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws what lies or grows on the map: ground, fields, trees. Tiles tell it what they look like, it never reads the simulation.
/// Buildings and villagers are few and draw themselves.
/// </summary>
public class MapView : MonoBehaviour
{
  [System.Serializable]
  public class TreeLook
  {
    public Sprite sprite;
    public Vector2 offset;
    public Vector2 scale = Vector2.one;
  }

  [SerializeField] private Shader shader;

  [Header("Ground")]
  [SerializeField] private Sprite grass;
  [SerializeField] private Sprite snow;
  [SerializeField] private Sprite berriesOnGrass;
  [SerializeField] private Sprite berriesOnSnow;

  [Header("Trees")]
  [SerializeField] private TreeLook[] trees;

  [Header("Highlight")]
  [SerializeField] private Sprite highlight;
  [SerializeField] private Color highlightColor = new Color(1f, 0.95f, 0.6f, 0.5f);

  // Sorting orders in the Ground sorting layer. Trees, buildings and villagers are in the Agent layer, above all of them.
  private const int GroundOrder = 0;
  private const int FieldOrder = GroundOrder + FlatLayer.OrderRange;
  public const int ClosedLandOrder = FieldOrder + FlatLayer.OrderRange;
  private const int HighlightOrder = ClosedLandOrder + FlatLayer.OrderRange;

  private const int MaxChunksPerFrame = 5;
  private bool isDrawn;

  private readonly SpriteShapes shapes = new SpriteShapes();
  private readonly List<MapLayer> layers = new List<MapLayer>();
  private MapLayer ground;
  private MapLayer fields;
  private MapLayer highlights;
  private MapLayer forest;

  public int TreeVariantCount => trees.Length;

  /// <summary>Call this before any tile is created.</summary>
  public void Initialize()
  {
    foreach (TreeLook tree in trees)
      shapes.Add(tree.sprite, tree.offset, tree.scale);

    ground = AddFlatLayer("Ground", GroundOrder, Color.white);
    fields = AddFlatLayer("Fields", FieldOrder, Color.white);
    highlights = AddFlatLayer("Highlight", HighlightOrder, highlightColor);
    forest = new StandingLayer(transform, shapes, shader, "Trees");
    layers.Add(forest);
  }

  // After the simulation and the interface, so that all changes of a frame are drawn together
  void LateUpdate()
  {
    foreach (MapLayer layer in layers)
      layer.Refresh(isDrawn ? MaxChunksPerFrame : int.MaxValue);
    isDrawn = true;
  }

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

  /// <param name="bare">What the ground is without snow and berries, or null for grass</param>
  public void SetGround(Vector2Int position, Sprite bare, bool hasBerries, bool isSnowy)
  {
    Sprite sprite;
    if (hasBerries)
      sprite = isSnowy ? berriesOnSnow : berriesOnGrass;
    else if (isSnowy)
      sprite = snow;
    else
      sprite = bare != null ? bare : grass;
    ground.Set(position, sprite);
  }

  /// <summary>Shows worked land over the ground, snow included, or removes it with null.</summary>
  public void SetField(Vector2Int position, Sprite field) => fields.Set(position, field);

  public void SetHighlight(Vector2Int position, bool isOn) => highlights.Set(position, isOn ? highlight : null);

  public void SetTree(Vector2Int position, bool isStanding, int variant)
  {
    forest.Set(position, isStanding ? trees[variant].sprite : null);
  }
}
