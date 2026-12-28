using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Line of the population over the seasons, with one vertical mark per year. Hovering shows the exact value.
/// </summary>
public class PopulationChart : VisualElement
{
  private const float LeftMargin = 36f;
  private const float BottomMargin = 26f;
  private const float TopMargin = 28f;
  private const float RightMargin = 12f;

  private static readonly Color lineColor = new Color(0.91f, 0.706f, 0.298f);
  private static readonly Color areaColor = new Color(0.91f, 0.706f, 0.298f, 0.16f);
  private static readonly Color gridColor = new Color(0.961f, 0.914f, 0.816f, 0.14f);

  private readonly IReadOnlyList<int> values;
  private readonly int top;
  private readonly Label hoverLabel;
  private int hovered = -1;

  private Rect Plot => new Rect(LeftMargin, TopMargin,
    contentRect.width - LeftMargin - RightMargin, contentRect.height - TopMargin - BottomMargin);

  /// <param name="values">Population at the start, then at the end of each season</param>
  public PopulationChart(IReadOnlyList<int> values)
  {
    this.values = values;
    AddToClassList("chart");

    int max = 1;
    foreach (int value in values)
      max = Mathf.Max(max, value);
    top = Mathf.CeilToInt(max / 10f) * 10;

    generateVisualContent += Draw;
    hoverLabel = AddLabel("");
    hoverLabel.AddToClassList("chart__hover");
    RegisterCallback<GeometryChangedEvent>(OnFirstLayout);
    RegisterCallback<PointerMoveEvent>(move => Hover(move.localPosition.x));
    RegisterCallback<PointerLeaveEvent>(leave => Hover(null));
  }

  private Vector2 GetPoint(int index)
  {
    Rect plot = Plot;
    float x = values.Count > 1 ? (float)index / (values.Count - 1) : 0f;
    return new Vector2(plot.x + x * plot.width, plot.yMax - (float)values[index] / top * plot.height);
  }

  private void Draw(MeshGenerationContext context)
  {
    Rect plot = Plot;
    if (plot.width <= 0f || values.Count == 0)
      return;
    Painter2D painter = context.painter2D;

    painter.lineWidth = 1f;
    painter.strokeColor = gridColor;
    for (int i = 0; i <= 2; i++)
      DrawLine(painter, new Vector2(plot.x, plot.y + i * plot.height / 2f), new Vector2(plot.xMax, plot.y + i * plot.height / 2f));

    painter.fillColor = areaColor;
    painter.BeginPath();
    painter.MoveTo(new Vector2(plot.x, plot.yMax));
    for (int i = 0; i < values.Count; i++)
      painter.LineTo(GetPoint(i));
    painter.LineTo(new Vector2(GetPoint(values.Count - 1).x, plot.yMax));
    painter.ClosePath();
    painter.Fill();

    painter.lineWidth = 3f;
    painter.lineJoin = LineJoin.Round;
    painter.strokeColor = lineColor;
    painter.BeginPath();
    painter.MoveTo(GetPoint(0));
    for (int i = 1; i < values.Count; i++)
      painter.LineTo(GetPoint(i));
    painter.Stroke();

    painter.fillColor = lineColor;
    painter.BeginPath();
    painter.Arc(GetPoint(hovered >= 0 ? hovered : values.Count - 1), 5f, 0f, 360f);
    painter.Fill();
  }

  private static void DrawLine(Painter2D painter, Vector2 from, Vector2 to)
  {
    painter.BeginPath();
    painter.MoveTo(from);
    painter.LineTo(to);
    painter.Stroke();
  }

  private void OnFirstLayout(GeometryChangedEvent layout)
  {
    UnregisterCallback<GeometryChangedEvent>(OnFirstLayout);
    Rect plot = Plot;

    for (int i = 0; i <= 2; i++)
    {
      Label scale = AddLabel((top - i * top / 2).ToString());
      scale.style.left = 0f;
      scale.style.top = plot.y + i * plot.height / 2f - 11f;
    }

    for (int index = 0; index < values.Count - 1; index += GameCalendar.SeasonsPerYear)
    {
      Label year = AddLabel($"Year {index / GameCalendar.SeasonsPerYear + 1}");
      year.style.left = GetPoint(index).x;
      year.style.top = plot.yMax + 4f;
    }
    Hover(null);
  }

  private void Hover(float? x)
  {
    hovered = -1;
    if (x.HasValue && values.Count > 1)
      hovered = Mathf.Clamp(Mathf.RoundToInt((x.Value - Plot.x) / Plot.width * (values.Count - 1)), 0, values.Count - 1);

    hoverLabel.text = hovered < 0 ? "Villagers at the end of each season" : $"{DescribeMoment(hovered)}: {values[hovered]} villagers";
    MarkDirtyRepaint();
  }

  private static string DescribeMoment(int index)
  {
    if (index == 0)
      return "First day";
    int season = index - 1;
    return $"{(Season)(season % GameCalendar.SeasonsPerYear)}, year {season / GameCalendar.SeasonsPerYear + 1}";
  }

  private Label AddLabel(string text)
  {
    var label = new Label(text) { pickingMode = PickingMode.Ignore };
    label.AddToClassList("chart__label");
    Add(label);
    return label;
  }
}
