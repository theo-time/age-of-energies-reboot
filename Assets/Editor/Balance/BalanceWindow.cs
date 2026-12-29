using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Window > Game Balance: what the settings mean together, then what they give when villagers live with them.
/// Runs plays the standard maps with the present settings and compares two reports side by side.
/// Sensitivity moves one setting at a time and shows what follows.
/// </summary>
public class BalanceWindow : EditorWindow
{
  // A difference is only shown as such when it is larger than what the choice of the map does
  private static readonly Color Different = new Color(0.95f, 0.6f, 0.2f);

  private static readonly Color Broken = new Color(1f, 0.45f, 0.4f);
  private static readonly string[] pages = { "Coherence", "Runs", "Sensitivity" };

  private int page;
  private string newName = "latest";
  private int years = 10;
  private string leftName = "reference-10-years", rightName = "new-values-10-years";
  // Unity would replace a missing report by an empty one
  [NonSerialized] private BalanceReport left, right;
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
    EditorGUIUtility.labelWidth = 400;
    scroll = EditorGUILayout.BeginScrollView(scroll);
    page = GUILayout.Toolbar(page, pages);
    EditorGUILayout.Space();
    if (page == 0)
    {
      DrawSheet();
    }
    else if (page == 2)
    {
      DrawSensitivity();
    }
    else
    {
      DrawRuns();
      EditorGUILayout.Space();
      DrawComparison();
    }
    EditorGUILayout.EndScrollView();
  }

  private static void DrawSheet()
  {
    var sheet = new BalanceSheet(BalanceRunner.LoadConfig());
    EditorGUILayout.LabelField("Rules", EditorStyles.boldLabel);
    foreach (BalanceSheet.Rule rule in sheet.Rules)
    {
      Color color = GUI.color;
      if (!rule.IsKept)
        GUI.color = Broken;
      EditorGUILayout.LabelField((rule.IsKept ? "OK   " : "NO   ") + rule.Name, rule.Detail);
      GUI.color = color;
    }
    DrawLines("Durations", sheet.Durations);
    DrawLines("Waking time of a year", sheet.Budget);
  }

  private static void DrawLines(string title, List<BalanceSheet.Line> lines)
  {
    EditorGUILayout.Space();
    EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
    foreach (BalanceSheet.Line line in lines)
      EditorGUILayout.LabelField(line.Name, line.Value);
  }

  private void DrawRuns()
  {
    EditorGUILayout.LabelField("Play the standard maps", EditorStyles.boldLabel);
    newName = EditorGUILayout.TextField("Save as", newName);
    years = EditorGUILayout.IntSlider("Years", years, 1, 10);
    DrawPlayButton("Play and save", () => new BalancePlan { name = newName, years = years, maps = BalancePlan.StandardMaps() });
  }

  private void DrawPlayButton(string text, Func<BalancePlan> getPlan)
  {
    if (BalanceRunner.IsRunning)
      EditorGUILayout.HelpBox($"Playing {BalanceRunner.Progress}", MessageType.Info);
    // A game going on would be lost
    using (new EditorGUI.DisabledScope(BalanceRunner.IsRunning || EditorApplication.isPlaying || string.IsNullOrWhiteSpace(newName)))
    {
      if (GUILayout.Button(text))
        Play(getPlan());
    }
    if (EditorApplication.isPlaying && !BalanceRunner.IsRunning)
      EditorGUILayout.HelpBox("Leave Play Mode first: the runs replace the current game.", MessageType.None);
  }

  private async void Play(BalancePlan plan)
  {
    try
    {
      await BalanceRunner.Run(plan);
      if (plan.changes.Count == 0)
        rightName = plan.name;
      sensitivity = null;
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

  private const string SensitivityName = "sensitivity";
  [NonSerialized] private BalanceReport sensitivity;
  private static readonly string[] watched =
  {
    "Villagers at the end", "Villagers at most", "Births", "Deaths: Starvation", "Deaths: Cold", "Collapses", "Hunger, average",
    "Homeless, % of time", "Walking, % of time", "Time: Rest, %", "Forest left, %"
  };

  private void DrawSensitivity()
  {
    EditorGUILayout.HelpBox("Each main setting is moved by 20% down, then up, alone. Two settings moved together can do something else.", MessageType.None);
    years = EditorGUILayout.IntSlider("Years", years, 1, 10);
    DrawPlayButton($"Play {BalancePlan.Sensitivity(SensitivityName, years).RunCount} games of {years} years", () => BalancePlan.Sensitivity(SensitivityName, years));
    sensitivity ??= BalanceRunner.Load(SensitivityName);
    if (sensitivity == null)
      return;

    DrawSensitivityRow("Average of the maps", name => name, new GUIStyle(EditorStyles.wordWrappedMiniLabel) { margin = EditorStyles.label.margin, padding = EditorStyles.label.padding });
    DrawSensitivityRow("No change", name => GetAverage(name, "").ToString("0.#"), EditorStyles.boldLabel);
    foreach (string change in sensitivity.results.Select(result => result.change.ToString()).Distinct().Where(change => change != ""))
      DrawSensitivityRow(change, name => (GetAverage(name, change) - GetAverage(name, "")).ToString("+0.#;-0.#;0"), EditorStyles.label);
  }

  private float GetAverage(string valueName, string change)
  {
    sensitivity.Summarize(valueName, change, out float average, out _, out _);
    return average;
  }

  private static void DrawSensitivityRow(string title, Func<string, string> getText, GUIStyle style)
  {
    using (new EditorGUILayout.HorizontalScope())
    {
      EditorGUILayout.LabelField(title, GUILayout.Width(250));
      foreach (string name in watched)
        EditorGUILayout.LabelField(getText(name), style, GUILayout.Width(75));
    }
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
