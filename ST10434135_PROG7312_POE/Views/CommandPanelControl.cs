namespace SmartX.Interface.Views;

using System.Text;
using SmartX.Interface.Contracts;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Font = System.Drawing.Font;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control managing manual override commands, emergency presets, and the undo stack
/// </summary>
public class CommandPanelControl : UserControl
{
    #region Fields

    private readonly TableLayoutPanel TableLayout;
    private readonly Label LabelTitle;
    private readonly Label LabelDevice;
    private readonly Label LabelState;
    private readonly FlowLayoutPanel FlowActuatorButtons;
    private readonly FlowLayoutPanel FlowActionButtons;
    private readonly Button ButtonStateOn;
    private readonly Button ButtonStateOff;
    private readonly Button ButtonAutomatic;
    private readonly Button ButtonEmergencyStop;
    private readonly Button ButtonUndo;
    private readonly Label LabelStatus;
    private readonly ListView ListHistory;
    private readonly ToolTip UndoToolTip = new ToolTip();

    private DeviceStreamDto? Device;
    private bool IsBusy;
    private bool HasCommandsOnStack;
    private string LastHistorySignature = string.Empty;

    #endregion

    #region Events

    public event EventHandler<CommandRequestDto>? CommandRequested;
    public event EventHandler? UndoRequested;

    #endregion

    #region Constructors

    // initialises a new CommandPanelControl instance
    public CommandPanelControl()
    {

        this.TableLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7
        };
        this.TableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.LabelTitle = new Label
        {
            Text = "Override Commands",
            Font = Theme.Heading3,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelDevice = new Label
        {
            Text = "Select an actuator in the device list",
            Font = Theme.BodyStrong,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelState = new Label
        {
            Text = string.Empty,
            Font = Theme.Caption,
            ForeColor = Color.FromArgb(71, 85, 105),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.FlowActuatorButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };

        this.ButtonStateOn = new Button
        {
            Text = "Set on",
            Font = Theme.Body,
            Height = 28,
            Width = 110,
            Enabled = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(226, 232, 240),
            ForeColor = Color.FromArgb(15, 23, 42),
            Cursor = Cursors.Hand
        };
        this.ButtonStateOn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        this.ButtonStateOn.Click += (s, e) => this.RequestState(1);

        this.ButtonStateOff = new Button
        {
            Text = "Set off",
            Font = Theme.Body,
            Height = 28,
            Width = 110,
            Enabled = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(226, 232, 240),
            ForeColor = Color.FromArgb(15, 23, 42),
            Cursor = Cursors.Hand
        };
        this.ButtonStateOff.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        this.ButtonStateOff.Click += (s, e) => this.RequestState(0);

        this.ButtonAutomatic = new Button
        {
            Text = "Set automatic",
            Font = Theme.Body,
            Height = 28,
            Width = 120,
            Enabled = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(226, 232, 240),
            ForeColor = Color.FromArgb(15, 23, 42),
            Cursor = Cursors.Hand
        };
        this.ButtonAutomatic.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        this.ButtonAutomatic.Click += (s, e) => this.RequestState(null);

        this.FlowActuatorButtons.Controls.Add(this.ButtonStateOn);
        this.FlowActuatorButtons.Controls.Add(this.ButtonStateOff);
        this.FlowActuatorButtons.Controls.Add(this.ButtonAutomatic);

        this.FlowActionButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };

        this.ButtonEmergencyStop = new Button
        {
            Text = "Emergency stop Segment B",
            Font = Theme.BodyStrong,
            Height = 28,
            Width = 200,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Danger,
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        this.ButtonEmergencyStop.FlatAppearance.BorderSize = 0;
        this.ButtonEmergencyStop.Click += this.ButtonEmergencyStop_Click;

        this.ButtonUndo = new Button
        {
            Text = "Undo last command",
            Font = Theme.Body,
            Height = 28,
            Width = 160,
            Enabled = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(226, 232, 240),
            ForeColor = Color.FromArgb(15, 23, 42),
            Cursor = Cursors.Hand
        };
        this.ButtonUndo.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        this.ButtonUndo.Click += this.ButtonUndo_Click;

        this.FlowActionButtons.Controls.Add(this.ButtonEmergencyStop);
        this.FlowActionButtons.Controls.Add(this.ButtonUndo);

        this.LabelStatus = new Label
        {
            Text = string.Empty,
            Font = Theme.Caption,
            ForeColor = Theme.Success,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.ListHistory = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            MultiSelect = false
        };
        this.ListHistory.Columns.Add("Command", 260);
        this.ListHistory.Columns.Add("Issued", 80);
        this.ListHistory.Columns.Add("State", 90);

        this.TableLayout.Controls.Add(this.LabelTitle, 0, 0);
        this.TableLayout.Controls.Add(this.LabelDevice, 0, 1);
        this.TableLayout.Controls.Add(this.LabelState, 0, 2);
        this.TableLayout.Controls.Add(this.FlowActuatorButtons, 0, 3);
        this.TableLayout.Controls.Add(this.FlowActionButtons, 0, 4);
        this.TableLayout.Controls.Add(this.LabelStatus, 0, 5);
        this.TableLayout.Controls.Add(this.ListHistory, 0, 6);

        this.Controls.Add(this.TableLayout);

    }

    #endregion

    #region Methods

    //------------------------------
    // this method shows the selected device and enables the buttons that apply to it
    public void SetDevice(DeviceStreamDto? device)
    {

        this.Device = device;

        if (device == null)
        {
            this.LabelDevice.Text = "Select an actuator in the device list";
            this.LabelState.Text = string.Empty;
            this.ButtonStateOn.Enabled = false;
            this.ButtonStateOff.Enabled = false;
            this.ButtonAutomatic.Enabled = false;
            return;
        }

        if (!device.IsActuator)
        {
            this.LabelDevice.Text = $"{device.DisplayName} ({device.MacAddress})";
            this.LabelState.Text = "Selected device is a sensor, not an actuator (cannot accept override commands)";
            this.ButtonStateOn.Enabled = false;
            this.ButtonStateOff.Enabled = false;
            this.ButtonAutomatic.Enabled = false;
            return;
        }

        this.LabelDevice.Text = $"{device.DisplayName} ({device.MacAddress})";
        string reporting = DisplayFormat.Reading(device.ValueKind, device.Unit, device.LastValue);
        string overrideStr = DisplayFormat.StateText(device.Unit, device.OverrideState);
        this.LabelState.Text = $"Reporting {reporting}  |  override {overrideStr}";

        this.ButtonStateOn.Text = "Set " + DisplayFormat.StateText(device.Unit, 1);
        this.ButtonStateOff.Text = "Set " + DisplayFormat.StateText(device.Unit, 0);

        this.ButtonStateOn.Enabled = !this.IsBusy;
        this.ButtonStateOff.Enabled = !this.IsBusy;
        this.ButtonAutomatic.Enabled = !this.IsBusy;

    }

    //------------------------------
    // this method lists the undo stack with the next command to undo first and recently undone commands greyed out
    public void RenderHistory(CommandHistoryDto history)
    {

        StringBuilder sb = new StringBuilder();
        sb.Append(history.StackDepth).Append(':');
        for (int i = 0; i < history.UndoStack.Count; i++)
        {
            CommandDto cmd = history.UndoStack[i];
            sb.Append(cmd.Id).Append('|').Append(cmd.Label).Append('|').Append(cmd.IssuedUtc.Ticks).Append(';');
        }

        sb.Append("---");
        for (int i = 0; i < history.RecentlyUndone.Count; i++)
        {
            CommandDto cmd = history.RecentlyUndone[i];
            sb.Append(cmd.Id).Append('|').Append(cmd.Label).Append('|').Append(cmd.UndoneUtc?.Ticks).Append(';');
        }

        string signature = sb.ToString();

        // this if statement avoids needless rebuilds of history rows when unchanged
        if (string.Equals(signature, this.LastHistorySignature, StringComparison.Ordinal))
        {
            return;
        }

        this.LastHistorySignature = signature;
        this.HasCommandsOnStack = history.StackDepth > 0;

        if (!this.IsBusy)
        {
            this.ButtonUndo.Enabled = this.HasCommandsOnStack;
        }

        if (this.HasCommandsOnStack && history.UndoStack.Count > 0)
        {
            this.UndoToolTip.SetToolTip(this.ButtonUndo, history.UndoStack[0].Label);
        }
        else
        {
            this.UndoToolTip.SetToolTip(this.ButtonUndo, "No commands on the undo stack");
        }

        this.ListHistory.BeginUpdate();
        try
        {
            this.ListHistory.Items.Clear();

            for (int i = 0; i < history.UndoStack.Count; i++)
            {
                CommandDto cmd = history.UndoStack[i];
                ListViewItem item = new ListViewItem(cmd.Label);
                item.SubItems.Add(cmd.IssuedUtc.ToLocalTime().ToString("HH:mm:ss"));
                item.SubItems.Add(i == 0 ? "next undo" : "on stack");
                this.ListHistory.Items.Add(item);
            }

            for (int i = 0; i < history.RecentlyUndone.Count; i++)
            {
                CommandDto cmd = history.RecentlyUndone[i];
                ListViewItem item = new ListViewItem(cmd.Label);
                DateTime timestamp = (cmd.UndoneUtc ?? cmd.IssuedUtc).ToLocalTime();
                item.SubItems.Add(timestamp.ToString("HH:mm:ss"));
                item.SubItems.Add("undone");
                item.ForeColor = Theme.TextMuted;
                this.ListHistory.Items.Add(item);
            }
        }
        finally
        {
            this.ListHistory.EndUpdate();
        }

    }

    //------------------------------
    // this method disables every button while a command is in flight
    public void SetBusy(bool busy)
    {

        this.IsBusy = busy;
        if (busy)
        {
            this.ButtonStateOn.Enabled = false;
            this.ButtonStateOff.Enabled = false;
            this.ButtonAutomatic.Enabled = false;
            this.ButtonEmergencyStop.Enabled = false;
            this.ButtonUndo.Enabled = false;
        }
        else
        {
            bool hasActuator = this.Device != null && this.Device.IsActuator;
            this.ButtonStateOn.Enabled = hasActuator;
            this.ButtonStateOff.Enabled = hasActuator;
            this.ButtonAutomatic.Enabled = hasActuator;
            this.ButtonEmergencyStop.Enabled = true;
            this.ButtonUndo.Enabled = this.HasCommandsOnStack;
        }

    }

    //------------------------------
    // this method shows the outcome of the last command
    public void ShowStatus(string message, bool isError)
    {

        this.LabelStatus.Text = message;
        this.LabelStatus.ForeColor = isError ? Theme.Danger : Theme.Success;

    }

    //------------------------------
    // this method raises the command request for the selected actuator with the chosen state
    private void RequestState(double? state)
    {

        // this if statement ignores clicks when no actuator is selected
        if (this.Device == null || !this.Device.IsActuator)
        {
            return;
        }

        CommandRequestDto request = new CommandRequestDto();
        request.Changes.Add(new CommandChangeRequestDto { MacAddress = this.Device.MacAddress, State = state });
        this.CommandRequested?.Invoke(this, request);

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this event handler raises the emergency stop command request for segment B
    private void ButtonEmergencyStop_Click(object? sender, EventArgs e)
    {

        CommandRequestDto request = new CommandRequestDto
        {
            Label = "Emergency stop Segment B"
        };

        // these MAC addresses correspond to the Segment B relay and valve from the seed catalogue
        request.Changes.Add(new CommandChangeRequestDto
        {
            MacAddress = "AA:BB:CC:00:00:0D",
            State = 0
        });
        request.Changes.Add(new CommandChangeRequestDto
        {
            MacAddress = "AA:BB:CC:00:00:07",
            State = 0
        });

        this.CommandRequested?.Invoke(this, request);

    }

    //------------------------------
    // this event handler raises the undo command request
    private void ButtonUndo_Click(object? sender, EventArgs e)
    {

        this.UndoRequested?.Invoke(this, EventArgs.Empty);

    }

    #endregion
}
//------------------------------EOF------------------------------\\