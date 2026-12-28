using System.Collections.Generic;

/// <summary>
/// Something the player does on the map with the mouse: painting closed areas, placing a building...
/// MapToolController runs the active one.
/// </summary>
public abstract class MapTool
{
  /// <summary>Shown to the player while the tool is active.</summary>
  public abstract string Hint { get; }

  /// <summary>True to act on every tile the mouse is dragged over, false to act on clicks only.</summary>
  public virtual bool ActsOnDrag => false;

  /// <summary>Tiles to highlight when the mouse is over the given tile.</summary>
  public abstract IEnumerable<Tile> GetPreview(Tile tile);

  public abstract void Apply(Tile tile);
}
