using UnityEngine;

/// <summary>Draws a villager: who they are, what they are doing and where they are heading.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class VillagerView : MonoBehaviour
{
  [Tooltip("One texture per kind of villager, see VillagerSheet")]
  [SerializeField] private Texture2D[] looks;

  private const float WalkFramesPerTile = 8.3f; // The feet stay in place on the ground at this pace: 8 / (4 * STRIDE) in ArtSource/models.py
  private const float MaxWalkFramesPerSecond = 24f; // Enough for normal speed, about 2.4 tiles a second. When time flies, legs would only be a blur
  private const float WorkFramesPerSecond = 5f;

  private SpriteRenderer spriteRenderer;
  private VillagerSheet sheet;
  private VillagerPose pose;
  private Vector2 heading = new Vector2(-1f, -1f); // Facing the player
  private float frame;

  public void Initialize(int id)
  {
    spriteRenderer = GetComponent<SpriteRenderer>();
    sheet = VillagerSheet.Get(looks[id % looks.Length]);
    // Villagers who do the same thing do not move as one
    frame = id * 3 % 8;
    Refresh();
  }

  public void SetVisible(bool isVisible) => spriteRenderer.enabled = isVisible;

  public void SetSortingOrder(int order) => spriteRenderer.sortingOrder = order;

  /// <summary>Call this once per frame.</summary>
  /// <param name="newHeading">On the grid. Zero to keep facing the same way.</param>
  /// <param name="walked">Tiles since the last frame</param>
  public void Show(VillagerPose newPose, Vector2 newHeading, float walked)
  {
    pose = newPose;
    if (newHeading != Vector2.zero)
      heading = newHeading;
    if (pose == VillagerPose.Walk)
      frame += Mathf.Min(walked * WalkFramesPerTile, MaxWalkFramesPerSecond * Time.deltaTime);
    else if (!TimeManager.Instance.IsPaused)
      frame += WorkFramesPerSecond * Time.deltaTime;
    if (spriteRenderer.enabled)
      Refresh();
  }

  private void Refresh() => spriteRenderer.sprite = sheet.GetSprite(pose, heading, (int)frame);
}
