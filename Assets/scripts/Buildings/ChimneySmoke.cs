using UnityEngine;

/// <summary>Smoke over a house while its fire burns, so that a house without smoke in winter is a cold one.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ChimneySmoke : MonoBehaviour
{
  [SerializeField] private Sprite[] frames;
  [Tooltip("The picture of the house, which the smoke is drawn just over")]
  [SerializeField] private SpriteRenderer house;

  private const float FramesPerSecond = 6f;

  private SpriteRenderer spriteRenderer;
  private Building building;
  private float frame;

  void Start()
  {
    spriteRenderer = GetComponent<SpriteRenderer>();
    building = GetComponentInParent<Building>();
    // Neighbours do not smoke as one
    frame = Mathf.Abs(building.Tile.GridPosition.x * 5 + building.Tile.GridPosition.y * 7) % frames.Length;
  }

  void Update()
  {
    spriteRenderer.enabled = building.Hearth != null && building.Hearth.IsLit;
    if (!spriteRenderer.enabled)
      return;
    if (!TimeManager.Instance.IsPaused)
      frame = (frame + FramesPerSecond * Time.deltaTime) % frames.Length;
    spriteRenderer.sprite = frames[(int)frame];
    spriteRenderer.sortingOrder = house.sortingOrder + 1;
  }
}
