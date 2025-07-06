using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Buildings/BuildingData")]
public class BuildingData : ScriptableObject
{
  public string buildingName;
  public GameObject prefab;                // Bâtiment terminé
  public GameObject constructionSitePrefab; // Variante chantier
  public List<ResourceAmount> constructionCost;
  public int housingCapacity;

  public Dictionary<string, int> GetCostDictionary()
  {
    Dictionary<string, int> dict = new Dictionary<string, int>();
    foreach (var entry in constructionCost)
    {
      dict[entry.resourceName] = entry.amount;
    }
    return dict;
  }
}
