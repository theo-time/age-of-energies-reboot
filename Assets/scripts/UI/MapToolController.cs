using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the map tool the player has selected: highlights the tiles under the mouse and applies the tool
/// on click or drag. While a tool is active, the left button no longer drags the camera.
/// </summary>
public class MapToolController : MonoBehaviour
{
  public static MapToolController Instance { get; private set; }

  public MapTool ActiveTool { get; private set; }
  public bool HasActiveTool => ActiveTool != null;

  public event Action ToolChanged;

  private readonly List<Tile> highlighted = new List<Tile>();
  private Vector2 lastDragPosition;
  private bool isDragging;

  void Awake()
  {
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;
  }

  /// <summary>Activates a tool. Null goes back to the camera.</summary>
  public void Select(MapTool tool)
  {
    ActiveTool = tool;
    isDragging = false;
    ClearHighlight();
    ToolChanged?.Invoke();
  }

  void Update()
  {
    if (!HasActiveTool)
      return;

    if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
    {
      Select(null);
      return;
    }

    Vector2 gridPosition = IsometricUtils.IsoToGrid(Camera.main.ScreenToWorldPoint(Input.mousePosition));
    GridEnvironment.Instance.TryGetTile(gridPosition, out Tile tile);
    if (PointerOverUI.Check())
      tile = null;

    Highlight(tile);
    HandleClick(gridPosition, tile);
  }

  private void HandleClick(Vector2 gridPosition, Tile tile)
  {
    if (Input.GetMouseButtonUp(0))
      isDragging = false;

    if (Input.GetMouseButtonDown(0) && tile != null)
    {
      isDragging = ActiveTool.ActsOnDrag;
      lastDragPosition = gridPosition;
      ActiveTool.Apply(tile);
    }
    else if (isDragging)
    {
      ApplyAlong(lastDragPosition, gridPosition);
      lastDragPosition = gridPosition;
    }
  }

  // A fast mouse jumps over tiles between two frames: apply the tool on the whole segment
  private void ApplyAlong(Vector2 from, Vector2 to)
  {
    int steps = Mathf.CeilToInt(Vector2.Distance(from, to));
    for (int i = 1; i <= steps; i++)
    {
      if (GridEnvironment.Instance.TryGetTile(Vector2.Lerp(from, to, (float)i / steps), out Tile tile))
        ActiveTool.Apply(tile);
    }
  }

  private void Highlight(Tile tile)
  {
    ClearHighlight();
    if (tile == null)
      return;

    highlighted.AddRange(ActiveTool.GetPreview(tile));
    foreach (Tile preview in highlighted)
      preview.SetHovered(true);
  }

  private void ClearHighlight()
  {
    foreach (Tile tile in highlighted)
      tile.SetHovered(false);
    highlighted.Clear();
  }
}
