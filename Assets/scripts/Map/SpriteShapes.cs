using System.Collections.Generic;
using UnityEngine;

/// <summary>The outline of a sprite, ready to be copied into the mesh of a MapLayer.</summary>
public class SpriteShape
{
  public readonly Vector3[] Vertices; // Relative to the pivot of the sprite
  public readonly Vector2[] Uvs;
  public readonly ushort[] Triangles;

  public SpriteShape(Sprite sprite)
  {
    Vertices = System.Array.ConvertAll(sprite.vertices, vertex => (Vector3)vertex);
    Uvs = sprite.uv;
    Triangles = sprite.triangles;
  }
}

/// <summary>Keeps the shapes of the sprites in use. Reading them from a sprite is slow.</summary>
public class SpriteShapes
{
  private readonly Dictionary<Sprite, SpriteShape> shapes = new Dictionary<Sprite, SpriteShape>();

  /// <summary>The shape of a sprite. Its pivot goes to the center of the tile.</summary>
  public SpriteShape Get(Sprite sprite)
  {
    if (!shapes.TryGetValue(sprite, out SpriteShape shape))
    {
      shape = new SpriteShape(sprite);
      shapes[sprite] = shape;
    }
    return shape;
  }
}
