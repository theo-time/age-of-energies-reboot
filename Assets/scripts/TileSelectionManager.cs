using UnityEngine;

public class TileSelectionManager : MonoBehaviour
{
  [SerializeField] private Camera targetCamera;

  private Tile hoveredTile;

  private void Awake()
  {
    if (targetCamera == null)
    {
      targetCamera = Camera.main;
    }
  }

  private void Update()
  {
    // UpdateHoveredTile();
    // HandleSelectionInput();
  }

  private void UpdateHoveredTile()
  {
    if (TimeManager.Instance != null && TimeManager.IsMouseOverUI)
    {
      SetHoveredTile(null);
      return;
    }

    if (targetCamera == null)
    {
      targetCamera = Camera.main;
      if (targetCamera == null)
      {
        SetHoveredTile(null);
        return;
      }
    }

    Vector3 mouseWorldsource = targetCamera.ScreenToWorldPoint(Input.mousePosition);
    Vector3 mouseGrid = IsometricUtils.IsoToGrid(new Vector2(mouseWorldsource.x, mouseWorldsource.y));
    Tile tileUnderMouse = GridEnvironment.Instance != null
      ? GridEnvironment.Instance.GetTileAtGridPos(new Vector2(mouseGrid.x, mouseGrid.y))
      : null;
    SetHoveredTile(tileUnderMouse);
  }

  private void SetHoveredTile(Tile nextTile)
  {
    if (hoveredTile == nextTile)
    {
      return;
    }

    if (hoveredTile != null)
    {
      hoveredTile.SetHovered(false);
    }

    hoveredTile = nextTile;

    if (hoveredTile != null)
    {
      hoveredTile.SetHovered(true);
    }
  }

  private void HandleSelectionInput()
  {
    // Intentionally left blank for upcoming click-to-select behavior.
  }

  private void OnDisable()
  {
    SetHoveredTile(null);
  }
}
