using UnityEngine;

[CreateAssetMenu(menuName = "Buildings/BuildingData")]
public class BuildingData : ScriptableObject
{
  public string buildingName;
  public GameObject prefab;                // Bâtiment terminé
  public GameObject constructionSitePrefab; // Variante chantier
  public ResourceContainer constructionCost;
  public int housingCapacity;
}
