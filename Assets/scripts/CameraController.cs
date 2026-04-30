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
  public float zoomSpeed = 5f;
  public float minZoom = 2f;
  public float maxZoom = 20f;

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
    float scroll = Input.GetAxis("Mouse ScrollWheel");

    if (Mathf.Abs(scroll) > 0.01f)
    {
      float newSize = Camera.main.orthographicSize - scroll * zoomSpeed;
      newSize = Mathf.Clamp(newSize, minZoom, maxZoom);
      Camera.main.orthographicSize = newSize;
    }
  }
}
