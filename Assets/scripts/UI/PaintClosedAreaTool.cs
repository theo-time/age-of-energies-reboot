using System.Collections.Generic;

/// <summary>
/// Paints or erases closed areas with a square brush.
/// </summary>
public class PaintClosedAreaTool : MapTool
{
  private readonly VillageOrders orders;
  private readonly bool closes;
  private readonly int brushRadius;

  public override string Hint => (closes ? "Drag to close land." : "Drag to reopen land.") + " Right click or Esc to stop.";
  public override bool ActsOnDrag => true;

  public PaintClosedAreaTool(VillageOrders orders, bool closes, int brushRadius)
  {
    this.orders = orders;
    this.closes = closes;
    this.brushRadius = brushRadius;
  }

  public override IEnumerable<Tile> GetPreview(Tile tile)
  {
    yield return tile;
    foreach (Tile neighbor in GridEnvironment.Instance.GetNeighboringTiles(tile, brushRadius))
      yield return neighbor;
  }

  public override void Apply(Tile tile)
  {
    foreach (Tile painted in GetPreview(tile))
      orders.SetClosed(painted.GridPosition, closes);
  }
}
