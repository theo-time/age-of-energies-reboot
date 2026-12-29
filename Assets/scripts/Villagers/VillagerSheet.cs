using System.Collections.Generic;
using UnityEngine;

public enum VillagerPose
{
  Idle,
  Walk,
  Chop,
  Build,
  Pick
}

/// <summary>
/// All the pictures of a villager, cut from one texture: one row for each of the 8 directions, one column for each frame
/// of each pose. ArtSource/export_unity.py puts them together in the same order.
/// </summary>
public class VillagerSheet
{
  private const int CellWidth = 72;
  private const int CellHeight = 64;
  private const int FeetHeight = 14; // Pixels under the point where the villager stands
  private const float PixelsPerUnit = 64f;
  private const int DirectionCount = 8;

  // In the order of VillagerPose
  private static readonly int[] frameCounts = { 1, 8, 4, 4, 4 };
  private static readonly int[] firstColumns = { 0, 1, 9, 13, 17 };

  private static readonly Dictionary<Texture2D, VillagerSheet> sheets = new Dictionary<Texture2D, VillagerSheet>();

  private readonly Texture2D texture;
  private readonly Dictionary<Vector2Int, Sprite> sprites = new Dictionary<Vector2Int, Sprite>();

  private VillagerSheet(Texture2D texture)
  {
    this.texture = texture;
  }

  /// <summary>All villagers with the same texture share their sprites.</summary>
  public static VillagerSheet Get(Texture2D texture)
  {
    if (!sheets.TryGetValue(texture, out VillagerSheet sheet))
    {
      sheet = new VillagerSheet(texture);
      sheets[texture] = sheet;
    }
    return sheet;
  }

  /// <param name="heading">Direction on the grid, not on screen</param>
  /// <param name="frame">Any number from 0 up: it starts again after the last frame of the pose</param>
  public Sprite GetSprite(VillagerPose pose, Vector2 heading, int frame)
  {
    var cell = new Vector2Int(firstColumns[(int)pose] + frame % frameCounts[(int)pose], GetDirection(heading));
    if (!sprites.TryGetValue(cell, out Sprite sprite) || sprite == null) // Unity destroys sprites when the scene changes
    {
      // Textures start at the bottom, the first direction is at the top
      var area = new Rect(cell.x * CellWidth, texture.height - (cell.y + 1) * CellHeight, CellWidth, CellHeight);
      sprite = Sprite.Create(texture, area, new Vector2(0.5f, (float)FeetHeight / CellHeight), PixelsPerUnit, 0, SpriteMeshType.FullRect);
      sprites[cell] = sprite;
    }
    return sprite;
  }

  /// <summary>The closest of the 8 directions: 0 towards +x of the grid, 2 towards +y.</summary>
  public static int GetDirection(Vector2 heading)
  {
    float turns = Mathf.Atan2(heading.y, heading.x) / (2f * Mathf.PI);
    return (Mathf.RoundToInt(turns * DirectionCount) + DirectionCount) % DirectionCount;
  }
}
