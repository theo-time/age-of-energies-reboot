using UnityEngine;

public class Tile : MonoBehaviour
{
  public Vector2Int GridPosition { get; private set; }
  
  public ResourceContainer Resources = new ResourceContainer();

  public void Initialize(Vector2Int position)
  {
    GridPosition = position;
    name = $"Tile_{position.x}_{position.y}";
  }
}
