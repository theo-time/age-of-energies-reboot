using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Lines over the years, all on the same scale. The legend gives the latest values, or those under the mouse.
/// </summary>
public class LineChart : VisualElement
{
  public class Series
  {
    public string Name;
    public Color Color;
    public IReadOnlyList<float> Values;
    public string Unit = "";
  }

  // Told apart by everyone, colour blind or not, on the panel background. Don't add one without checking.
  public static readonly Color Amber = new Color32(201, 133, 0, 255);
  public static readonly Color Blue = new Color32(57, 135, 229, 255);
  public static readonly Color Green = new Color32(25, 158, 112, 255);

  private const float LeftMargin = 48f;
  private const float RightMargin = 8f;
  private const float BottomMargin = 26f;
  private const float TopMargin = 12f;
  private const float MinYearSpacing = 32f;

  private static readonly Color gridColor = new Color(0.961f, 0.914f, 0.816f, 0.14f);
  private static readonly Color cursorColor = new Color(0.961f, 0.914f, 0.816f, 0.5f);

  private readonly int pointsPerYear;
  private readonly Func<int, string> describeMoment;

  private readonly Label moment;
  private readonly VisualElement legend;
  private readonly VisualElement plotArea;
  private readonly List<Label> legendValues = new List<Label>();
  private readonly List<Label> scaleLabels = new List<Label>();
  private readonly List<Label> yearLabels = new List<Label>();

  private IReadOnlyList<Series> series = new Series[0];
  private string caption = "";
  private float fixedTop;
  private float top = 1f;
  private float? mouseX;

  private int Count => series.Count > 0 ? series[0].Values.Count : 0;

  private Rect Plot => new Rect(LeftMargin, TopMargin,
    plotArea.contentRect.width - LeftMargin - RightMargin, plotArea.contentRect.height - TopMargin - BottomMargin);

  /// <param name="pointsPerYear">Values in one year, for the marks of the time axis</param>
  /// <param name="describeMoment">Name of the moment of a value, from its index</param>
  public LineChart(int pointsPerYear, Func<int, string> describeMoment)
  {
    this.pointsPerYear = pointsPerYear;
    this.describeMoment = describeMoment;
    AddToClassList("chart");

    moment = new Label();
    moment.AddToClassList("caption");
    Add(moment);
    legend = new VisualElement();
    legend.AddToClassList("chart__legend");
    Add(legend);
    plotArea = new VisualElement();
    plotArea.AddToClassList("chart__plot");
    Add(plotArea);

    for (int i = 0; i <= 2; i++)
      scaleLabels.Add(AddAxisLabel("chart__scale"));

    plotArea.generateVisualContent += Draw;
    plotArea.RegisterCallback<GeometryChangedEvent>(layout => Refresh());
    plotArea.RegisterCallback<PointerMoveEvent>(move => { mouseX = move.localPosition.x; Refresh(); });
    plotArea.RegisterCallback<PointerLeaveEvent>(leave => { mouseX = null; Refresh(); });
  }

  /// <summary>Shows other lines.</summary>
  /// <param name="fixedTop">Top of the scale, or 0 to follow the values</param>
  public void Show(string caption, IReadOnlyList<Series> series, float fixedTop = 0f)
  {
    this.caption = caption;
    this.series = series;
    this.fixedTop = fixedTop;

    legend.Clear();
    legendValues.Clear();
    foreach (Series line in series)
    {
      var entry = new VisualElement();
      entry.AddToClassList("chart__entry");
      var key = new VisualElement();
      key.AddToClassList("chart__key");
      key.style.backgroundColor = line.Color;
      entry.Add(key);
      var value = new Label();
      value.AddToClassList("chart__value");
      entry.Add(value);
      legendValues.Add(value);
      legend.Add(entry);
    }
    Refresh();
  }

  /// <summary>To call when the values have changed.</summary>
  public void Refresh()
  {
    Rect plot = Plot;
    if (Count == 0 || !(plot.width > 0f))
      return;

    top = fixedTop > 0f ? fixedTop : GetRoundTop(series.Max(line => line.Values.Max()));
    for (int i = 0; i <= 2; i++)
    {
      scaleLabels[i].text = FormatScale(top - i * top / 2f);
      scaleLabels[i].style.top = plot.y + i * plot.height / 2f - 11f;
    }
    PlaceYearLabels(plot);

    int hovered = GetHovered();
    moment.text = hovered < 0 ? caption : describeMoment(hovered);
    for (int i = 0; i < series.Count; i++)
    {
      Series line = series[i];
      legendValues[i].text = $"{line.Name}  {Mathf.RoundToInt(line.Values[hovered < 0 ? Count - 1 : hovered])}{line.Unit}";
    }
    plotArea.MarkDirtyRepaint();
  }

  /// <summary>The first of 10, 20, 50, 100, 200... that is not below the value.</summary>
  public static float GetRoundTop(float value)
  {
    float step = 10f;
    while (true)
    {
      if (value <= step) return step;
      if (value <= step * 2f) return step * 2f;
      if (value <= step * 5f) return step * 5f;
      step *= 10f;
    }
  }

  private static string FormatScale(float value) => value >= 1000f ? $"{value / 1000f:0.#}k" : $"{value:0}";

  private void PlaceYearLabels(Rect plot)
  {
    foreach (Label label in yearLabels)
      label.style.display = DisplayStyle.None;

    int years = (Count - 1) / pointsPerYear + 1;
    float yearWidth = plot.width * pointsPerYear / Mathf.Max(1, Count - 1);
    int step = Mathf.Max(1, Mathf.CeilToInt(MinYearSpacing / yearWidth));
    int used = 0;
    for (int year = 0; year < years; year += step)
    {
      float x = GetPoint(year * pointsPerYear, 0f).x;
      // The first one is written in full, so the others need room after it
      if ((year > 0 && x < plot.x + 60f) || x > plot.xMax - 12f)
        continue;
      if (used == yearLabels.Count)
        yearLabels.Add(AddAxisLabel("chart__year"));
      Label label = yearLabels[used++];
      label.text = year == 0 ? "Year 1" : (year + 1).ToString();
      label.style.left = x;
      label.style.top = plot.yMax + 4f;
      label.style.display = DisplayStyle.Flex;
    }
  }

  private int GetHovered()
  {
    if (!mouseX.HasValue)
      return -1;
    Rect plot = Plot;
    return Mathf.Clamp(Mathf.RoundToInt((mouseX.Value - plot.x) / plot.width * (Count - 1)), 0, Count - 1);
  }

  private Vector2 GetPoint(int index, float value)
  {
    Rect plot = Plot;
    float x = Count > 1 ? (float)index / (Count - 1) : 0f;
    return new Vector2(plot.x + x * plot.width, plot.yMax - Mathf.Clamp01(value / top) * plot.height);
  }

  private void Draw(MeshGenerationContext context)
  {
    Rect plot = Plot;
    if (!(plot.width > 0f) || Count == 0)
      return;
    Painter2D painter = context.painter2D;

    painter.lineWidth = 1f;
    painter.strokeColor = gridColor;
    for (int i = 0; i <= 2; i++)
      DrawLine(painter, new Vector2(plot.x, plot.y + i * plot.height / 2f), new Vector2(plot.xMax, plot.y + i * plot.height / 2f));

    int hovered = GetHovered();
    if (hovered >= 0)
    {
      painter.strokeColor = cursorColor;
      float x = GetPoint(hovered, 0f).x;
      DrawLine(painter, new Vector2(x, plot.y), new Vector2(x, plot.yMax));
    }

    // No more than one point per pixel, however long the game
    int stride = Mathf.Max(1, Mathf.CeilToInt(Count / plot.width));
    painter.lineJoin = LineJoin.Round;
    foreach (Series line in series)
    {
      painter.lineWidth = 2.5f;
      painter.strokeColor = line.Color;
      painter.BeginPath();
      painter.MoveTo(GetPoint(0, line.Values[0]));
      for (int i = stride; i < Count - 1; i += stride)
        painter.LineTo(GetPoint(i, line.Values[i]));
      painter.LineTo(GetPoint(Count - 1, line.Values[Count - 1]));
      painter.Stroke();

      int marked = hovered >= 0 ? hovered : Count - 1;
      painter.fillColor = line.Color;
      painter.BeginPath();
      painter.Arc(GetPoint(marked, line.Values[marked]), 4.5f, 0f, 360f);
      painter.Fill();
    }
  }

  private static void DrawLine(Painter2D painter, Vector2 from, Vector2 to)
  {
    painter.BeginPath();
    painter.MoveTo(from);
    painter.LineTo(to);
    painter.Stroke();
  }

  private Label AddAxisLabel(string styleClass)
  {
    var label = new Label { pickingMode = PickingMode.Ignore };
    label.AddToClassList("chart__label");
    label.AddToClassList(styleClass);
    plotArea.Add(label);
    return label;
  }
}
