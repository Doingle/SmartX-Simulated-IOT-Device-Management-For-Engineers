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
/// user control rendering an incremental time-series chart with anomaly highlights
/// </summary>
public class TimelineChartControl : UserControl
{
    #region Fields

    // chart card and figure background colour matching pillar 1
    private static readonly ScottPlot.Color ChartFigure = ScottPlot.Color.FromHex("#12161E");

    // chart data area background colour matching pillar 1
    private static readonly ScottPlot.Color ChartData = ScottPlot.Color.FromHex("#1A202C");

    // chart axis text and line colour matching pillar 1
    private static readonly ScottPlot.Color ChartAxis = ScottPlot.Color.FromHex("#94A3B8");

    // chart grid line colour matching pillar 1
    private static readonly ScottPlot.Color ChartGrid = ScottPlot.Color.FromHex("#1E293B");

    private readonly TableLayoutPanel TableRoot;
    private readonly TableLayoutPanel PanelHeader;
    private readonly Label LabelTitle;
    private readonly Label LabelCaption;
    private readonly Panel PanelChartArea;
    private readonly FormsPlot Plot;
    private readonly Label LabelEmpty;
    private readonly DetailPopupForm DetailPopup;
    private readonly List<TimelinePointDto> Points = new List<TimelinePointDto>();

    private DeviceStreamDto? Device;
    private Guid? SensorId;
    private string Unit = string.Empty;
    private string DisplayName = string.Empty;
    private DateTime ChartOrigin = DateTime.UtcNow;

    #endregion

    #region Constructors

    // initialises a new TimelineChartControl instance with chart layout and hover popup
    public TimelineChartControl()
    {

        this.BackColor = Color.FromArgb(0x12, 0x16, 0x1E);
        this.Padding = new Padding(Theme.SpacingSm);

        this.TableRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        this.TableRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.TableRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        this.TableRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.PanelHeader = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        this.PanelHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.PanelHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.PanelHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.LabelTitle = new Label
        {
            Text = "Device timeline",
            Font = Theme.BodyStrong,
            ForeColor = Theme.TextPrimary,
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelCaption = new Label
        {
            Text = string.Empty,
            Font = Theme.Caption,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Right
        };

        this.PanelHeader.Controls.Add(this.LabelTitle, 0, 0);
        this.PanelHeader.Controls.Add(this.LabelCaption, 1, 0);

        this.PanelChartArea = new Panel
        {
            Dock = DockStyle.Fill
        };

        this.Plot = new FormsPlot
        {
            Dock = DockStyle.Fill,
            Visible = false
        };

        this.LabelEmpty = new Label
        {
            Text = "Select a device to see its timeline",
            Font = Theme.Body,
            ForeColor = Theme.TextMuted,
            BackColor = Color.FromArgb(0x1A, 0x20, 0x2C),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = true
        };

        this.PanelChartArea.Controls.Add(this.LabelEmpty);
        this.PanelChartArea.Controls.Add(this.Plot);

        this.TableRoot.Controls.Add(this.PanelHeader, 0, 0);
        this.TableRoot.Controls.Add(this.PanelChartArea, 0, 1);

        this.Controls.Add(this.TableRoot);

        this.DetailPopup = new DetailPopupForm();
        this.AttachPlotHoverEvents();

        this.Disposed += (s, e) =>
        {
            this.DetailPopup.Dispose();
        };

    }

    #endregion

    #region Methods

    //------------------------------
    // this method switches the chart to another sensor and clears the old points
    public void ShowSensor(DeviceStreamDto device)
    {

        // this if statement skips resetting if the same sensor is already shown
        if (this.SensorId == device.SensorId)
        {
            this.Device = device;
            return;
        }

        this.Device = device;
        this.SensorId = device.SensorId;
        this.DisplayName = device.DisplayName;
        this.Unit = device.Unit;
        this.Points.Clear();

        this.LabelTitle.Text = this.DisplayName;
        this.LabelCaption.Text = string.Empty;
        this.LabelEmpty.Text = $"No readings yet for {this.DisplayName}";
        this.LabelEmpty.Visible = true;
        this.Plot.Visible = false;

    }

    //------------------------------
    // this method updates the cached device metadata if the sensor id matches
    public void UpdateDevice(DeviceStreamDto device)
    {

        // this if statement only replaces the device when it matches the currently displayed sensor
        if (this.SensorId.HasValue && this.SensorId.Value == device.SensorId)
        {
            this.Device = device;
        }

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

        if (fresh.Count > 0)
        {
            this.Points.AddRange(fresh);
            if (this.Points.Count > 240)
            {
                this.Points.RemoveRange(0, this.Points.Count - 240);
            }
        }

        // this if statement redraws on every poll once there are points so zoom snaps back like pillar 1
        if (this.Points.Count > 0)
        {
            this.Redraw();
        }
        else
        {
            this.LabelTitle.Text = this.DisplayName;
            this.LabelCaption.Text = string.Empty;
            this.LabelEmpty.Text = $"No readings yet for {this.DisplayName}";
            this.LabelEmpty.Visible = true;
            this.Plot.Visible = false;
        }

    }

    //------------------------------
    // this method hides the detail hover popup window
    public void HidePopup()
    {

        this.DetailPopup.Hide();

    }

    #endregion

    #region Helpers

    //------------------------------
    // this method attaches mouse movement hit testing events to the FormsPlot control
    private void AttachPlotHoverEvents()
    {

        this.Plot.MouseMove += (sender, e) =>
        {
            // this if statement skips hit testing when no device or readings are available
            if (this.Device == null || this.Points.Count == 0)
            {
                return;
            }

            Pixel mousePixel = new Pixel(e.X, e.Y);
            int closestIndex = -1;
            double minDistancePx = double.MaxValue;

            for (int i = 0; i < this.Points.Count; i++)
            {
                TimelinePointDto pt = this.Points[i];
                double elapsedMin = (pt.TimestampUtc - this.ChartOrigin).TotalMinutes;
                Pixel pointPixel = this.Plot.Plot.GetPixel(new Coordinates(elapsedMin, pt.Value));

                double dx = pointPixel.X - mousePixel.X;
                double dy = pointPixel.Y - mousePixel.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                if (dist < minDistancePx)
                {
                    minDistancePx = dist;
                    closestIndex = i;
                }
            }

            // this if statement checks if the cursor is within 10 pixels of the closest point
            if (closestIndex >= 0 && minDistancePx <= 10.0)
            {
                TimelinePointDto point = this.Points[closestIndex];

                // this mapping reuses the part 1 popup so a reading looks the same on both pillars
                SensorDto sensor = new SensorDto
                {
                    Id = this.Device.SensorId,
                    MacAddress = this.Device.MacAddress,
                    DisplayName = this.Device.DisplayName,
                    Category = this.Device.Category,
                    ValueKind = this.Device.ValueKind,
                    Unit = this.Device.Unit,
                    LocationNodeId = this.Device.LocationNodeId,
                    LocationPath = this.Device.LocationPath,
                    LastSeenUtc = this.Device.LastSeenUtc,
                    IsConnected = this.Device.IsConnected,
                    HasEverReported = this.Device.LastSeenUtc.HasValue
                };
                TelemetryReadingDto reading = new TelemetryReadingDto
                {
                    SensorId = this.Device.SensorId,
                    TimestampUtc = point.TimestampUtc,
                    Value = point.Value,
                    ValueKind = this.Device.ValueKind,
                    IsAnomaly = point.IsAnomaly,
                    AnomalyReason = point.AnomalyReason
                };

                Point screenPoint = this.Plot.PointToScreen(new Point(e.X + 15, e.Y + 15));
                this.DetailPopup.UpdateDetails(sensor, reading, screenPoint);
            }
            else
            {
                this.DetailPopup.StartGraceTimer();
            }
        };

        this.Plot.MouseLeave += (sender, e) =>
        {
            this.DetailPopup.StartGraceTimer();
        };

        this.Plot.MouseEnter += (sender, e) =>
        {
            this.DetailPopup.CancelGraceTimer();
        };

    }

    //------------------------------
    // this helper method redraws the timeline plot from the stored points
    private void Redraw()
    {

        // this if statement leaves the chart alone while the operator is dragging or zooming with a mouse button held
        if (Control.MouseButtons != MouseButtons.None && this.Plot.ClientRectangle.Contains(this.Plot.PointToClient(Control.MousePosition)))
        {
            return;
        }

        // this if statement shows the empty placeholder when no points are held
        if (this.Points.Count == 0)
        {
            this.LabelTitle.Text = string.IsNullOrEmpty(this.DisplayName) ? "Device timeline" : this.DisplayName;
            this.LabelCaption.Text = string.Empty;
            this.LabelEmpty.Text = string.IsNullOrEmpty(this.DisplayName) ? "Select a device to see its timeline" : $"No readings yet for {this.DisplayName}";
            this.LabelEmpty.Visible = true;
            this.Plot.Visible = false;
            return;
        }

        this.LabelTitle.Text = this.DisplayName;
        this.LabelCaption.Text = $"{this.Points.Count} points";
        this.LabelEmpty.Visible = false;
        this.Plot.Visible = true;

        this.Plot.Plot.Clear();

        this.ChartOrigin = this.Points[0].TimestampUtc;
        double[] xs = new double[this.Points.Count];
        double[] ys = new double[this.Points.Count];
        List<double> anomalyXs = new List<double>();
        List<double> anomalyYs = new List<double>();

        for (int i = 0; i < this.Points.Count; i++)
        {
            TimelinePointDto pt = this.Points[i];
            double x = (pt.TimestampUtc - this.ChartOrigin).TotalMinutes;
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
            anomalySignal.MarkerSize = 9;
            anomalySignal.MarkerShape = MarkerShape.FilledCircle;
        }

        // this tick generator prints the simulated clock time instead of minutes so the operator can match the feed
        ScottPlot.TickGenerators.NumericAutomatic ticks = new ScottPlot.TickGenerators.NumericAutomatic();
        DateTime labelOrigin = this.ChartOrigin.ToLocalTime();
        ticks.LabelFormatter = minutes => labelOrigin.AddMinutes(minutes).ToString("HH:mm");
        this.Plot.Plot.Axes.Bottom.TickGenerator = ticks;

        this.Plot.Plot.FigureBackground.Color = ChartFigure;
        this.Plot.Plot.DataBackground.Color = ChartData;
        this.Plot.Plot.Axes.Color(ChartAxis);
        this.Plot.Plot.Grid.MajorLineColor = ChartGrid;
        this.Plot.Plot.Axes.Left.Label.Text = this.Unit;
        this.Plot.Plot.Axes.Left.Label.FontSize = 12;
        this.Plot.Plot.Axes.Bottom.Label.Text = string.Empty;
        this.Plot.Plot.Axes.Bottom.TickLabelStyle.FontSize = 11;
        this.Plot.Plot.Axes.Left.TickLabelStyle.FontSize = 11;

        this.Plot.Plot.Axes.AutoScale();
        this.Plot.Refresh();

    }

    #endregion
}
//------------------------------EOF------------------------------\\