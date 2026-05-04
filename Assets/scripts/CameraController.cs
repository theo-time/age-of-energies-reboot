using UnityEngine;

public class CameraController : MonoBehaviour
{
  [SerializeField] private GameConfig config;

  [Header("Keyboard Settings")]
  public float moveSpeed = 5f;

  [Header("Mouse Drag Settings")]
  public float dragSpeed = 2f;
  private Vector3 lastMousePosition;

  [Header("Scroll Zoom Settings")]
  [Tooltip("Zoom multiplier per scroll notch (e.g. 1.2 means 20% size change per scroll)")]
  public float zoomMultiplier = 1.1f;
  public float minZoom = 1f;
  private float maxZoom = 1000000f;

  void Start()
  {
    CenterCameraOnGrid();
  }

  void CenterCameraOnGrid()
  {
    if (config != null)
    {
      float centerX = (config.environment.gridWidth * config.environment.tileSize) / 2f;
      float centerY = (config.environment.gridHeight * config.environment.tileSize) / 2f;

      transform.position = new Vector3(centerX, centerY, transform.position.z);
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
  }

  void HandleKeyboardMovement()
  {
    float moveX = Input.GetAxis("Horizontal");
    float moveY = Input.GetAxis("Vertical");
    Vector3 move = new Vector3(moveX, moveY, 0f);
    transform.position += move * moveSpeed * Time.deltaTime;
  }

  void HandleMouseDrag()
  {
    // Don't drag camera if mouse is over UI
    if (TimeManager.Instance != null && TimeManager.IsMouseOverUI)
      return;

    if (Input.GetMouseButtonDown(0))
    {
      lastMousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
    }

    if (Input.GetMouseButton(0))
    {
      Vector3 currentMouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
      Vector3 delta = lastMousePosition - currentMouseWorld;

      transform.position += delta;
    }
  }

  void HandleMouseScroll()
  {
    // Don't zoom camera if mouse is over UI
    if (TimeManager.Instance != null && TimeManager.IsMouseOverUI)
      return;

    float scroll = Input.GetAxis("Mouse ScrollWheel");

    if (Mathf.Abs(scroll) > 0.01f)
    {
      // Exponential zoom: same scroll amount always multiplies/divides by same factor
      // Positive scroll (zoom in) = decrease size = divide by multiplier
      // Negative scroll (zoom out) = increase size = multiply by multiplier
      // Formula: newSize = currentSize * zoomMultiplier^(-scroll * sensitivity)
      float scrollSensitivity = 10f; // Adjust how much one scroll notch affects zoom
      float zoomFactor = Mathf.Pow(zoomMultiplier, -scroll * scrollSensitivity);
      float newSize = Camera.main.orthographicSize * zoomFactor;
      newSize = Mathf.Clamp(newSize, minZoom, maxZoom);
      Camera.main.orthographicSize = newSize;
    }
  }
}
