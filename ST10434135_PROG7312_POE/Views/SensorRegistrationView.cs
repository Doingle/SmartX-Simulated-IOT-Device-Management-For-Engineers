namespace SmartX.Interface.Views;

using System.Text.RegularExpressions;
using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using SmartX.Interface.Theme;

/// <summary>
/// user control providing sensor registration input form location tree navigation and registered sensor list
/// </summary>
public class SensorRegistrationView : UserControl
{
    #region Fields

    private readonly SmartXApiClient ApiClient;
    private readonly Regex MacRegex = new Regex(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", RegexOptions.Compiled);
    private readonly HashSet<string> TouchedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private readonly TextBox TextMacAddress;
    private readonly Label LabelErrMac;

    private readonly TextBox TextDisplayName;
    private readonly Label LabelErrName;

    private readonly ComboBox ComboCategory;
    private readonly Label LabelErrCategory;

    private readonly ComboBox ComboValueKind;
    private readonly Label LabelErrValueKind;

    private readonly TextBox TextUnit;
    private readonly Label LabelErrUnit;

    private readonly TreeView LocationTree;
    private readonly Label LabelErrLocation;

    private readonly Button ButtonRegister;
    private readonly Button ButtonRefresh;
    private readonly ListView ListSensors;
    private readonly Label LabelStatus;

    #endregion

    #region Constructors

    /// <summary>
    /// initialises a new instance of SensorRegistrationView with inline field validation labels and theme tokens
    /// </summary>
    public SensorRegistrationView(SmartXApiClient apiClient)
    {
        this.ApiClient = apiClient;
        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;

        TableLayoutPanel mainLayout = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(Theme.SpacingMd)
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));

        GroupBox groupForm = new GroupBox
        {
            Text = "Register New IoT Sensor",
            Font = Theme.Heading3,
            Dock = DockStyle.Fill,
            Padding = new Padding(Theme.SpacingSm)
        };

        TableLayoutPanel formGrid = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 14,
            Dock = DockStyle.Fill
        };
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        formGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        this.TextMacAddress = new TextBox { Dock = DockStyle.Fill, Font = Theme.Body, MaxLength = 17 };
        this.LabelErrMac = CreateErrorLabel();

        this.TextDisplayName = new TextBox { Dock = DockStyle.Fill, Font = Theme.Body, MaxLength = 60 };
        this.LabelErrName = CreateErrorLabel();

        this.ComboCategory = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        this.ComboCategory.DataSource = Enum.GetValues(typeof(SensorCategory));
        this.LabelErrCategory = CreateErrorLabel();

        this.ComboValueKind = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        this.ComboValueKind.DataSource = Enum.GetValues(typeof(TelemetryValueKind));
        this.LabelErrValueKind = CreateErrorLabel();

        this.TextUnit = new TextBox { Dock = DockStyle.Fill, Font = Theme.Body, MaxLength = 24 };
        this.LabelErrUnit = CreateErrorLabel();

        this.LocationTree = new TreeView
        {
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            Height = 140
        };
        this.LabelErrLocation = CreateErrorLabel();

        this.ButtonRegister = new Button
        {
            Text = "Register Sensor",
            Font = Theme.BodyStrong,
            BackColor = Theme.Accent,
            ForeColor = Theme.TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Height = 40,
            Dock = DockStyle.None,
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
            Margin = new Padding(Theme.SpacingSm)
        };
        this.ButtonRegister.Click += this.ButtonRegister_Click;

        this.LabelStatus = new Label
        {
            Font = Theme.Caption,
            ForeColor = Theme.Danger,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        // Wire blur (Leave) and live change events for validation
        this.TextMacAddress.Leave += (s, e) =>
        {
            string normalised = NormaliseMacInput(this.TextMacAddress.Text);
            if (!string.Equals(this.TextMacAddress.Text, normalised, StringComparison.Ordinal))
            {
                this.TextMacAddress.Text = normalised;
            }
            this.TouchedFields.Add("macAddress");
            this.ValidateMacField();
            this.UpdateRegisterButton();
        };
        this.TextMacAddress.TextChanged += (s, e) =>
        {
            this.TouchedFields.Add("macAddress");
            this.ValidateMacField();
            this.UpdateRegisterButton();
        };

        this.TextDisplayName.Leave += (s, e) =>
        {
            this.TouchedFields.Add("displayName");
            this.ValidateNameField();
            this.UpdateRegisterButton();
        };
        this.TextDisplayName.TextChanged += (s, e) =>
        {
            this.TouchedFields.Add("displayName");
            this.ValidateNameField();
            this.UpdateRegisterButton();
        };

        this.TextUnit.Leave += (s, e) =>
        {
            this.TouchedFields.Add("unit");
            this.ValidateUnitField();
            this.UpdateRegisterButton();
        };
        this.TextUnit.TextChanged += (s, e) =>
        {
            this.TouchedFields.Add("unit");
            this.ValidateUnitField();
            this.UpdateRegisterButton();
        };

        this.ComboCategory.SelectedIndexChanged += (s, e) =>
        {
            this.ApplyCategoryValueKindRule();
            this.ValidateValueKindField();
            this.UpdateRegisterButton();
        };
        this.ComboValueKind.SelectedIndexChanged += (s, e) =>
        {
            this.TouchedFields.Add("valueKind");
            this.ValidateValueKindField();
            this.UpdateRegisterButton();
        };

        this.LocationTree.AfterSelect += (s, e) =>
        {
            this.TouchedFields.Add("locationNodeId");
            this.ValidateLocationField();
            this.UpdateRegisterButton();
        };

        this.ApplyCategoryValueKindRule();
        this.UpdateRegisterButton();

        formGrid.Controls.Add(CreateFormLabel("MAC Address:"), 0, 0);
        formGrid.Controls.Add(this.TextMacAddress, 1, 0);
        formGrid.Controls.Add(this.LabelErrMac, 1, 1);

        formGrid.Controls.Add(CreateFormLabel("Display Name:"), 0, 2);
        formGrid.Controls.Add(this.TextDisplayName, 1, 2);
        formGrid.Controls.Add(this.LabelErrName, 1, 3);

        formGrid.Controls.Add(CreateFormLabel("Category:"), 0, 4);
        formGrid.Controls.Add(this.ComboCategory, 1, 4);
        formGrid.Controls.Add(this.LabelErrCategory, 1, 5);

        formGrid.Controls.Add(CreateFormLabel("Value Kind:"), 0, 6);
        formGrid.Controls.Add(this.ComboValueKind, 1, 6);
        formGrid.Controls.Add(this.LabelErrValueKind, 1, 7);

        formGrid.Controls.Add(CreateFormLabel("Unit:"), 0, 8);
        formGrid.Controls.Add(this.TextUnit, 1, 8);
        formGrid.Controls.Add(this.LabelErrUnit, 1, 9);

        formGrid.Controls.Add(CreateFormLabel("Location Tree:"), 0, 10);
        formGrid.Controls.Add(this.LocationTree, 1, 10);
        formGrid.Controls.Add(this.LabelErrLocation, 1, 11);

        formGrid.Controls.Add(this.ButtonRegister, 1, 12);
        formGrid.Controls.Add(this.LabelStatus, 1, 13);

        groupForm.Controls.Add(formGrid);

        GroupBox groupList = new GroupBox
        {
            Text = "Registered Sensors",
            Font = Theme.Heading3,
            Dock = DockStyle.Fill,
            Padding = new Padding(Theme.SpacingSm)
        };

        Panel listHeaderPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32
        };

        this.ButtonRefresh = new Button
        {
            Text = "Refresh Sensors",
            Font = Theme.Caption,
            Dock = DockStyle.Right,
            Width = 120
        };
        this.ButtonRefresh.Click += async (s, e) => await this.LoadDataAsync();
        listHeaderPanel.Controls.Add(this.ButtonRefresh);

        this.ListSensors = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Dock = DockStyle.Fill,
            Font = Theme.Body
        };
        this.ListSensors.Columns.Add("Display Name", 160);
        this.ListSensors.Columns.Add("MAC Address", 120);
        this.ListSensors.Columns.Add("Category", 110);
        this.ListSensors.Columns.Add("Value Kind", 80);
        this.ListSensors.Columns.Add("Location Path", 220);
        this.ListSensors.Columns.Add("Status", 90);

        groupList.Controls.Add(this.ListSensors);
        groupList.Controls.Add(listHeaderPanel);

        mainLayout.Controls.Add(groupForm, 0, 0);
        mainLayout.Controls.Add(groupList, 1, 0);

        this.Controls.Add(mainLayout);
        this.Load += async (s, e) => await this.LoadDataAsync();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method loads location nodes and populates registered sensor lists asynchronously
    public async Task LoadDataAsync()
    {

        try
        {
            this.LabelStatus.Text = string.Empty;
            List<LocationDto> locations = await this.ApiClient.GetLocationsAsync();
            this.BuildLocationTree(locations);

            List<SensorDto> sensors = await this.ApiClient.GetSensorsAsync();
            this.PopulateSensorList(sensors);
            this.UpdateRegisterButton();
        }
        catch (Exception ex)
        {
            this.LabelStatus.Text = $"Error: {ex.Message}";
        }

    }

    //------------------------------
    // this method builds the WinForms TreeView hierarchy client side from a flat list of location DTOs
    private void BuildLocationTree(List<LocationDto> locations)
    {

        this.LocationTree.Nodes.Clear();
        Dictionary<int, TreeNode> nodeMap = new Dictionary<int, TreeNode>();

        for (int i = 0; i < locations.Count; i++)
        {
            LocationDto loc = locations[i];
            TreeNode node = new TreeNode(loc.Name) { Tag = loc.Id };
            nodeMap[loc.Id] = node;
        }

        for (int i = 0; i < locations.Count; i++)
        {
            LocationDto loc = locations[i];
            TreeNode currentNode = nodeMap[loc.Id];
            if (loc.ParentId.HasValue && nodeMap.TryGetValue(loc.ParentId.Value, out TreeNode? parentNode))
            {
                parentNode.Nodes.Add(currentNode);
            }
            else
            {
                this.LocationTree.Nodes.Add(currentNode);
            }
        }

        this.LocationTree.ExpandAll();

    }

    //------------------------------
    // this method populates the sensor list view control with retrieved sensor details
    private void PopulateSensorList(List<SensorDto> sensors)
    {

        this.ListSensors.Items.Clear();
        for (int i = 0; i < sensors.Count; i++)
        {
            SensorDto s = sensors[i];
            ListViewItem item = new ListViewItem(s.DisplayName);
            item.SubItems.Add(s.MacAddress);
            item.SubItems.Add(s.Category.ToString());
            item.SubItems.Add(s.ValueKind.ToString());
            string statusText;
            Color statusColor;

            if (!s.HasEverReported)
            {
                statusText = "Awaiting first telemetry";
                statusColor = Theme.TextMuted;
            }
            else if (s.IsConnected)
            {
                statusText = "Connected";
                statusColor = Theme.Success;
            }
            else
            {
                statusText = "Disconnected";
                statusColor = Theme.Danger;
            }

            ListViewItem.ListViewSubItem statusSubItem = item.SubItems.Add(statusText);
            statusSubItem.ForeColor = statusColor;
            item.UseItemStyleForSubItems = false;
            item.Tag = s;
            this.ListSensors.Items.Add(item);
        }

    }

    //------------------------------
    // this helper method accepts common MAC spellings and rewrites them as AA:BB:CC:DD:EE:FF
    // returns the formatted MAC, or the original text when it is not twelve hex digits
    private static string NormaliseMacInput(string text)
    {

        string stripped = (text ?? string.Empty)
            .Replace(":", string.Empty)
            .Replace("-", string.Empty)
            .Replace(".", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        if (stripped.Length != 12)
        {
            return text ?? string.Empty;
        }

        for (int i = 0; i < stripped.Length; i++)
        {
            char ch = stripped[i];
            bool isHex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
            if (!isHex)
            {
                return text ?? string.Empty;
            }
        }

        string upper = stripped.ToUpperInvariant();
        return $"{upper.Substring(0, 2)}:{upper.Substring(2, 2)}:{upper.Substring(4, 2)}:{upper.Substring(6, 2)}:{upper.Substring(8, 2)}:{upper.Substring(10, 2)}";

    }

    //------------------------------
    // this method locks the value kind when the chosen category dictates what the device can report
    private void ApplyCategoryValueKindRule()
    {

        if (this.ComboCategory.SelectedItem is not SensorCategory category)
        {
            return;
        }

        // the device type decides what it can report
        if (category == SensorCategory.Actuator)
        {
            this.ComboValueKind.SelectedItem = TelemetryValueKind.Bool;
            this.ComboValueKind.Enabled = false;
        }
        else if (category == SensorCategory.NetworkRelay)
        {
            this.ComboValueKind.SelectedItem = TelemetryValueKind.Float;
            this.ComboValueKind.Enabled = false;
        }
        else
        {
            this.ComboValueKind.Enabled = true;
        }

    }

    //------------------------------
    // this method enables Register only when every field validator passes
    private void UpdateRegisterButton()
    {

        bool v1 = this.ValidateMacField();
        bool v2 = this.ValidateNameField();
        bool v3 = this.ValidateUnitField();
        bool v4 = this.ValidateValueKindField();
        bool v5 = this.ValidateLocationField();
        this.ButtonRegister.Enabled = v1 && v2 && v3 && v4 && v5;

    }

    //------------------------------
    // this method validates the MAC address field and sets its error label
    private bool ValidateMacField()
    {

        string text = NormaliseMacInput(this.TextMacAddress.Text.Trim());
        string? error = null;

        if (string.IsNullOrWhiteSpace(text) || !this.MacRegex.IsMatch(text))
        {
            error = "mac address must be in the format AA:BB:CC:DD:EE:FF";
        }
        else
        {
            for (int i = 0; i < this.ListSensors.Items.Count; i++)
            {
                if (this.ListSensors.Items[i].Tag is SensorDto existing
                    && string.Equals(existing.MacAddress, text, StringComparison.OrdinalIgnoreCase))
                {
                    error = $"already registered to {existing.DisplayName}";
                    break;
                }
            }
        }

        if (error != null)
        {
            if (this.TouchedFields.Contains("macAddress"))
            {
                this.LabelErrMac.Text = error;
                this.LabelErrMac.Visible = true;
            }
            return false;
        }

        this.LabelErrMac.Visible = false;
        return true;

    }

    //------------------------------
    // this method validates the display name field and sets its error label
    private bool ValidateNameField()
    {

        string text = this.TextDisplayName.Text.Trim();
        string? error = null;

        if (text.Length < 3 || text.Length > 60)
        {
            error = "display name must be 3 to 60 characters";
        }
        else
        {
            for (int i = 0; i < this.ListSensors.Items.Count; i++)
            {
                if (this.ListSensors.Items[i].Tag is SensorDto existing
                    && string.Equals(existing.DisplayName, text, StringComparison.OrdinalIgnoreCase))
                {
                    error = "another sensor already uses this name";
                    break;
                }
            }
        }

        if (error != null)
        {
            if (this.TouchedFields.Contains("displayName"))
            {
                this.LabelErrName.Text = error;
                this.LabelErrName.Visible = true;
            }
            return false;
        }

        this.LabelErrName.Visible = false;
        return true;

    }

    //------------------------------
    // this method validates the unit field and sets its error label
    private bool ValidateUnitField()
    {

        string text = this.TextUnit.Text.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 24)
        {
            if (this.TouchedFields.Contains("unit"))
            {
                this.LabelErrUnit.Text = "unit is required and must be at most 24 characters";
                this.LabelErrUnit.Visible = true;
            }
            return false;
        }

        this.LabelErrUnit.Visible = false;
        return true;

    }

    //------------------------------
    // this method validates the selected value kind against the chosen sensor category
    private bool ValidateValueKindField()
    {

        if (this.ComboCategory.SelectedItem is not SensorCategory category
            || this.ComboValueKind.SelectedItem is not TelemetryValueKind valueKind)
        {
            return false;
        }

        string? error = null;
        if (category == SensorCategory.Actuator && valueKind != TelemetryValueKind.Bool)
        {
            error = "actuators report on or off so the value kind must be Bool";
        }
        else if (category == SensorCategory.NetworkRelay && valueKind != TelemetryValueKind.Float)
        {
            error = "relays report a battery percentage so the value kind must be Float";
        }

        if (error != null)
        {
            if (this.TouchedFields.Contains("valueKind"))
            {
                this.LabelErrValueKind.Text = error;
                this.LabelErrValueKind.Visible = true;
            }
            return false;
        }

        this.LabelErrValueKind.Visible = false;
        return true;

    }

    //------------------------------
    // this method validates the location selection in tree view
    private bool ValidateLocationField()
    {

        if (this.LocationTree.SelectedNode == null || this.LocationTree.SelectedNode.Tag == null)
        {
            if (this.TouchedFields.Contains("locationNodeId"))
            {
                this.LabelErrLocation.Text = "select a deployment location";
                this.LabelErrLocation.Visible = true;
            }
            return false;
        }

        this.LabelErrLocation.Visible = false;
        return true;

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this method handles click events on the register sensor button performing validation and API submission
    private async void ButtonRegister_Click(object? sender, EventArgs e)
    {

        this.TouchedFields.Add("macAddress");
        this.TouchedFields.Add("displayName");
        this.TouchedFields.Add("unit");
        this.TouchedFields.Add("valueKind");
        this.TouchedFields.Add("locationNodeId");

        bool v1 = this.ValidateMacField();
        bool v2 = this.ValidateNameField();
        bool v3 = this.ValidateUnitField();
        bool v4 = this.ValidateValueKindField();
        bool v5 = this.ValidateLocationField();

        if (!v1 || !v2 || !v3 || !v4 || !v5)
        {
            this.UpdateRegisterButton();
            return;
        }

        int locationId = (int)this.LocationTree.SelectedNode!.Tag;

        SensorRegistrationDto dto = new SensorRegistrationDto
        {
            MacAddress = NormaliseMacInput(this.TextMacAddress.Text.Trim()),
            DisplayName = this.TextDisplayName.Text.Trim(),
            Category = (SensorCategory)this.ComboCategory.SelectedItem!,
            ValueKind = (TelemetryValueKind)this.ComboValueKind.SelectedItem!,
            Unit = this.TextUnit.Text.Trim(),
            LocationNodeId = locationId
        };

        try
        {
            this.ButtonRegister.Enabled = false;
            await this.ApiClient.RegisterSensorAsync(dto);

            this.TouchedFields.Clear();
            this.TextMacAddress.Text = string.Empty;
            this.TextDisplayName.Text = string.Empty;
            this.TextUnit.Text = string.Empty;
            this.LabelErrMac.Visible = false;
            this.LabelErrName.Visible = false;
            this.LabelErrCategory.Visible = false;
            this.LabelErrValueKind.Visible = false;
            this.LabelErrUnit.Visible = false;
            this.LabelErrLocation.Visible = false;
            this.LabelStatus.Text = string.Empty;
            await this.LoadDataAsync();
        }
        catch (SmartXApiException apiEx)
        {
            switch (apiEx.Field)
            {
                case "macAddress":
                    this.LabelErrMac.Text = apiEx.Message;
                    this.LabelErrMac.Visible = true;
                    break;

                case "displayName":
                    this.LabelErrName.Text = apiEx.Message;
                    this.LabelErrName.Visible = true;
                    break;

                case "unit":
                    this.LabelErrUnit.Text = apiEx.Message;
                    this.LabelErrUnit.Visible = true;
                    break;

                case "valueKind":
                    this.LabelErrValueKind.Text = apiEx.Message;
                    this.LabelErrValueKind.Visible = true;
                    break;

                case "category":
                    this.LabelErrCategory.Text = apiEx.Message;
                    this.LabelErrCategory.Visible = true;
                    break;

                case "locationNodeId":
                    this.LabelErrLocation.Text = apiEx.Message;
                    this.LabelErrLocation.Visible = true;
                    break;

                default:
                    this.LabelStatus.Text = apiEx.Message;
                    break;
            }
        }
        catch (Exception ex)
        {
            this.ShowMessageBox($"Transport error: {ex.Message}", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            this.UpdateRegisterButton();
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this method displays a modal message box centered on and owned by the active parent form
    private void ShowMessageBox(string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
    {

        Form? ownerForm = this.FindForm();
        if (ownerForm != null)
        {
            ownerForm.Activate();
            MessageBox.Show(ownerForm, message, caption, buttons, icon);
        }
        else
        {
            MessageBox.Show(this, message, caption, buttons, icon);
        }

    }

    //------------------------------
    // this helper method creates a styled label for input form fields
    private static Label CreateFormLabel(string text)
    {

        return new Label
        {
            Text = text,
            Font = Theme.Body,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

    }

    //------------------------------
    // this helper method creates a styled inline error label control
    private static Label CreateErrorLabel()
    {

        return new Label
        {
            Font = Theme.Caption,
            ForeColor = Theme.Danger,
            Dock = DockStyle.Fill,
            Visible = false,
            Height = 18,
            TextAlign = ContentAlignment.MiddleLeft
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\