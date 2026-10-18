namespace SmartX.Interface.Views;

using ScottPlot;
using ScottPlot.WinForms;
using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control rendering an incremental time-series chart with anomaly highlights
/// </summary>
public class TimelineChartControl : UserControl
{
    #region Fields

    private readonly FormsPlot Plot;
    private readonly Label LabelCaption;
    private readonly List<TimelinePointDto> Points = new List<TimelinePointDto>();
    private Guid? SensorId;
    private string Unit = string.Empty;
    private string DisplayName = string.Empty;

    #endregion

    #region Constructors

    // initialises a new TimelineChartControl instance
    public TimelineChartControl()
    {

        this.LabelCaption = new Label
        {
            Text = "Timeline: Select a sensor in the device list",
            Font = Theme.Caption,
            ForeColor = Color.FromArgb(71, 85, 105),
            Dock = DockStyle.Top,
            Height = 20,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.Plot = new FormsPlot
        {
            Dock = DockStyle.Fill
        };
        this.Plot.Plot.FigureBackground.Color = ScottPlot.Color.FromHex("#12161E");
        this.Plot.Plot.DataBackground.Color = ScottPlot.Color.FromHex("#1A202C");
        this.Plot.Plot.Axes.Color(ScottPlot.Color.FromHex("#94A3B8"));
        this.Plot.Plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#1E293B");

        this.Controls.Add(this.Plot);
        this.Controls.Add(this.LabelCaption);
        this.LabelCaption.BringToFront();

    }

    #endregion

    #region Methods

    //------------------------------
    // this method switches the chart to another sensor and clears the old points
    public void ShowSensor(Guid sensorId, string displayName, string unit)
    {

        // this if statement skips resetting if the same sensor is already shown
        if (this.SensorId == sensorId)
        {
            return;
        }

        this.SensorId = sensorId;
        this.DisplayName = displayName;
        this.Unit = unit;
        this.Points.Clear();

        this.LabelCaption.Text = $"Timeline: {this.DisplayName} (loading...)";
        this.Plot.Plot.Clear();
        this.Plot.Plot.Title(this.DisplayName, size: 13);
        this.Plot.Plot.Axes.Left.Label.Text = this.Unit;
        this.Plot.Refresh();

    }

    //------------------------------
    // this method downloads only points newer than the last one held and redraws the chart
    // returns a task that completes after the redraw
    public async Task RefreshAsync(SmartXApiClient apiClient)
    {

        // this if statement returns immediately when no sensor is selected
        if (!this.SensorId.HasValue)
        {
            return;
        }

        Guid currentSensorId = this.SensorId.Value;
        DateTime? after = this.Points.Count == 0 ? null : this.Points[this.Points.Count - 1].TimestampUtc;

        List<TimelinePointDto> fresh;
        try
        {
            fresh = await apiClient.GetTimelineAsync(currentSensorId, after, after == null ? 120 : 60);
        }
        // this catch ignores fetch failures so polling continues cleanly
        catch (Exception)
        {
            return;
        }

        // this if statement drops results if the operator switched to another sensor while awaiting the API
        if (this.SensorId != currentSensorId)
        {
            return;
        }

        bool wasEmpty = this.Points.Count == 0;
        if (fresh.Count > 0)
        {
            this.Points.AddRange(fresh);
            if (this.Points.Count > 240)
            {
                this.Points.RemoveRange(0, this.Points.Count - 240);
            }
        }

        // this if statement only redraws if new points arrived or this was the initial load
        if (fresh.Count > 0 || wasEmpty)
        {
            this.Redraw();
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method redraws the timeline plot from the stored points
    private void Redraw()
    {

        this.Plot.Plot.Clear();

        this.LabelCaption.Text = $"Timeline: {this.DisplayName} ({this.Points.Count} points, served from a SortedDictionary on the API)";

        if (this.Points.Count == 0)
        {
            this.Plot.Plot.Title(this.DisplayName, size: 13);
            this.Plot.Plot.Axes.Left.Label.Text = this.Unit;
            this.Plot.Refresh();
            return;
        }

        double[] xs = new double[this.Points.Count];
        double[] ys = new double[this.Points.Count];
        List<double> anomalyXs = new List<double>();
        List<double> anomalyYs = new List<double>();

        for (int i = 0; i < this.Points.Count; i++)
        {
            TimelinePointDto pt = this.Points[i];
            double x = pt.TimestampUtc.ToLocalTime().ToOADate();
            xs[i] = x;
            ys[i] = pt.Value;

            if (pt.IsAnomaly)
            {
                anomalyXs.Add(x);
                anomalyYs.Add(pt.Value);
            }
        }

        var baselineSignal = this.Plot.Plot.Add.Scatter(xs, ys);
        baselineSignal.Color = ScottPlot.Color.FromHex("#3B82F6");
        baselineSignal.LineWidth = 2;
        baselineSignal.MarkerSize = 4;

        if (anomalyXs.Count > 0)
        {
            var anomalySignal = this.Plot.Plot.Add.Scatter(anomalyXs.ToArray(), anomalyYs.ToArray());
            anomalySignal.Color = ScottPlot.Color.FromHex("#EF4444");
            anomalySignal.LineWidth = 0;
            anomalySignal.MarkerSize = 8;
            anomalySignal.MarkerShape = MarkerShape.FilledCircle;
        }

        this.Plot.Plot.Title(this.DisplayName, size: 13);
        this.Plot.Plot.Axes.Left.Label.Text = this.Unit;
        this.Plot.Plot.Axes.DateTimeTicksBottom();
        this.Plot.Plot.Axes.AutoScale();
        this.Plot.Refresh();

    }

    #endregion
}
//------------------------------EOF------------------------------\\