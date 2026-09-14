namespace SmartX.Interface.Views;

using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using SmartX.Interface.Theme;

/// <summary>
/// user control managing file attachment browsing upload download and preview listing for sensors
/// </summary>
public class AttachmentView : UserControl
{
    #region Fields

    private readonly SmartXApiClient ApiClient;
    private readonly ComboBox ComboSensors;
    private readonly ListView ListAttachments;
    private readonly Button ButtonUpload;
    private readonly Button ButtonDownload;
    private readonly Button ButtonRefresh;
    private readonly Label LabelStatus;
    private readonly ProgressBar ProgressBusy;
    private List<SensorDto> LoadedSensors = new();

    #endregion

    #region Constructors

    // initialises a new instance of AttachmentView
    public AttachmentView(SmartXApiClient apiClient)
    {
        this.ApiClient = apiClient;
        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;
        this.Padding = new Padding(Theme.SpacingMd);

        TableLayoutPanel mainLayout = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 3,
            Dock = DockStyle.Fill
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));

        FlowLayoutPanel headerPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        Label labelSelect = new Label
        {
            Text = "Select Sensor:",
            Font = Theme.BodyStrong,
            Margin = new Padding(0, 10, Theme.SpacingSm, 0),
            AutoSize = true
        };

        this.ComboSensors = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.Body,
            Margin = new Padding(0, 6, Theme.SpacingMd, 0),
            Width = 280
        };
        this.ComboSensors.SelectedIndexChanged += async (s, e) => await this.OnSensorSelectionChangedAsync();

        this.ButtonUpload = new Button
        {
            Text = "Upload Attachment...",
            Font = Theme.BodyStrong,
            BackColor = Theme.Accent,
            ForeColor = Theme.TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 5, Theme.SpacingSm, 0),
            Width = 160,
            Height = 32
        };
        this.ButtonUpload.Click += async (s, e) => await this.ButtonUpload_ClickAsync();

        this.ButtonDownload = new Button
        {
            Text = "Download File",
            Font = Theme.BodyStrong,
            BackColor = Theme.SurfaceRaised,
            ForeColor = Theme.TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 5, Theme.SpacingSm, 0),
            Width = 130,
            Height = 32
        };
        this.ButtonDownload.Click += async (s, e) => await this.ButtonDownload_ClickAsync();

        this.ButtonRefresh = new Button
        {
            Text = "Refresh",
            Font = Theme.Body,
            Margin = new Padding(0, 5, 0, 0),
            Width = 90,
            Height = 32
        };
        this.ButtonRefresh.Click += async (s, e) => await this.LoadSensorsAsync();

        headerPanel.Controls.Add(labelSelect);
        headerPanel.Controls.Add(this.ComboSensors);
        headerPanel.Controls.Add(this.ButtonUpload);
        headerPanel.Controls.Add(this.ButtonDownload);
        headerPanel.Controls.Add(this.ButtonRefresh);

        GroupBox groupList = new GroupBox
        {
            Text = "Sensor Attachments Log",
            Font = Theme.Heading3,
            Dock = DockStyle.Fill,
            Padding = new Padding(Theme.SpacingSm)
        };

        this.ListAttachments = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Dock = DockStyle.Fill,
            Font = Theme.Body
        };
        this.ListAttachments.Columns.Add("Original Filename", 260);
        this.ListAttachments.Columns.Add("Size (KB)", 110);
        this.ListAttachments.Columns.Add("Content Type", 180);
        this.ListAttachments.Columns.Add("Uploaded (UTC)", 180);

        groupList.Controls.Add(this.ListAttachments);

        Panel statusPanel = new Panel
        {
            Dock = DockStyle.Fill
        };

        this.LabelStatus = new Label
        {
            Font = Theme.Caption,
            Location = new Point(0, 8),
            AutoSize = true
        };

        this.ProgressBusy = new ProgressBar
        {
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            Visible = false,
            Location = new Point(500, 8),
            Width = 150,
            Height = 18
        };

        statusPanel.Controls.Add(this.LabelStatus);
        statusPanel.Controls.Add(this.ProgressBusy);

        mainLayout.Controls.Add(headerPanel, 0, 0);
        mainLayout.Controls.Add(groupList, 0, 1);
        mainLayout.Controls.Add(statusPanel, 0, 2);

        this.Controls.Add(mainLayout);
        this.Load += async (s, e) => await this.LoadSensorsAsync();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method fetches sensor profiles from the API and populates the sensor selector combo box
    public async Task LoadSensorsAsync()
    {

        try
        {
            this.LabelStatus.Text = "Loading sensors...";
            this.LoadedSensors = await this.ApiClient.GetSensorsAsync();
            this.ComboSensors.Items.Clear();

            for (int i = 0; i < this.LoadedSensors.Count; i++)
            {
                SensorDto s = this.LoadedSensors[i];
                this.ComboSensors.Items.Add($"{s.DisplayName} ({s.MacAddress})");
            }

            if (this.ComboSensors.Items.Count > 0)
            {
                this.ComboSensors.SelectedIndex = 0;
            }
            else
            {
                this.LabelStatus.Text = "No sensors registered yet.";
            }
        }
        catch (Exception ex)
        {
            this.LabelStatus.Text = $"Failed to load sensors: {ex.Message}";
        }

    }

    //------------------------------
    // this method handles sensor selection changes loading attachment records for the active sensor
    private async Task OnSensorSelectionChangedAsync()
    {

        if (this.ComboSensors.SelectedIndex < 0 || this.ComboSensors.SelectedIndex >= this.LoadedSensors.Count)
        {
            return;
        }

        SensorDto selectedSensor = this.LoadedSensors[this.ComboSensors.SelectedIndex];
        await this.LoadAttachmentsForSensorAsync(selectedSensor.Id);

    }

    //------------------------------
    // this method loads file attachments for a specified sensor GUID
    private async Task LoadAttachmentsForSensorAsync(Guid sensorId)
    {

        try
        {
            this.LabelStatus.Text = "Fetching attachments...";
            List<AttachmentDto> attachments = await this.ApiClient.GetAttachmentsAsync(sensorId);
            this.ListAttachments.Items.Clear();

            for (int i = 0; i < attachments.Count; i++)
            {
                AttachmentDto att = attachments[i];
                ListViewItem item = new ListViewItem(att.OriginalFileName);
                item.SubItems.Add($"{att.SizeBytes / 1024.0:F1} KB");
                item.SubItems.Add(att.ContentType);
                item.SubItems.Add(att.UploadedUtc.ToString("yyyy-MM-dd HH:mm:ss"));
                item.Tag = att;
                this.ListAttachments.Items.Add(item);
            }

            this.LabelStatus.Text = $"Loaded {attachments.Count} attachment(s).";
        }
        catch (Exception ex)
        {
            this.LabelStatus.Text = $"Error loading attachments: {ex.Message}";
        }

    }

    #endregion

    #region Event Handlers

    //------------------------------
    // this method prompts for a local file upload via OpenFileDialog and transfers it to the API
    private async Task ButtonUpload_ClickAsync()
    {

        if (this.ComboSensors.SelectedIndex < 0 || this.ComboSensors.SelectedIndex >= this.LoadedSensors.Count)
        {
            this.ShowMessageBox("Please select a target sensor first.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SensorDto selectedSensor = this.LoadedSensors[this.ComboSensors.SelectedIndex];

        using OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Select File Attachment to Upload",
            Filter = "Allowed Formats|*.txt;*.log;*.json;*.yaml;*.yml;*.cfg;*.ini;*.png;*.jpg;*.jpeg;*.pdf|All Files|*.*"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        try
        {
            this.ButtonUpload.Enabled = false;
            this.ProgressBusy.Visible = true;
            this.LabelStatus.Text = $"Uploading {Path.GetFileName(dialog.FileName)}...";

            await this.ApiClient.UploadAttachmentAsync(selectedSensor.Id, dialog.FileName);
            this.ShowMessageBox("File attachment uploaded successfully!", "Upload Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await this.LoadAttachmentsForSensorAsync(selectedSensor.Id);
        }
        catch (SmartXApiException apiEx)
        {
            this.ShowMessageBox(apiEx.Message, "Upload Rejected", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            this.ShowMessageBox($"Failed to upload file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            this.ButtonUpload.Enabled = true;
            this.ProgressBusy.Visible = false;
        }

    }

    //------------------------------
    // this method handles download click events prompting for a save destination and retrieving attachment content from the API
    private async Task ButtonDownload_ClickAsync()
    {

        if (this.ListAttachments.SelectedItems.Count == 0)
        {
            this.ShowMessageBox("Please select an attachment to download.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        AttachmentDto attachment = (AttachmentDto)this.ListAttachments.SelectedItems[0].Tag!;
        SensorDto selectedSensor = this.LoadedSensors[this.ComboSensors.SelectedIndex];

        using SaveFileDialog dialog = new SaveFileDialog
        {
            Title = "Save Decrypted Attachment File",
            FileName = attachment.OriginalFileName,
            Filter = "All Files|*.*"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        try
        {
            this.ButtonDownload.Enabled = false;
            this.ProgressBusy.Visible = true;
            this.LabelStatus.Text = $"Downloading {attachment.OriginalFileName}...";

            await this.ApiClient.DownloadAttachmentAsync(selectedSensor.Id, attachment.Id, dialog.FileName);
            this.ShowMessageBox("File attachment downloaded and decrypted successfully!", "Download Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            this.ShowMessageBox($"Failed to download attachment: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            this.ButtonDownload.Enabled = true;
            this.ProgressBusy.Visible = false;
            this.LabelStatus.Text = string.Empty;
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

    #endregion
}
//------------------------------EOF------------------------------\\