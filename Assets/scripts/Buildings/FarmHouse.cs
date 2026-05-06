using UnityEngine;

public class FarmHouse : Building
{
  private void Start()
  {
    // Debug.Log($"[FarmHouse] Farm initialized on tile {Tile.name}");
  }

  public override void Initialize(Tile tile)
  {
    base.Initialize(tile);
    HousingCapacity = 5;
    // Ajoutez ici logique spécifique à la ferme (production, habitants, etc.)
  }
}