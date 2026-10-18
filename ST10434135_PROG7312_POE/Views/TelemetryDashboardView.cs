namespace SmartX.Interface.Views;

using ScottPlot;
using ScottPlot.WinForms;
using SmartX.Interface.Contracts;
using SmartX.Interface.Forms;
using SmartX.Interface.Services;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control displaying real time ScottPlot charts with 2s polling timer anomaly indicators and hover hit testing
/// </summary>
public class TelemetryDashboardView : UserControl, IActivatableView
{
    #region Fields

    private readonly SmartXApiClient ApiClient;
    private readonly DetailPopupForm DetailPopup;
    private readonly System.Windows.Forms.Timer PollingTimer;
    private readonly Panel OfflinePanel;
    private readonly Label LabelOfflineText;
    private bool IsActive;
    private bool IsPolling;

    private readonly FormsPlot PlotTemp;
    private readonly FormsPlot PlotPower;
    private readonly FormsPlot PlotSpeed;
    private readonly FormsPlot PlotFulfillment;

    private readonly Dictionary<Guid, List<TelemetryReadingDto>> CacheReadings = new();
    private readonly Dictionary<Guid, SensorDto> CacheSensors = new();

    private static readonly Guid SensorAmbientTemp3 = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid SensorMotorPower = Guid.Parse("00000000-0000-0000-0000-000000000005");
    private static readonly Guid SensorPackingSpeed = Guid.Parse("00000000-0000-0000-0000-000000000009");
    private static readonly Guid SensorFulfillmentSuccess = Guid.Parse("00000000-0000-0000-0000-00000000000B");

    #endregion

    #region Constructors

    // initialises a new instance of TelemetryDashboardView with grid plots polling timer and popup handler
    public TelemetryDashboardView(SmartXApiClient apiClient)
    {
        this.ApiClient = apiClient;
        this.DetailPopup = new DetailPopupForm();
        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.Background;

        TableLayoutPanel grid = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(Theme.SpacingSm)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        this.PlotTemp = CreateStyledFormsPlot();
        this.PlotPower = CreateStyledFormsPlot();
        this.PlotSpeed = CreateStyledFormsPlot();
        this.PlotFulfillment = CreateStyledFormsPlot();

        grid.Controls.Add(this.PlotTemp, 0, 0);
        grid.Controls.Add(this.PlotPower, 1, 0);
        grid.Controls.Add(this.PlotSpeed, 0, 1);
        grid.Controls.Add(this.PlotFulfillment, 1, 1);

        this.OfflinePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Theme.Danger,
            Visible = false
        };

        this.LabelOfflineText = new Label
        {
            Text = "Cannot reach the Smart-X API. Confirm it is running on http://localhost:5219.",
            ForeColor = Theme.TextPrimary,
            Font = Theme.BodyStrong,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        this.OfflinePanel.Controls.Add(this.LabelOfflineText);

        this.Controls.Add(grid);
        this.Controls.Add(this.OfflinePanel);

        this.AttachPlotHoverEvents(this.PlotTemp, SensorAmbientTemp3);
        this.AttachPlotHoverEvents(this.PlotPower, SensorMotorPower);
        this.AttachPlotHoverEvents(this.PlotSpeed, SensorPackingSpeed);
        this.AttachPlotHoverEvents(this.PlotFulfillment, SensorFulfillmentSuccess);

        this.PollingTimer = new System.Windows.Forms.Timer
        {
            Interval = 2000
        };
        this.PollingTimer.Tick += async (s, e) => await this.PollTelemetryDataAsync();

        this.Load += async (s, e) =>
        {
            // this if statement only starts polling when the shell has made this view active
            if (this.IsActive)
            {
                await this.PollTelemetryDataAsync();
                this.PollingTimer.Start();
            }
        };

        this.Disposed += (s, e) =>
        {
            this.PollingTimer.Stop();
            if (!this.DetailPopup.IsDisposed)
            {
                this.DetailPopup.Dispose();
            }
        };
    }

    #endregion

    #region Methods

    //------------------------------
    // this method polls history telemetry records from the API and updates plot rendering
    private async Task PollTelemetryDataAsync()
    {

        // this if statement stops overlapping polls when the api answers slower than the timer ticks
        if (this.IsPolling)
        {
            return;
        }

        this.IsPolling = true;
        try
        {
            List<SensorDto> sensors = await this.ApiClient.GetSensorsAsync();
            for (int i = 0; i < sensors.Count; i++)
            {
                this.CacheSensors[sensors[i].Id] = sensors[i];
            }

            await this.UpdateSinglePlotAsync(this.PlotTemp, SensorAmbientTemp3, "Ambient Temp - Pack Station 3", "°C");
            await this.UpdateSinglePlotAsync(this.PlotPower, SensorMotorPower, "Conveyor Motor Power - Segment B", "Watts");
            await this.UpdateSinglePlotAsync(this.PlotSpeed, SensorPackingSpeed, "Packing Speed - Pack Station 3", "items/hr");
            await this.UpdateSinglePlotAsync(this.PlotFulfillment, SensorFulfillmentSuccess, "Fulfillment Success - Dispatch Lane 1", "pass/fail");

            this.OfflinePanel.Visible = false;
        }
        catch (Exception)
        {
            this.OfflinePanel.Visible = true;
        }
        finally
        {
            this.IsPolling = false;
        }

    }

    //------------------------------
    // this method starts polling when the dashboard becomes visible in the shell
    public void OnActivated()
    {

        this.IsActive = true;

        // this if statement waits for the load event when the control has not been created yet
        if (this.IsHandleCreated)
        {
            this.PollingTimer.Start();
            _ = this.PollTelemetryDataAsync();
        }

    }

    //------------------------------
    // this method stops polling while the dashboard is hidden so it does not compete with the visible page
    public void OnDeactivated()
    {

        this.IsActive = false;
        this.PollingTimer.Stop();
        this.DetailPopup.Hide();

    }

    //------------------------------
    // this method fetches historical telemetry for a target sensor and updates its ScottPlot rendering
    private async Task UpdateSinglePlotAsync(FormsPlot plot, Guid sensorId, string title, string unit)
    {

        List<TelemetryReadingDto> history = await this.ApiClient.GetTelemetryHistoryAsync(sensorId, take: 200);
        this.CacheReadings[sensorId] = history;

        plot.Plot.Clear();

        if (history.Count == 0)
        {
            plot.Plot.Title(title, size: 14);
            plot.Refresh();
            return;
        }

        double[] xs = new double[history.Count];
        double[] ys = new double[history.Count];

        List<double> anomalyXs = new List<double>();
        List<double> anomalyYs = new List<double>();

        DateTime origin = history[0].TimestampUtc;

        for (int i = 0; i < history.Count; i++)
        {
            TelemetryReadingDto r = history[i];
            double elapsedMin = (r.TimestampUtc - origin).TotalMinutes;
            xs[i] = elapsedMin;
            ys[i] = r.Value;

            if (r.IsAnomaly)
            {
                anomalyXs.Add(elapsedMin);
                anomalyYs.Add(r.Value);
            }
        }

        var baselineSignal = plot.Plot.Add.Scatter(xs, ys);
        baselineSignal.Color = ScottPlot.Color.FromHex("#3B82F6");
        baselineSignal.LineWidth = 2;
        baselineSignal.MarkerSize = 4;

        if (anomalyXs.Count > 0)
        {
            var anomalySignal = plot.Plot.Add.Scatter(anomalyXs.ToArray(), anomalyYs.ToArray());
            anomalySignal.Color = ScottPlot.Color.FromHex("#EF4444");
            anomalySignal.LineWidth = 0;
            anomalySignal.MarkerSize = 10;
            anomalySignal.MarkerShape = MarkerShape.FilledCircle;
        }

        plot.Plot.Title(title, size: 13);
        plot.Plot.Axes.Left.Label.Text = unit;
        plot.Plot.Axes.Bottom.Label.Text = "Simulated Time (min)";

        plot.Plot.Axes.Color(ScottPlot.Color.FromHex("#94A3B8"));
        plot.Plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#1E293B");

        plot.Plot.Axes.AutoScale();
        plot.Refresh();

    }

    //------------------------------
    // this method attaches mouse movement hit testing events to a FormsPlot control
    private void AttachPlotHoverEvents(FormsPlot plot, Guid sensorId)
    {

        plot.MouseMove += (sender, e) =>
        {
            if (!this.CacheReadings.TryGetValue(sensorId, out List<TelemetryReadingDto>? history) || history == null || history.Count == 0)
            {
                return;
            }

            if (!this.CacheSensors.TryGetValue(sensorId, out SensorDto? sensorDto))
            {
                return;
            }

            Pixel mousePixel = new Pixel(e.X, e.Y);
            Coordinates mouseCoord = plot.Plot.GetCoordinates(mousePixel);

            DateTime origin = history[0].TimestampUtc;
            int closestIndex = -1;
            double minDistancePx = double.MaxValue;

            for (int i = 0; i < history.Count; i++)
            {
                TelemetryReadingDto r = history[i];
                double elapsedMin = (r.TimestampUtc - origin).TotalMinutes;
                Pixel pointPixel = plot.Plot.GetPixel(new Coordinates(elapsedMin, r.Value));

                double dx = pointPixel.X - mousePixel.X;
                double dy = pointPixel.Y - mousePixel.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                if (dist < minDistancePx)
                {
                    minDistancePx = dist;
                    closestIndex = i;
                }
            }

            if (closestIndex >= 0 && minDistancePx <= 10.0)
            {
                TelemetryReadingDto targetReading = history[closestIndex];
                Point screenPoint = plot.PointToScreen(new Point(e.X + 15, e.Y + 15));
                this.DetailPopup.UpdateDetails(sensorDto, targetReading, screenPoint);
            }
            else
            {
                this.DetailPopup.StartGraceTimer();
            }
        };

        plot.MouseLeave += (sender, e) =>
        {
            this.DetailPopup.StartGraceTimer();
        };

        plot.MouseEnter += (sender, e) =>
        {
            this.DetailPopup.CancelGraceTimer();
        };

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method creates a styled FormsPlot control with dark background configuration
    private static FormsPlot CreateStyledFormsPlot()
    {

        FormsPlot plot = new FormsPlot
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(Theme.SpacingXs)
        };
        plot.Plot.FigureBackground.Color = ScottPlot.Color.FromHex("#12161E");
        plot.Plot.DataBackground.Color = ScottPlot.Color.FromHex("#1A202C");
        return plot;

    }

    #endregion
}
//------------------------------EOF------------------------------\\