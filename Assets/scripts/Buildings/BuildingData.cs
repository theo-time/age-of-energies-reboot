using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class BuildingLook
{
  public Sprite plain;
  public Sprite snowy;

  public Sprite Get(bool isSnowy) => isSnowy ? snowy : plain;
}

[CreateAssetMenu(menuName = "Buildings/BuildingData")]
public class BuildingData : ScriptableObject
{
  public string buildingName;
  public GameObject prefab;                // Bâtiment terminé
  public GameObject constructionSitePrefab; // Variante chantier

  [Header("Look (pivot of the sprites in the middle of the land)")]
  [Tooltip("Leave empty to keep the sprite of the prefab")]
  public BuildingLook look;
  [Tooltip("The construction site, from the first day to the last. Leave empty to keep the sprite of its prefab.")]
  public BuildingLook[] siteLooks;

  [Header("Construction and effects")]
  public List<ResourceAmount> constructionCost;
  public int HousingCapacity;

  [Min(0.01f)]
  [Tooltip("Waking days one villager needs to build it. Several builders share the work.")]
  public float WorkDays = 1.5f;

  [Min(1)]
  [Tooltip("Side of the square of tiles it stands on, entrance included. See Footprint.")]
  public int Size = 1;

  [Tooltip("Villagers walk around it, and only step on its entrance. Off for land such as fields.")]
  public bool BlocksWay = true;

  [Min(0)]
  [Tooltip("Width in tiles of the square around it where nothing can be built")]
  public int SquareWidth;

  [Tooltip("Removes trees and bushes from the land when the site opens. They never grow back.")]
  public bool ClearsLand;

  [Min(0)]
  [Tooltip("Food the common store can hold in addition once this is built")]
  public int FoodStorage;

  public int GetCost(ResourceType resourceType)
  {
    int total = 0;
    foreach (var entry in constructionCost)
    {
      if (entry.resourceType == resourceType)
        total += entry.amount;
    }
    return total;
  }

  public Dictionary<ResourceType, int> GetCostDictionary()
  {
    Dictionary<ResourceType, int> dict = new Dictionary<ResourceType, int>();
    foreach (var entry in constructionCost)
    {
      dict[entry.resourceType] = entry.amount;
    }
    return dict;
  }
}
