using UnityEngine;
using System;

public class TimeManager : MonoBehaviour
{

  public static TimeManager Instance { get; private set; }

  [Header("Temps de simulation")]
  public int framesPerDay = 300;
  public float timeScale = 1f;

  public int frameCount = 0;

  public float framesPerSecond
  {
    get { return framesPerDay * timeScale; }
  }

  void Awake()
  {
    if (Instance != null) Destroy(gameObject);
    else Instance = this;
  }

  void Update()
  {
    frameCount++;

  }

  void OnGUI()
  {
    GUIStyle style = new GUIStyle();
    style.fontSize = 24;
    style.normal.textColor = Color.white;

    Rect boxRect = new Rect(10, 10, 350, 70);
    GUI.Box(boxRect, GUIContent.none); // background

    GUILayout.BeginArea(boxRect);
    GUILayout.Label($"Frame Count: {frameCount}", style);
    GUILayout.Label($"FPS: {framesPerSecond:F2}", style);
    GUILayout.Label($"Population: {Population.Instance.GetAgents().Count}", style);
    GUILayout.EndArea();
  }

}
