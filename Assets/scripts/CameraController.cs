using UnityEngine;

public class CameraController : MonoBehaviour
{
  [SerializeField] private GameConfig config;

  [Header("Keyboard Settings")]
  public float moveSpeed = 5f;

  [Header("Mouse Drag Settings")]
  public float dragSpeed = 2f;
  private readonly DragGesture drag = new DragGesture();
  private Vector3 dragAnchor; // The point of the map held by the mouse

  [Header("Scroll Zoom Settings")]
  [Tooltip("Zoom multiplier per scroll notch (e.g. 1.2 means 20% size change per scroll)")]
  public float zoomMultiplier = 1.05f;
  public float minZoom = 1f;
  private float maxZoom = 1000000f;

  [Header("Zoom to Mouse Settings")]
  [Tooltip("Anchor strength: 1 = mouse position stays fixed during zoom, 0 = standard zoom from camera center")]
  [Range(0f, 1f)]
  private float zoomToMouseSpeed = 1f;

  [Tooltip("Smooth zoom interpolation speed (0 = instant, higher = smoother but slower)")]
  [Range(0f, 20f)]
  private float zoomSmoothSpeed = 10f;

  private float targetOrthographicSize;

  void Start()
  {
    CenterCameraOnGrid();
    targetOrthographicSize = Camera.main.orthographicSize;
  }

  void CenterCameraOnGrid()
  {
    if (config != null)
    {
      Vector2 centerGridPos;

      if (config.camera.enableInitCameraOnSpawnArea)
      {
        // Center on spawn area
        centerGridPos = (config.population.spawnAreaMin + config.population.spawnAreaMax) / 2f;
      }
      else
      {
        // Center on entire grid
        centerGridPos = new Vector2(config.environment.gridWidth * config.environment.tileSize / 2f, config.environment.gridHeight * config.environment.tileSize / 2f);
      }

      Vector2 isoCenter = IsometricUtils.GridToIso(centerGridPos);
      transform.position = new Vector3(isoCenter.x, isoCenter.y, transform.position.z);
    }
    else
    {
      Debug.LogWarning("CameraController: GameConfig not assigned. Cannot center camera.");
    }
  }

  void Update()
  {
    HandleKeyboardMovement();
    HandleMouseDrag();
    HandleMouseScroll();

    // Smooth interpolation to target zoom with position correction
    if (zoomSmoothSpeed > 0f)
    {
      float oldSize = Camera.main.orthographicSize;
      Camera.main.orthographicSize = Mathf.Lerp(oldSize, targetOrthographicSize, Time.deltaTime * zoomSmoothSpeed);
      float newSize = Camera.main.orthographicSize;
      
      // Apply zoom correction for the actual zoom that occurred this frame
      if (!Mathf.Approximately(oldSize, newSize))
      {
        float frameZoomFactor = newSize / oldSize;
        ApplyZoom(frameZoomFactor);
      }
    }
    else
    {
      float oldSize = Camera.main.orthographicSize;
      Camera.main.orthographicSize = targetOrthographicSize;
      float newSize = Camera.main.orthographicSize;
      
      if (!Mathf.Approximately(oldSize, newSize))
      {
        float frameZoomFactor = newSize / oldSize;
        ApplyZoom(frameZoomFactor);
      }
    }
  }

  void HandleKeyboardMovement()
  {
    float moveX = Input.GetAxis("Horizontal");
    float moveY = Input.GetAxis("Vertical");
    Vector3 move = new Vector3(moveX, moveY, 0f) * moveSpeed * Time.deltaTime;
    transform.position += move;
  }

  void HandleMouseDrag()
  {
    // The left button drags the camera, unless the mouse is over the interface or used by a map tool
    bool isBlocked = PointerOverUI.Check() || (MapToolController.Instance != null && MapToolController.Instance.HasActiveTool);
    bool starts = drag.Update(Input.GetMouseButtonDown(0), Input.GetMouseButton(0), isBlocked);
    if (!drag.IsDragging)
      return;

    Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
    if (starts)
      dragAnchor = mouseWorld;
    transform.position += dragAnchor - mouseWorld;
  }
  void HandleMouseScroll()
  {
    // Don't zoom camera if mouse is over UI
    if (PointerOverUI.Check())
      return;

    float scroll = Input.GetAxis("Mouse ScrollWheel");

    if (Mathf.Abs(scroll) <= 0.01f)
      return;

    // Calculate new target zoom
    float scrollSensitivity = 3f;
    float zoomFactor = Mathf.Pow(zoomMultiplier, -scroll * scrollSensitivity);
    float newSize = Mathf.Clamp(targetOrthographicSize * zoomFactor, minZoom, maxZoom);
    
    targetOrthographicSize = newSize;
  }

  /// <summary>
  /// Apply zoom correction to keep mouse position anchored during zoom.
  /// Call this with the actual zoom factor applied (newSize/oldSize).
  /// </summary>
  void ApplyZoom(float zoomFactor)
  {
    // If zoom factor is 1, no correction needed
    if (Mathf.Approximately(zoomFactor, 1f))
      return;

    Vector3 mouse = Input.mousePosition;

    // Mouse position relative to screen center, normalized to [-1, 1]
    float nx = (mouse.x / Screen.width - 0.5f) * 2f;
    float ny = (mouse.y / Screen.height - 0.5f) * 2f;

    // World-space offset from camera center to mouse at current zoom level
    float currentSize = Camera.main.orthographicSize;
    Vector3 mouseOffsetFromCenter = new Vector3(
      nx * currentSize * Camera.main.aspect,
      ny * currentSize,
      0f
    );

    // Correction: how much the mouse world position shifted due to zoom
    Vector3 correction = (1f - zoomFactor) * mouseOffsetFromCenter;

    transform.position += correction * zoomToMouseSpeed;
  }
}
