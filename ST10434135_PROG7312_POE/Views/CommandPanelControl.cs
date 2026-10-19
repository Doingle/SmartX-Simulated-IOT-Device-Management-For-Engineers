namespace SmartX.Interface.Views;

using System.Text;
using SmartX.Interface.Contracts;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control managing manual override commands, emergency presets, and the undo stack
/// </summary>
public class CommandPanelControl : UserControl
{
    #region Fields

    // section headers on the light background
    private static readonly Color SectionText = Color.FromArgb(51, 65, 85);

    // captions and reasons on white
    private static readonly Color BodyText = Color.FromArgb(71, 85, 105);

    private readonly TableLayoutPanel TableLayout;
    private readonly Label LabelTitle;
    private readonly Label LabelDevice;
    private readonly Label LabelDetail;
    private readonly Button ButtonStateOn;
    private readonly Button ButtonStateOff;
    private readonly Button ButtonAutomatic;
    private readonly Button ButtonUndo;
    private readonly Button ButtonEmergencyStop;
    private readonly Label LabelStatus;
    private readonly Label LabelHistoryCaption;
    private readonly ListView ListHistory;
    private readonly ToolTip UndoToolTip = new ToolTip();
    private readonly ToolTip DetailToolTip = new ToolTip();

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
            BackColor = Theme.LightBackground,
            ColumnCount = 1,
            RowCount = 8
        };
        this.TableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
        this.TableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.LabelTitle = new Label
        {
            Text = "OVERRIDE COMMANDS",
            Font = Theme.BodyStrong,
            ForeColor = SectionText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelDevice = new Label
        {
            Text = "No device selected",
            Font = Theme.Heading3,
            ForeColor = Color.FromArgb(15, 23, 42),
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelDetail = new Label
        {
            Text = "Select a device in the list to see its options",
            Font = Theme.Caption,
            ForeColor = BodyText,
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        this.DetailToolTip.SetToolTip(this.LabelDetail, this.LabelDetail.Text);

        // undo sits with the other commands so the reversal is next to the action it reverses
        TableLayoutPanel buttonRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1
        };
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        buttonRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.ButtonStateOn = new Button
        {
            Text = "Set on",
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.SurfaceRaised,
            ForeColor = Theme.TextPrimary,
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, Theme.SpacingXs, Theme.SpacingXs, Theme.SpacingXs),
            Enabled = false
        };
        this.ButtonStateOn.FlatAppearance.BorderSize = 0;
        this.ButtonStateOn.Click += (s, e) => this.RequestState(1);

        this.ButtonStateOff = new Button
        {
            Text = "Set off",
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.SurfaceRaised,
            ForeColor = Theme.TextPrimary,
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, Theme.SpacingXs, Theme.SpacingXs, Theme.SpacingXs),
            Enabled = false
        };
        this.ButtonStateOff.FlatAppearance.BorderSize = 0;
        this.ButtonStateOff.Click += (s, e) => this.RequestState(0);

        this.ButtonAutomatic = new Button
        {
            Text = "Set auto",
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.SurfaceRaised,
            ForeColor = Theme.TextPrimary,
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, Theme.SpacingXs, Theme.SpacingXs, Theme.SpacingXs),
            Enabled = false
        };
        this.ButtonAutomatic.FlatAppearance.BorderSize = 0;
        this.ButtonAutomatic.Click += (s, e) => this.RequestState(null);

        this.ButtonUndo = new Button
        {
            Text = "Undo",
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.SurfaceRaised,
            ForeColor = Theme.TextPrimary,
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, Theme.SpacingXs, Theme.SpacingXs, Theme.SpacingXs),
            Enabled = false
        };
        this.ButtonUndo.FlatAppearance.BorderSize = 0;
        this.ButtonUndo.Click += this.ButtonUndo_Click;

        buttonRow.Controls.Add(this.ButtonStateOn, 0, 0);
        buttonRow.Controls.Add(this.ButtonStateOff, 1, 0);
        buttonRow.Controls.Add(this.ButtonAutomatic, 2, 0);
        buttonRow.Controls.Add(this.ButtonUndo, 3, 0);

        AttachWhiteDisabledText(this.ButtonStateOn);
        AttachWhiteDisabledText(this.ButtonStateOff);
        AttachWhiteDisabledText(this.ButtonAutomatic);
        AttachWhiteDisabledText(this.ButtonUndo);

        // emergency stop gets its own full width row so it cannot be clicked by mistake for a normal command
        this.ButtonEmergencyStop = new Button
        {
            Text = "EMERGENCY STOP  |  Segment B relay off and valve closed",
            Font = Theme.BodyStrong,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Danger,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, Theme.SpacingXs, Theme.SpacingXs, Theme.SpacingXs)
        };
        this.ButtonEmergencyStop.FlatAppearance.BorderSize = 0;
        this.ButtonEmergencyStop.Click += this.ButtonEmergencyStop_Click;

        this.LabelStatus = new Label
        {
            Text = string.Empty,
            Font = Theme.Caption,
            ForeColor = Theme.Success,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.LabelHistoryCaption = new Label
        {
            Text = "Command history (Stack, newest first, Undo removes the top)",
            Font = Theme.Caption,
            ForeColor = BodyText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        this.ListHistory = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            ShowItemToolTips = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable
        };
        this.ListHistory.Columns.Add("Command", 160);
        this.ListHistory.Columns.Add("Issued", 70);
        this.ListHistory.Columns.Add("State", 80);
        ListViewLayout.AttachAutoFit(this.ListHistory, new int[] { 160, 70, 80 }, new double[] { 1, 0, 0 });

        this.TableLayout.Controls.Add(this.LabelTitle, 0, 0);
        this.TableLayout.Controls.Add(this.LabelDevice, 0, 1);
        this.TableLayout.Controls.Add(this.LabelDetail, 0, 2);
        this.TableLayout.Controls.Add(buttonRow, 0, 3);
        this.TableLayout.Controls.Add(this.ButtonEmergencyStop, 0, 4);
        this.TableLayout.Controls.Add(this.LabelStatus, 0, 5);
        this.TableLayout.Controls.Add(this.LabelHistoryCaption, 0, 6);
        this.TableLayout.Controls.Add(this.ListHistory, 0, 7);

        this.Controls.Add(this.TableLayout);

        this.Disposed += (s, e) =>
        {
            this.UndoToolTip.Dispose();
            this.DetailToolTip.Dispose();
        };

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
            this.LabelDevice.Text = "No device selected";
            this.LabelDetail.Text = "Select a device in the list to see its options";
            this.DetailToolTip.SetToolTip(this.LabelDetail, this.LabelDetail.Text);
            this.ButtonStateOn.Text = "Set on";
            this.ButtonStateOff.Text = "Set off";
            this.ButtonAutomatic.Text = "Set auto";
            this.ButtonStateOn.Enabled = false;
            this.ButtonStateOff.Enabled = false;
            this.ButtonAutomatic.Enabled = false;
            return;
        }

        if (!device.IsActuator)
        {
            this.LabelDevice.Text = device.DisplayName;
            this.LabelDetail.Text = $"{device.MacAddress}  ·  {DisplayFormat.Category(device.Category)}  ·  sensor, overrides only apply to actuators";
            this.DetailToolTip.SetToolTip(this.LabelDetail, this.LabelDetail.Text);
            this.ButtonStateOn.Text = "Set on";
            this.ButtonStateOff.Text = "Set off";
            this.ButtonAutomatic.Text = "Set auto";
            this.ButtonStateOn.Enabled = false;
            this.ButtonStateOff.Enabled = false;
            this.ButtonAutomatic.Enabled = false;
            return;
        }

        this.LabelDevice.Text = device.DisplayName;
        string reporting = DisplayFormat.Reading(device.ValueKind, device.Unit, device.LastValue);
        string overrideStr = DisplayFormat.StateText(device.Unit, device.OverrideState);
        this.LabelDetail.Text = $"{device.MacAddress}  ·  reporting {reporting}  ·  override {overrideStr}";
        this.DetailToolTip.SetToolTip(this.LabelDetail, this.LabelDetail.Text);

        this.ButtonStateOn.Text = "Set " + DisplayFormat.StateText(device.Unit, 1);
        this.ButtonStateOff.Text = "Set " + DisplayFormat.StateText(device.Unit, 0);
        this.ButtonAutomatic.Text = "Set auto";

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
                item.ToolTipText = cmd.Label;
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
                item.ToolTipText = cmd.Label;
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

    #region Helpers

    //------------------------------
    // this helper method ensures a flat button displays white text even when disabled on a dark background
    private static void AttachWhiteDisabledText(Button button)
    {

        button.Paint += (s, pe) =>
        {
            // this if statement redraws disabled button text in white to remain legible on dark backgrounds
            if (!button.Enabled)
            {
                using SolidBrush brush = new SolidBrush(button.BackColor);
                pe.Graphics.FillRectangle(brush, button.ClientRectangle);

                TextRenderer.DrawText(
                    pe.Graphics,
                    button.Text,
                    button.Font,
                    button.ClientRectangle,
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\