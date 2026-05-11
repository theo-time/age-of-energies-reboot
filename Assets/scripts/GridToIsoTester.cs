using System.Collections.Generic;
using UnityEngine;

public class GridToIsoTester : MonoBehaviour
{
  [Header("References")]
  [SerializeField] private GameConfig config;
  [SerializeField] private GameObject markerPrefab;
  [SerializeField] private Transform spawnParent;

  [Header("Generation")]
  [SerializeField] private bool generateOnStart = true;
  [SerializeField] private bool clearBeforeGenerate = true;
  [SerializeField] private Vector2Int gridSizeOverride = Vector2Int.zero;
  [SerializeField] private float markerZ = 0f;

  private readonly List<GameObject> spawnedMarkers = new List<GameObject>();

  private void Start()
  {
    if (generateOnStart)
    {
      GenerateMarkers();
    }
  }

  [ContextMenu("Generate GridToIso Markers")]
  public void GenerateMarkers()
  {
    if (markerPrefab == null)
    {
      Debug.LogError("GridToIsoTester: markerPrefab is not assigned.");
      return;
    }

    if (config == null)
    {
      Debug.LogError("GridToIsoTester: config is not assigned.");
      return;
    }

    if (clearBeforeGenerate)
    {
      ClearMarkers();
    }

    Transform parent = spawnParent != null ? spawnParent : transform;

    int width = gridSizeOverride.x > 0 ? gridSizeOverride.x : config.environment.gridWidth;
    int height = gridSizeOverride.y > 0 ? gridSizeOverride.y : config.environment.gridHeight;

    // Ensure projection params are ready even if this runs before GridEnvironment.Start().
    IsometricUtils.Initialize(config.environment.tileSize);

    int spawnedCount = 0;
    for (int x = 0; x < width; x++)
    {
      for (int y = 0; y < height; y++)
      {
        Vector2 isoPosition = IsometricUtils.GridToIso(new Vector2(x, y));
        Vector3 spawnPosition = new Vector3(isoPosition.x, isoPosition.y, markerZ);

        GameObject marker = Instantiate(markerPrefab, spawnPosition, Quaternion.identity, parent);
        marker.name = $"GridToIsoMarker_{x}_{y}";
        spawnedMarkers.Add(marker);
        spawnedCount++;
      }
    }

    Debug.Log($"GridToIsoTester: spawned {spawnedCount} markers ({width}x{height}).");
  }

  [ContextMenu("Clear GridToIso Markers")]
  public void ClearMarkers()
  {
    for (int i = spawnedMarkers.Count - 1; i >= 0; i--)
    {
      GameObject marker = spawnedMarkers[i];
      if (marker == null)
      {
        spawnedMarkers.RemoveAt(i);
        continue;
      }

      if (Application.isPlaying)
      {
        Destroy(marker);
      }
      else
      {
        DestroyImmediate(marker);
      }

      spawnedMarkers.RemoveAt(i);
    }
  }
}
