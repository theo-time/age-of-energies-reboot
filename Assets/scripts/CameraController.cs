using UnityEngine;

public class CameraController : MonoBehaviour
{
  [Header("Keyboard Settings")]
  public float moveSpeed = 5f;

  [Header("Mouse Drag Settings")]
  public float dragSpeed = 2f;
  private Vector3 lastMousePosition;

  [Header("Scroll Zoom Settings")]
  public float zoomSpeed = 5f;
  public float minZoom = 2f;
  public float maxZoom = 20f;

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
        lastMousePosition = Input.mousePosition;

    if (Input.GetMouseButton(0))
    {
        Vector3 delta = Input.mousePosition - lastMousePosition;
        Vector3 move = new Vector3(-delta.x, -delta.y, 0f) * dragSpeed * Time.deltaTime;
        transform.Translate(move * Camera.main.orthographicSize / 5f, Space.World);
        lastMousePosition = Input.mousePosition;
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
