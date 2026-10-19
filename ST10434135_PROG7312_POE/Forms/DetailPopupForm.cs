namespace SmartX.Interface.Forms;

using SmartX.Interface.Contracts;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Label = System.Windows.Forms.Label;

/// <summary>
/// borderless top most popup form displaying detailed telemetry reading properties with copyable text
/// </summary>
public class DetailPopupForm : Form
{
    #region Fields

    private readonly TextBox TextDisplayName;
    private readonly TextBox TextDeviceId;
    private readonly TextBox TextMacAddress;
    private readonly TextBox TextLocationPath;
    private readonly TextBox TextTimestamp;
    private readonly TextBox TextValueWithUnit;
    private readonly TextBox TextConnectionStatus;
    private readonly TextBox TextBatchId;
    private readonly TextBox TextAnomalyReason;
    private readonly Label LabelAnomalyHeader;
    private readonly System.Windows.Forms.Timer GraceTimer;

    #endregion

    #region Constructors

    // initialises a new instance of DetailPopupForm with styled selectable controls and stay open timer
    public DetailPopupForm()
    {
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.Manual;
        this.ShowInTaskbar = false;
        this.TopMost = true;
        this.Size = new Size(390, 320);
        this.BackColor = Theme.Surface;
        this.Padding = new Padding(Theme.SpacingMd);

        TableLayoutPanel table = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 10,
            Dock = DockStyle.Fill,
            AutoScroll = false
        };

        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        this.TextDisplayName = CreateSelectableTextBox(useMonospace: false);
        this.TextDisplayName.Font = Theme.BodyStrong;

        this.TextDeviceId = CreateSelectableTextBox(useMonospace: true);
        this.TextMacAddress = CreateSelectableTextBox(useMonospace: true);
        this.TextLocationPath = CreateSelectableTextBox(useMonospace: false);
        this.TextTimestamp = CreateSelectableTextBox(useMonospace: true);
        this.TextValueWithUnit = CreateSelectableTextBox(useMonospace: true);
        this.TextConnectionStatus = CreateSelectableTextBox(useMonospace: false);
        this.TextBatchId = CreateSelectableTextBox(useMonospace: true);
        this.TextAnomalyReason = CreateSelectableTextBox(useMonospace: false);
        this.TextAnomalyReason.ForeColor = Theme.Danger;

        this.LabelAnomalyHeader = CreateFieldLabel("Anomaly Reason:");

        table.Controls.Add(CreateFieldLabel("Sensor Name:"), 0, 0);
        table.Controls.Add(this.TextDisplayName, 1, 0);

        table.Controls.Add(CreateFieldLabel("Device ID:"), 0, 1);
        table.Controls.Add(this.TextDeviceId, 1, 1);

        table.Controls.Add(CreateFieldLabel("MAC Address:"), 0, 2);
        table.Controls.Add(this.TextMacAddress, 1, 2);

        table.Controls.Add(CreateFieldLabel("Location:"), 0, 3);
        table.Controls.Add(this.TextLocationPath, 1, 3);

        table.Controls.Add(CreateFieldLabel("Timestamp (UTC):"), 0, 4);
        table.Controls.Add(this.TextTimestamp, 1, 4);

        table.Controls.Add(CreateFieldLabel("Value:"), 0, 5);
        table.Controls.Add(this.TextValueWithUnit, 1, 5);

        table.Controls.Add(CreateFieldLabel("Status:"), 0, 6);
        table.Controls.Add(this.TextConnectionStatus, 1, 6);

        table.Controls.Add(CreateFieldLabel("Batch ID:"), 0, 7);
        table.Controls.Add(this.TextBatchId, 1, 7);

        table.Controls.Add(this.LabelAnomalyHeader, 0, 8);
        table.Controls.Add(this.TextAnomalyReason, 1, 8);

        Panel borderPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(2),
            BackColor = Theme.Border
        };

        Panel innerContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface
        };

        innerContainer.Controls.Add(table);
        borderPanel.Controls.Add(innerContainer);
        this.Controls.Add(borderPanel);

        this.GraceTimer = new System.Windows.Forms.Timer
        {
            Interval = 250
        };
        this.GraceTimer.Tick += this.GraceTimer_Tick;

        this.MouseEnter += this.Popup_MouseEnter;
        this.MouseLeave += this.Popup_MouseLeave;
        table.MouseEnter += this.Popup_MouseEnter;
        table.MouseLeave += this.Popup_MouseLeave;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method updates displayed telemetry details and positions the popup form near target coordinates
    public void UpdateDetails(SensorDto sensorDto, TelemetryReadingDto reading, Point screenLocation)
    {

        this.TextDisplayName.Text = sensorDto.DisplayName;
        this.TextDeviceId.Text = reading.SensorId.ToString();
        this.TextMacAddress.Text = sensorDto.MacAddress;
        this.TextLocationPath.Text = string.IsNullOrEmpty(sensorDto.LocationPath) ? "Unassigned" : sensorDto.LocationPath;
        this.TextTimestamp.Text = reading.TimestampUtc.ToString("yyyy-MM-dd HH:mm:ss.fff");

        string formattedValue = reading.ValueKind == TelemetryValueKind.Bool
            ? (reading.Value != 0.0 ? "True / Open" : "False / Closed")
            : $"{reading.Value:F2} {sensorDto.Unit}";
        this.TextValueWithUnit.Text = formattedValue;

        if (!sensorDto.HasEverReported)
        {
            this.TextConnectionStatus.Text = "Awaiting first telemetry";
            this.TextConnectionStatus.ForeColor = Theme.TextMuted;
        }
        else if (sensorDto.IsConnected)
        {
            this.TextConnectionStatus.Text = "Connected";
            this.TextConnectionStatus.ForeColor = Theme.Success;
        }
        else
        {
            this.TextConnectionStatus.Text = "Disconnected";
            this.TextConnectionStatus.ForeColor = Theme.Danger;
        }

        // this keeps the batch row readable for timeline points which do not carry a batch id
        this.TextBatchId.Text = reading.BatchId == Guid.Empty ? "-" : reading.BatchId.ToString();

        if (reading.IsAnomaly && !string.IsNullOrEmpty(reading.AnomalyReason))
        {
            this.LabelAnomalyHeader.Visible = true;
            this.TextAnomalyReason.Visible = true;
            this.TextAnomalyReason.Text = reading.AnomalyReason;
        }
        else
        {
            this.LabelAnomalyHeader.Visible = false;
            this.TextAnomalyReason.Visible = false;
            this.TextAnomalyReason.Text = string.Empty;
        }

        this.Location = screenLocation;
        this.GraceTimer.Stop();

        if (!this.Visible)
        {
            this.Show();
        }

    }

    //------------------------------
    // this method starts the stay open grace timer when mouse cursor exits plot or popup
    public void StartGraceTimer()
    {

        this.GraceTimer.Stop();
        this.GraceTimer.Start();

    }

    //------------------------------
    // this method cancels the stay open grace timer when mouse cursor enters plot or popup
    public void CancelGraceTimer()
    {

        this.GraceTimer.Stop();

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this method handles grace timer elapsed tick checking if mouse cursor is over popup before hiding
    private void GraceTimer_Tick(object? sender, EventArgs e)
    {

        this.GraceTimer.Stop();
        Point mousePos = Cursor.Position;
        if (!this.Bounds.Contains(mousePos))
        {
            this.Hide();
        }

    }

    //------------------------------
    // this method handles mouse enter event on popup controls to maintain visible state
    private void Popup_MouseEnter(object? sender, EventArgs e)
    {

        this.CancelGraceTimer();

    }

    //-----------------------------
    // this method handles mouse leave event on popup controls to trigger grace period
    private void Popup_MouseLeave(object? sender, EventArgs e)
    {

        this.StartGraceTimer();

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method creates a styled label control for field names
    private static Label CreateFieldLabel(string text)
    {

        return new Label
        {
            Text = text,
            Font = Theme.Caption,
            ForeColor = Theme.TextMuted,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

    }

    //------------------------------
    // this helper method creates a styled read-only text box for selectable text copy
    private static TextBox CreateSelectableTextBox(bool useMonospace)
    {

        return new TextBox
        {
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Surface,
            ForeColor = Theme.TextPrimary,
            Font = useMonospace ? Theme.Monospace : Theme.Body,
            Dock = DockStyle.Fill
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\