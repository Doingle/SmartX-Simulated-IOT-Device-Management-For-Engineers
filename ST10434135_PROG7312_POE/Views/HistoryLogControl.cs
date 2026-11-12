namespace SmartX.Interface.Views;

using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using Theme = SmartX.Interface.Theme.Theme;

/// <summary>
/// queries and displays a sensor's telemetry history from the API's AVL time-range index
/// </summary>
public class HistoryLogControl : UserControl
{
    #region Fields

    private static readonly Color BodyText = Color.FromArgb(71, 85, 105);
    private static readonly Color RowAnomaly = Color.FromArgb(254, 243, 199);

    private readonly SmartXApiClient ApiClient;
    private readonly ComboBox ComboSensor;
    private readonly DateTimePicker PickerFrom;
    private readonly DateTimePicker PickerTo;
    private readonly Button ButtonQuery;
    private readonly Label LabelStats;
    private readonly ListView ListReadings;
    private bool SuppressComboSelection;
    private DateTime? LastFirstAvailableUtc;
    private DateTime? LastLastAvailableUtc;
    private string LastUnit = string.Empty;

    #endregion

    private sealed record SensorOption(string NodeId, Guid SensorId, string DisplayName)
    {
        public override string ToString()
        {
            return this.DisplayName;
        }
    }

    #region Constructors

    // initialises a new instance of HistoryLogControl configuring the sensor picker, time range pickers, presets and readings list
    public HistoryLogControl(SmartXApiClient apiClient)
    {
        this.ApiClient = apiClient;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        Label header = new Label
        {
            Text = "SENSOR HISTORY (AVL RANGE QUERY)",
            Font = Theme.BodyStrong,
            ForeColor = Theme.Background,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };
        root.Controls.Add(header, 0, 0);

        this.ComboSensor = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.Body,
            Dock = DockStyle.Fill
        };
        root.Controls.Add(this.ComboSensor, 0, 1);

        TableLayoutPanel rangeRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = new Padding(0, 2, 0, 2)
        };
        rangeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        rangeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        rangeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84F));
        rangeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.PickerFrom = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            ShowUpDown = true,
            Font = Theme.Body,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, Theme.SpacingXs, 0)
        };

        this.PickerTo = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            ShowUpDown = true,
            Font = Theme.Body,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, Theme.SpacingSm, 0)
        };

        this.ButtonQuery = new Button
        {
            Text = "Query",
            Font = Theme.BodyStrong,
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.Accent,
            FlatStyle = FlatStyle.Flat,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        this.ButtonQuery.FlatAppearance.BorderSize = 0;

        rangeRow.Controls.Add(this.PickerFrom, 0, 0);
        rangeRow.Controls.Add(this.PickerTo, 1, 0);
        rangeRow.Controls.Add(this.ButtonQuery, 2, 0);
        root.Controls.Add(rangeRow, 0, 2);

        FlowLayoutPanel presetsRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 2)
        };
        presetsRow.Controls.Add(this.CreatePresetButton("15 min", async () => await this.ApplyPresetAsync(15)));
        presetsRow.Controls.Add(this.CreatePresetButton("1 hour", async () => await this.ApplyPresetAsync(60)));
        presetsRow.Controls.Add(this.CreatePresetButton("3 hours", async () => await this.ApplyPresetAsync(180)));
        presetsRow.Controls.Add(this.CreatePresetButton("All", async () => await this.ApplyPresetAsync(null)));
        root.Controls.Add(presetsRow, 0, 3);

        this.LabelStats = new Label
        {
            Text = "Select a sensor to view its AVL-indexed history.",
            Font = Theme.Caption,
            ForeColor = BodyText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft
        };
        root.Controls.Add(this.LabelStats, 0, 4);

        this.ListReadings = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ShowItemToolTips = true
        };
        this.ListReadings.Columns.Add("Time", 120);
        this.ListReadings.Columns.Add("Value", 90);
        this.ListReadings.Columns.Add("Status", 120);
        ListViewLayout.AttachAutoFit(this.ListReadings, new int[] { 120, 90, 120 }, new double[] { 0, 0, 1 });
        root.Controls.Add(this.ListReadings, 0, 5);

        this.Controls.Add(root);

        this.ComboSensor.SelectedIndexChanged += async (s, e) =>
        {
            if (!this.SuppressComboSelection)
            {
                await this.LoadDefaultRangeForSelectedAsync();
            }
        };
        this.ButtonQuery.Click += async (s, e) => await this.QueryAsync();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method lists every sensor that has a sensor id, keeping the current selection when possible
    public void SetSensors(IEnumerable<MeshNodeDto> nodes)
    {

        Guid? currentSensorId = (this.ComboSensor.SelectedItem as SensorOption)?.SensorId;
        List<SensorOption> options = new List<SensorOption>();
        foreach (MeshNodeDto node in nodes)
        {
            if (node.SensorId.HasValue)
            {
                options.Add(new SensorOption(node.Id, node.SensorId.Value, node.DisplayName));
            }
        }
        options.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));

        this.SuppressComboSelection = true;
        try
        {
            this.ComboSensor.Items.Clear();
            int restoreIndex = -1;
            for (int i = 0; i < options.Count; i++)
            {
                this.ComboSensor.Items.Add(options[i]);
                if (currentSensorId.HasValue && options[i].SensorId == currentSensorId.Value)
                {
                    restoreIndex = i;
                }
            }

            if (restoreIndex >= 0)
            {
                this.ComboSensor.SelectedIndex = restoreIndex;
            }
            else if (this.ComboSensor.Items.Count > 0 && currentSensorId == null)
            {
                this.ComboSensor.SelectedIndex = 0;
            }
        }
        finally
        {
            this.SuppressComboSelection = false;
        }

    }

    //------------------------------
    // this method selects a sensor by its mesh node id (MAC) and queries its last hour
    // returns a task that completes when the readings are shown
    public async Task SelectByNodeIdAsync(string nodeId)
    {

        int matchIndex = -1;
        for (int i = 0; i < this.ComboSensor.Items.Count; i++)
        {
            if (this.ComboSensor.Items[i] is SensorOption opt && string.Equals(opt.NodeId, nodeId, StringComparison.OrdinalIgnoreCase))
            {
                matchIndex = i;
                break;
            }
        }

        if (matchIndex < 0)
        {
            return;
        }

        this.SuppressComboSelection = true;
        this.ComboSensor.SelectedIndex = matchIndex;
        this.SuppressComboSelection = false;

        await this.LoadDefaultRangeForSelectedAsync();

    }

    //------------------------------
    // this method runs the range query for the selected sensor and the picker times
    // returns a task that completes when the readings are shown
    public async Task QueryAsync()
    {

        if (this.ComboSensor.SelectedItem is not SensorOption selected)
        {
            return;
        }

        DateTime fromLocal = this.PickerFrom.Value;
        DateTime toLocal = this.PickerTo.Value;
        if (fromLocal >= toLocal)
        {
            this.LabelStats.Text = "The start time must be before the end time";
            this.LabelStats.ForeColor = Theme.Danger;
            return;
        }

        await this.ExecuteRangeQueryAsync(selected.SensorId, fromLocal.ToUniversalTime(), toLocal.ToUniversalTime(), false);

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method builds one secondary preset button for the time-range bar
    private Button CreatePresetButton(string text, Func<Task> onClick)
    {

        Button btn = new Button
        {
            Text = text,
            Font = Theme.Caption,
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.SurfaceRaised,
            FlatStyle = FlatStyle.Flat,
            AutoSize = true,
            Height = 26,
            Margin = new Padding(0, 0, Theme.SpacingXs, 0)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += async (s, e) => await onClick();
        return btn;

    }

    //------------------------------
    // this helper method queries the default last hour for the selected sensor and updates the pickers
    private async Task LoadDefaultRangeForSelectedAsync()
    {

        if (this.ComboSensor.SelectedItem is not SensorOption selected)
        {
            return;
        }

        await this.ExecuteRangeQueryAsync(selected.SensorId, null, null, true);

    }

    //------------------------------
    // this helper method sets the pickers from a preset window and executes the range query
    private async Task ApplyPresetAsync(int? minutes)
    {

        DateTime anchorUtc = this.LastLastAvailableUtc ?? DateTime.UtcNow;
        DateTime toLocal = anchorUtc.ToLocalTime();
        DateTime fromLocal;

        if (minutes.HasValue)
        {
            fromLocal = toLocal.AddMinutes(-minutes.Value);
        }
        else
        {
            fromLocal = this.LastFirstAvailableUtc.HasValue
                ? this.LastFirstAvailableUtc.Value.ToLocalTime()
                : toLocal.AddHours(-3);
            if (fromLocal >= toLocal)
            {
                fromLocal = toLocal.AddMinutes(-1);
            }
        }

        this.PickerFrom.Value = fromLocal;
        this.PickerTo.Value = toLocal;
        await this.QueryAsync();

    }

    //------------------------------
    // this helper method calls the API range endpoint and updates the readings list and AVL stats line
    private async Task ExecuteRangeQueryAsync(Guid sensorId, DateTime? fromUtc, DateTime? toUtc, bool syncPickers)
    {

        this.ButtonQuery.Enabled = false;
        try
        {
            HistoryDto history = await this.ApiClient.GetHistoryRangeAsync(sensorId, fromUtc, toUtc, 1000);
            this.LastFirstAvailableUtc = history.FirstAvailableUtc;
            this.LastLastAvailableUtc = history.LastAvailableUtc;
            this.LastUnit = history.Unit ?? string.Empty;

            if (syncPickers)
            {
                this.PickerFrom.Value = history.FromUtc.ToLocalTime();
                this.PickerTo.Value = history.ToUtc.ToLocalTime();
            }

            this.FillReadings(history);
            this.UpdateStats(history);
        }
        catch (Exception)
        {
            this.LabelStats.Text = "The gateway did not answer, try again";
            this.LabelStats.ForeColor = Theme.Danger;
        }
        finally
        {
            this.ButtonQuery.Enabled = true;
        }

    }

    //------------------------------
    // this helper method populates the readings list newest first with anomaly tinting
    private void FillReadings(HistoryDto history)
    {

        List<HistoryPointDto> ordered = new List<HistoryPointDto>(history.Points);
        ordered.Sort((a, b) => b.TimestampUtc.CompareTo(a.TimestampUtc));

        this.ListReadings.BeginUpdate();
        try
        {
            this.ListReadings.Items.Clear();

            for (int i = 0; i < ordered.Count; i++)
            {
                HistoryPointDto point = ordered[i];
                ListViewItem row = new ListViewItem(point.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                row.SubItems.Add(FormatValue(this.LastUnit, point.Value));
                row.SubItems.Add(point.IsAnomaly ? (point.AnomalyReason ?? "Anomaly") : "OK");
                row.UseItemStyleForSubItems = true;

                if (point.IsAnomaly)
                {
                    row.BackColor = RowAnomaly;
                    row.ToolTipText = point.AnomalyReason ?? "Anomaly";
                }
                else
                {
                    row.BackColor = SystemColors.Window;
                }

                this.ListReadings.Items.Add(row);
            }
        }
        finally
        {
            this.ListReadings.EndUpdate();
        }

    }

    //------------------------------
    // this helper method updates the AVL tree statistics caption beneath the presets
    private void UpdateStats(HistoryDto history)
    {

        this.LabelStats.ForeColor = BodyText;
        if (history.Returned == 0)
        {
            string first = history.FirstAvailableUtc.HasValue
                ? history.FirstAvailableUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : "-";
            string last = history.LastAvailableUtc.HasValue
                ? history.LastAvailableUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : "-";
            this.LabelStats.Text = $"No readings in this range. History runs from {first} to {last}.";
            return;
        }

        string fromText = history.FromUtc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
        string toText = history.ToUtc.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
        string truncatedSuffix = history.Truncated ? " Showing the newest 1000." : string.Empty;
        this.LabelStats.Text =
            $"{history.Returned} readings from {fromText} to {toText}. AVL tree visited {history.NodesVisited} of {history.TotalPoints} nodes (height {history.TreeHeight}, {history.Rotations} rotations) in {history.ElapsedMicroseconds.ToString("0.0", CultureInfo.InvariantCulture)} us.{truncatedSuffix}";

    }

    //------------------------------
    // this helper method formats a telemetry value with its unit following DisplayFormat rules
    private static string FormatValue(string unit, double value)
    {

        if (!string.IsNullOrEmpty(unit) && unit.Contains('/'))
        {
            return DisplayFormat.StateText(unit, value);
        }

        bool hasFraction = Math.Abs(value - Math.Round(value)) > 0.0001;
        string number = hasFraction
            ? value.ToString("0.0", CultureInfo.InvariantCulture)
            : value.ToString("0", CultureInfo.InvariantCulture);

        return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit}";

    }

    #endregion
}
//------------------------------EOF------------------------------\\

