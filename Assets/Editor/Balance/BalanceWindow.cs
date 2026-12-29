using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Window > Game Balance: plays the standard maps with the present settings and compares two reports side by side.
/// </summary>
public class BalanceWindow : EditorWindow
{
  // A difference is only shown as such when it is larger than what the choice of the map does
  private static readonly Color Different = new Color(0.95f, 0.6f, 0.2f);

  private string newName = "latest";
  private int years = 3;
  private string leftName = "reference", rightName = "latest";
  private BalanceReport left, right;
  private Vector2 scroll;

  [MenuItem("Window/Game Balance")]
  private static void Open() => GetWindow<BalanceWindow>("Game Balance");

  void OnEnable() => LoadReports();

  void OnInspectorUpdate()
  {
    if (BalanceRunner.IsRunning)
      Repaint();
  }

  void OnGUI()
  {
    scroll = EditorGUILayout.BeginScrollView(scroll);
    DrawRuns();
    EditorGUILayout.Space();
    DrawComparison();
    EditorGUILayout.EndScrollView();
  }

  private void DrawRuns()
  {
    EditorGUILayout.LabelField("Play the standard maps", EditorStyles.boldLabel);
    newName = EditorGUILayout.TextField("Save as", newName);
    years = EditorGUILayout.IntSlider("Years", years, 1, 10);
    if (BalanceRunner.IsRunning)
      EditorGUILayout.HelpBox($"Playing {BalanceRunner.Progress}", MessageType.Info);
    // A game going on would be lost
    using (new EditorGUI.DisabledScope(BalanceRunner.IsRunning || EditorApplication.isPlaying || string.IsNullOrWhiteSpace(newName)))
    {
      if (GUILayout.Button("Play and save"))
        Play(new BalancePlan { name = newName, years = years, maps = BalancePlan.StandardMaps() });
    }
    if (EditorApplication.isPlaying && !BalanceRunner.IsRunning)
      EditorGUILayout.HelpBox("Leave Play Mode first: the runs replace the current game.", MessageType.None);
  }

  private async void Play(BalancePlan plan)
  {
    try
    {
      await BalanceRunner.Run(plan);
      rightName = plan.name;
      LoadReports();
    }
    catch (OperationCanceledException cancelled)
    {
      Debug.LogWarning(cancelled.Message);
    }
    catch (Exception exception)
    {
      Debug.LogException(exception);
    }
  }

  private void DrawComparison()
  {
    EditorGUILayout.LabelField("Compare", EditorStyles.boldLabel);
    EditorGUI.BeginChangeCheck();
    leftName = ReportPopup("Before", leftName);
    rightName = ReportPopup("After", rightName);
    if (EditorGUI.EndChangeCheck())
      LoadReports();
    if (left == null || right == null)
    {
      EditorGUILayout.HelpBox("Choose two saved reports.", MessageType.None);
      return;
    }
    if (left.years != right.years)
      EditorGUILayout.HelpBox($"These reports do not cover the same time: {left.years} and {right.years} years.", MessageType.Warning);

    DrawRow("Average of all maps", left.name, right.name, "Change", EditorStyles.boldLabel);
    foreach (string value in left.GetValueNames().Union(right.GetValueNames()))
    {
      left.Summarize(value, "", out float before, out float lowBefore, out float highBefore);
      right.Summarize(value, "", out float after, out float lowAfter, out float highAfter);
      Color color = GUI.color;
      if (lowAfter > highBefore || highAfter < lowBefore)
        GUI.color = Different;
      DrawRow(value, Describe(before, lowBefore, highBefore), Describe(after, lowAfter, highAfter), DescribeChange(before, after), EditorStyles.label);
      GUI.color = color;
    }
    EditorGUILayout.HelpBox("Lowest and highest map in brackets. In orange: the two ranges do not even touch.", MessageType.None);
  }

  private static string Describe(float average, float lowest, float highest) => $"{average:0.#} ({lowest:0.#} to {highest:0.#})";

  private static string DescribeChange(float before, float after)
  {
    return Mathf.Approximately(before, 0f) ? "" : $"{(after / before - 1f) * 100f:+0;-0;0}%";
  }

  private static void DrawRow(string name, string before, string after, string change, GUIStyle style)
  {
    using (new EditorGUILayout.HorizontalScope())
    {
      EditorGUILayout.LabelField(name, style, GUILayout.MinWidth(220));
      EditorGUILayout.LabelField(before, style, GUILayout.Width(170));
      EditorGUILayout.LabelField(after, style, GUILayout.Width(170));
      EditorGUILayout.LabelField(change, style, GUILayout.Width(60));
    }
  }

  private static string ReportPopup(string label, string current)
  {
    string[] reports = BalanceRunner.ListReports();
    int chosen = EditorGUILayout.Popup(label, Array.IndexOf(reports, current), reports);
    return chosen >= 0 ? reports[chosen] : current;
  }

  private void LoadReports()
  {
    left = BalanceRunner.Load(leftName);
    right = BalanceRunner.Load(rightName);
  }
}
