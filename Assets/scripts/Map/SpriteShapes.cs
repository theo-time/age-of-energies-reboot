using System.Collections.Generic;
using UnityEngine;

/// <summary>The outline of a sprite, ready to be copied into the mesh of a MapLayer.</summary>
public class SpriteShape
{
  public readonly Vector3[] Vertices; // Relative to the center of the tile
  public readonly Vector2[] Uvs;
  public readonly ushort[] Triangles;

  public SpriteShape(Sprite sprite, Vector2 offset, Vector2 scale)
  {
    Vertices = System.Array.ConvertAll(sprite.vertices, vertex => (Vector3)(vertex * scale + offset));
    Uvs = sprite.uv;
    Triangles = sprite.triangles;
  }
}

/// <summary>Keeps the shapes of the sprites in use. Reading them from a sprite is slow.</summary>
public class SpriteShapes
{
  private readonly Dictionary<Sprite, SpriteShape> shapes = new Dictionary<Sprite, SpriteShape>();

  /// <summary>The shape of a sprite, centered on its tile unless Add placed it elsewhere.</summary>
  public SpriteShape Get(Sprite sprite)
  {
    return shapes.TryGetValue(sprite, out SpriteShape shape) ? shape : Add(sprite, Vector2.zero, Vector2.one);
  }

  public SpriteShape Add(Sprite sprite, Vector2 offset, Vector2 scale)
  {
    var shape = new SpriteShape(sprite, offset, scale);
    shapes[sprite] = shape;
    return shape;
  }
}
