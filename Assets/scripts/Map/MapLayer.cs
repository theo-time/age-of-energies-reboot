using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sprites over the map, at most one per tile, drawn in a few large meshes instead of one by one.
/// Changes show at one of the next Refresh. The sprites of a layer must share a texture, so put them in the same atlas.
/// </summary>
public abstract class MapLayer
{
  private readonly Transform parent;
  private readonly SpriteShapes shapes;
  private readonly Material material;
  private readonly string name;
  private readonly string sortingLayer;
  private readonly Color color;

  private readonly Dictionary<Vector2Int, MapChunk> chunks = new Dictionary<Vector2Int, MapChunk>();
  private readonly List<MapChunk> dirtyChunks = new List<MapChunk>();

  protected MapLayer(Transform parent, SpriteShapes shapes, Shader shader, string name, string sortingLayer, Color color)
  {
    this.parent = parent;
    this.shapes = shapes;
    this.name = name;
    this.sortingLayer = sortingLayer;
    this.color = color;
    material = new Material(shader) { name = name };
  }

  /// <summary>Which part of the layer a tile belongs to.</summary>
  protected abstract Vector2Int GetChunk(Vector2Int position);

  protected abstract int GetSortingOrder(Vector2Int chunk);

  /// <summary>How far sprites may stand from the center of their tile, so that the grid does not show.</summary>
  protected virtual Vector2 Scatter => Vector2.zero;

  /// <summary>Shows a sprite on a tile, or nothing with null.</summary>
  public void Set(Vector2Int position, Sprite sprite)
  {
    Vector2Int key = GetChunk(position);
    if (!chunks.TryGetValue(key, out MapChunk chunk))
    {
      if (sprite == null)
        return;
      chunk = new MapChunk(parent, $"{name}_{key.x}_{key.y}", sortingLayer, GetSortingOrder(key));
      chunks[key] = chunk;
    }

    if (sprite != null)
      UseTextureOf(sprite);
    bool wasDirty = chunk.IsDirty;
    if (chunk.Set(position, sprite) && !wasDirty)
      dirtyChunks.Add(chunk);
  }

  /// <summary>Redraws what changed, oldest changes first. Call this once per frame.</summary>
  /// <param name="maxChunks">What is over this waits for the next frame, so that a change of the whole map does not freeze the game</param>
  public void Refresh(int maxChunks)
  {
    int count = Mathf.Min(maxChunks, dirtyChunks.Count);
    for (int i = 0; i < count; i++)
      dirtyChunks[i].Rebuild(shapes, material, color, Scatter);
    dirtyChunks.RemoveRange(0, count);
  }

  public void Destroy()
  {
    foreach (MapChunk chunk in chunks.Values)
      chunk.Destroy();
    Object.Destroy(material);
  }

  private void UseTextureOf(Sprite sprite)
  {
    Texture2D texture = sprite.texture;
    if (material.mainTexture == null)
      material.mainTexture = texture;
    else if (material.mainTexture != texture)
      Debug.LogError($"Map layer {name}: {sprite.name} is not in the same atlas as the other sprites, it will look wrong.");
  }
}

/// <summary>A layer lying flat on the map, in square blocks of tiles.</summary>
public class FlatLayer : MapLayer
{
  /// <summary>Sorting orders one layer can use: leave as many between two layers.</summary>
  public const int OrderRange = 1000;

  private const int BlockSize = 16;

  private readonly int sortingOrder;

  public FlatLayer(Transform parent, SpriteShapes shapes, Shader shader, string name, int sortingOrder, Color color)
    : base(parent, shapes, shader, name, "Ground", color)
  {
    this.sortingOrder = sortingOrder;
  }

  protected override Vector2Int GetChunk(Vector2Int position) => new Vector2Int(position.x / BlockSize, position.y / BlockSize);

  // Ground tiles are thick: the blocks at the front cover the side of those behind them
  protected override int GetSortingOrder(Vector2Int chunk) => sortingOrder + OrderRange - 1 - (chunk.x + chunk.y);
}

/// <summary>
/// A layer of things standing on the map, which hide villagers behind them and are hidden by those in front.
/// All tiles with the same x + y are at the same depth, so they can share a mesh, cut in stretches for the screen.
/// </summary>
public class StandingLayer : MapLayer
{
  private const int StretchLength = 24;

  private readonly int orderOffset;

  /// <param name="orderOffset">Breaks the tie between things standing on the same tile: the highest is in front</param>
  public StandingLayer(Transform parent, SpriteShapes shapes, Shader shader, string name, int orderOffset)
    : base(parent, shapes, shader, name, "Agent", Color.white)
  {
    this.orderOffset = orderOffset;
  }

  // Less in height, to stay well within the row
  protected override Vector2 Scatter => new Vector2(0.16f, 0.06f);

  protected override Vector2Int GetChunk(Vector2Int position) => new Vector2Int(position.x + position.y, position.x / (StretchLength / 2));

  protected override int GetSortingOrder(Vector2Int chunk) => IsometricUtils.CalculateSortingOrder(IsometricUtils.GridToIso(new Vector2(chunk.x, 0f))) + orderOffset;
}
