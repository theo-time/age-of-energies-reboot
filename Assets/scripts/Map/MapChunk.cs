using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A part of a MapLayer: the sprites of some neighbouring tiles in a single mesh. Unity skips it when it is off screen.
/// </summary>
public class MapChunk
{
  // Shared by all chunks: only one is rebuilt at a time
  private static readonly List<Vector3> vertices = new List<Vector3>();
  private static readonly List<Vector2> uvs = new List<Vector2>();
  private static readonly List<Color> colors = new List<Color>();
  private static readonly List<int> triangles = new List<int>();

  private const float PixelsPerUnit = 64f; // Of the plant sprites

  private readonly SortedList<Vector2Int, Sprite> sprites = new SortedList<Vector2Int, Sprite>(new BackToFront());
  private readonly MeshRenderer renderer;
  private readonly Mesh mesh;

  public bool IsDirty { get; private set; }

  public MapChunk(Transform parent, string name, string sortingLayer, int sortingOrder)
  {
    var chunkObject = new GameObject(name);
    chunkObject.transform.SetParent(parent, false);
    mesh = new Mesh { name = name };
    mesh.MarkDynamic();
    chunkObject.AddComponent<MeshFilter>().sharedMesh = mesh;

    renderer = chunkObject.AddComponent<MeshRenderer>();
    renderer.sortingLayerName = sortingLayer;
    renderer.sortingOrder = sortingOrder;
    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    renderer.receiveShadows = false;
  }

  /// <returns>False if nothing changed</returns>
  public bool Set(Vector2Int position, Sprite sprite)
  {
    sprites.TryGetValue(position, out Sprite current);
    if (ReferenceEquals(current, sprite))
      return false;

    if (sprite == null)
      sprites.Remove(position);
    else
      sprites[position] = sprite;
    IsDirty = true;
    return true;
  }

  /// <param name="scatter">How far sprites may stand from the center of their tile, in map units</param>
  public void Rebuild(SpriteShapes shapes, Material material, Color color, Vector2 scatter)
  {
    IsDirty = false;
    vertices.Clear();
    uvs.Clear();
    colors.Clear();
    triangles.Clear();

    foreach (KeyValuePair<Vector2Int, Sprite> tile in sprites)
    {
      SpriteShape shape = shapes.Get(tile.Value);
      Vector3 center = IsometricUtils.GridToIso(tile.Key) + GetScatter(tile.Key, scatter);
      int firstVertex = vertices.Count;
      foreach (Vector3 vertex in shape.Vertices)
      {
        vertices.Add(center + vertex);
        colors.Add(color);
      }
      uvs.AddRange(shape.Uvs);
      foreach (ushort index in shape.Triangles)
        triangles.Add(firstVertex + index);
    }

    mesh.Clear();
    mesh.SetVertices(vertices);
    mesh.SetUVs(0, uvs);
    mesh.SetColors(colors);
    mesh.SetTriangles(triangles, 0); // Also computes the bounds
    renderer.sharedMaterial = material;
    renderer.enabled = sprites.Count > 0;
  }

  // Always the same for a tile, on whole pixels to keep the sprites sharp
  private static Vector2 GetScatter(Vector2Int position, Vector2 scatter)
  {
    if (scatter == Vector2.zero)
      return Vector2.zero;
    uint hash = (uint)(position.x * 374761393) ^ (uint)(position.y * 668265263);
    hash = (hash ^ (hash >> 13)) * 1274126177u;
    float x = (hash & 0xFF) / 127.5f - 1f;
    float y = ((hash >> 16) & 0xFF) / 127.5f - 1f;
    return new Vector2(Mathf.Round(x * scatter.x * PixelsPerUnit), Mathf.Round(y * scatter.y * PixelsPerUnit)) / PixelsPerUnit;
  }

  public void Destroy() => Object.Destroy(mesh);

  // Sprites drawn later cover the others: from the back of the map to the front
  private class BackToFront : IComparer<Vector2Int>
  {
    public int Compare(Vector2Int a, Vector2Int b)
    {
      int depth = (b.x + b.y).CompareTo(a.x + a.y);
      return depth != 0 ? depth : a.x.CompareTo(b.x);
    }
  }
}
