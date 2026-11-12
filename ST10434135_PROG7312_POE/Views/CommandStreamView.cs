namespace SmartX.Interface.Views;

using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using SmartX.Interface.Theme;
using Color = System.Drawing.Color;
using Label = System.Windows.Forms.Label;

/// <summary>
/// user control providing real-time command stream monitoring, live device filtering, and packet feed
/// </summary>
public class CommandStreamView : UserControl, IActivatableView
{
    #region Fields

    // captions and reasons colour on white
    private static readonly Color BodyText = Color.FromArgb(71, 85, 105);

    // disconnected and high alert row colour
    private static readonly Color RowOffline = Color.FromArgb(254, 226, 226);

    // out of range and medium alert row colour
    private static readonly Color RowAnomaly = Color.FromArgb(254, 243, 199);

    // operator override active row colour
    private static readonly Color RowOverride = Color.FromArgb(219, 234, 254);

    private readonly SmartXApiClient ApiClient;
    private readonly LiveUpdatesClient Live;
    private readonly System.Windows.Forms.Timer PollingTimer;
    private readonly System.Windows.Forms.Timer SearchDebounceTimer;
    private readonly Panel OfflinePanel;
    private readonly TextBox TextSearch;
    private readonly ComboBox ComboCategory;
    private readonly ComboBox ComboAlertState;
    private readonly Label LabelResultCount;
    private readonly ListView ListDevices;
    private readonly ListView ListFeed;
    private readonly Label LabelStandardQueue;
    private readonly Label LabelCriticalQueue;
    private readonly Label LabelProcessed;
    private readonly Label LabelLastCritical;
    private readonly Label LabelActiveAlerts;
    private readonly Label LabelSuppressed;
    private readonly Label LabelTraffic;
    private readonly Label LabelSimTime;
    private readonly ToolTip ToolTipManager;
    private readonly ToolTip StatusToolTip;
    private readonly Dictionary<string, ListViewItem> DeviceRowsByMac = new Dictionary<string, ListViewItem>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DeviceStreamDto> LatestDevicesByMac = new Dictionary<string, DeviceStreamDto>(StringComparer.OrdinalIgnoreCase);
    private long LastFeedSequence;
    private bool IsActive;
    private bool IsPolling;
    private bool RefreshRequested;
    private readonly Panel PanelRightColumn;
    private readonly SuggestedActionsControl Suggestions;
    private readonly CommandPanelControl CommandPanel;
    private readonly TimelineChartControl Timeline;
    private readonly System.Windows.Forms.Timer SearchLogTimer;
    private string LastLoggedSearch = string.Empty;
    private string? SelectedMac;

    #endregion

    #region Constructors

    // initialises a new instance of CommandStreamView configuring layout controls and polling timers
    public CommandStreamView(SmartXApiClient apiClient, LiveUpdatesClient live)
    {

        this.ApiClient = apiClient;
        this.Live = live;
        this.ToolTipManager = new ToolTip();
        this.StatusToolTip = new ToolTip();

        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;

        this.PollingTimer = new System.Windows.Forms.Timer
        {
            Interval = 1500
        };

        this.SearchDebounceTimer = new System.Windows.Forms.Timer
        {
            Interval = 400
        };

        this.SearchLogTimer = new System.Windows.Forms.Timer
        {
            Interval = 1500
        };

        this.OfflinePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = Theme.Danger,
            Visible = false,
            Padding = new Padding(Theme.SpacingMd, 8, Theme.SpacingMd, 8)
        };

        Label offlineText = new Label
        {
            Text = "Smart-X API is offline - retrying connection...",
            Font = Theme.BodyStrong,
            ForeColor = Color.White,
            Dock = DockStyle.Left,
            AutoSize = true
        };
        this.OfflinePanel.Controls.Add(offlineText);

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        TableLayoutPanel statusStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Padding = new Padding(Theme.SpacingSm, Theme.SpacingXs, Theme.SpacingSm, Theme.SpacingXs),
            ColumnCount = 8,
            RowCount = 1
        };
        for (int i = 0; i < 8; i++)
        {
            statusStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12.5F));
        }
        statusStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.LabelStandardQueue = this.AddStatTile(statusStrip, 0, "Standard queue");
        this.LabelCriticalQueue = this.AddStatTile(statusStrip, 1, "Critical queue");
        this.LabelProcessed = this.AddStatTile(statusStrip, 2, "Processed");
        this.LabelLastCritical = this.AddStatTile(statusStrip, 3, "Last critical wait");
        this.LabelActiveAlerts = this.AddStatTile(statusStrip, 4, "Active alerts");
        this.LabelSuppressed = this.AddStatTile(statusStrip, 5, "Duplicates suppressed");
        this.LabelTraffic = this.AddStatTile(statusStrip, 6, "Device traffic");
        this.LabelSimTime = this.AddStatTile(statusStrip, 7, "Simulated time");

        root.Controls.Add(statusStrip, 0, 0);

        TableLayoutPanel body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(Theme.SpacingSm)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        TableLayoutPanel leftColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        leftColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

        TableLayoutPanel filterBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Theme.LightBackground,
            Padding = new Padding(0, 6, 0, 6)
        };
        filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
        filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filterBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.TextSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Search name, MAC or location",
            Font = Theme.Body,
            Margin = new Padding(0, 0, Theme.SpacingSm, 0)
        };

        this.ComboCategory = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.Body,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, Theme.SpacingSm, 0)
        };
        this.ComboCategory.Items.Add("All categories");
        Array categories = Enum.GetValues(typeof(SensorCategory));
        for (int i = 0; i < categories.Length; i++)
        {
            this.ComboCategory.Items.Add(DisplayFormat.Category((SensorCategory)categories.GetValue(i)!));
        }
        this.ComboCategory.SelectedIndex = 0;

        this.ComboAlertState = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.Body,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, Theme.SpacingSm, 0)
        };
        this.ComboAlertState.Items.Add("All devices");
        this.ComboAlertState.Items.Add("Any alert");
        this.ComboAlertState.Items.Add("Disconnected");
        this.ComboAlertState.Items.Add("Anomaly");
        this.ComboAlertState.Items.Add("Healthy");
        this.ComboAlertState.SelectedIndex = 0;

        this.LabelResultCount = new Label
        {
            Font = Theme.Caption,
            ForeColor = BodyText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Text = "0 devices"
        };

        filterBar.Controls.Add(this.TextSearch, 0, 0);
        filterBar.Controls.Add(this.ComboCategory, 1, 0);
        filterBar.Controls.Add(this.ComboAlertState, 2, 0);
        filterBar.Controls.Add(this.LabelResultCount, 3, 0);

        leftColumn.Controls.Add(filterBar, 0, 0);

        this.ListDevices = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ShowItemToolTips = true
        };

        // the status must always be visible without scrolling sideways
        this.ListDevices.Columns.Add("Device", 170);
        this.ListDevices.Columns.Add("Status", 95);
        this.ListDevices.Columns.Add("Last value", 100);
        this.ListDevices.Columns.Add("Override", 80);
        this.ListDevices.Columns.Add("MAC", 125);
        ListViewLayout.AttachAutoFit(this.ListDevices, new int[] { 170, 95, 100, 80, 125 }, new double[] { 3, 0, 1, 0, 0 });

        leftColumn.Controls.Add(this.ListDevices, 0, 1);

        Label feedCaption = new Label
        {
            Text = "Live packet feed (newest first, critical packets in red)",
            Font = Theme.BodyStrong,
            ForeColor = Theme.Background,
            Dock = DockStyle.Fill,
            TextAlign = System.Drawing.ContentAlignment.BottomLeft
        };
        leftColumn.Controls.Add(feedCaption, 0, 2);

        this.ListFeed = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ShowItemToolTips = true
        };
        this.ListFeed.Columns.Add("Processed", 70);
        this.ListFeed.Columns.Add("Lane", 75);
        this.ListFeed.Columns.Add("Device", 170);
        this.ListFeed.Columns.Add("Reading", 95);
        this.ListFeed.Columns.Add("Wait ms", 60);
        this.ListFeed.Columns.Add("Note", 90);
        ListViewLayout.AttachAutoFit(this.ListFeed, new int[] { 70, 75, 170, 95, 60, 90 }, new double[] { 0, 0, 1, 0, 0, 2 });

        leftColumn.Controls.Add(this.ListFeed, 0, 3);

        body.Controls.Add(leftColumn, 0, 0);

        this.PanelRightColumn = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(Theme.SpacingSm, 0, Theme.SpacingSm, Theme.SpacingSm),
            BackColor = Theme.LightBackground
        };

        // the command panel has a fixed height so the history list can never collapse again, and the suggestions and the chart share whatever height is left
        TableLayoutPanel rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        rightLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 252F));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

        this.Suggestions = new SuggestedActionsControl { Dock = DockStyle.Fill };
        this.CommandPanel = new CommandPanelControl { Dock = DockStyle.Fill };
        this.Timeline = new TimelineChartControl { Dock = DockStyle.Fill };

        rightLayout.Controls.Add(this.Suggestions, 0, 0);
        rightLayout.Controls.Add(this.CommandPanel, 0, 1);
        rightLayout.Controls.Add(this.Timeline, 0, 2);

        this.PanelRightColumn.Controls.Add(rightLayout);

        body.Controls.Add(this.PanelRightColumn, 1, 0);
        root.Controls.Add(body, 0, 1);

        this.Controls.Add(root);
        this.Controls.Add(this.OfflinePanel);

        this.PollingTimer.Tick += async (s, e) => await this.PollAsync();

        this.SearchDebounceTimer.Tick += async (s, e) =>
        {
            this.SearchDebounceTimer.Stop();
            await this.PollAsync();
        };

        this.SearchLogTimer.Tick += async (s, e) => await this.LogSearchAsync();

        this.TextSearch.TextChanged += (s, e) =>
        {
            this.SearchDebounceTimer.Stop();
            this.SearchDebounceTimer.Start();

            this.SearchLogTimer.Stop();
            this.SearchLogTimer.Start();
        };

        this.ListDevices.SelectedIndexChanged += (s, e) =>
        {
            if (this.ListDevices.SelectedItems.Count == 0)
            {
                return;
            }

            string? mac = this.ListDevices.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(mac) || string.Equals(mac, this.SelectedMac, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            this.SelectedMac = mac;
            if (this.LatestDevicesByMac.TryGetValue(mac, out DeviceStreamDto? device) && device != null)
            {
                this.CommandPanel.SetDevice(device);
                this.Timeline.ShowSensor(device);
                _ = this.Timeline.RefreshAsync(this.ApiClient);
            }
        };

        this.CommandPanel.CommandRequested += async (s, request) => await this.IssueCommandAsync(request);
        this.CommandPanel.UndoRequested += async (s, e) => await this.UndoAsync();
        this.Suggestions.SuggestionChosen += async (s, suggestion) => await this.ApplySuggestionAsync(suggestion);
        this.Suggestions.DeviceRequested += (s, mac) => this.TextSearch.Text = mac;

        this.ComboCategory.SelectedIndexChanged += async (s, e) => await this.PollAsync();
        this.ComboAlertState.SelectedIndexChanged += async (s, e) => await this.PollAsync();

        this.Load += async (s, e) =>
        {
            if (this.IsActive)
            {
                await this.PollAsync();
                this.PollingTimer.Start();
            }
        };

        this.Live.AlertChanged += this.OnLiveAlertChanged;
        this.Live.CommandsChanged += this.OnLiveCommandsChanged;
        this.Live.SuggestionsChanged += this.OnLiveSuggestionsChanged;
        this.Live.StateChanged += this.OnLiveStateChanged;

        this.Disposed += (s, e) =>
        {
            this.Live.AlertChanged -= this.OnLiveAlertChanged;
            this.Live.CommandsChanged -= this.OnLiveCommandsChanged;
            this.Live.SuggestionsChanged -= this.OnLiveSuggestionsChanged;
            this.Live.StateChanged -= this.OnLiveStateChanged;
            this.PollingTimer.Stop();
            this.SearchDebounceTimer.Stop();
            this.SearchLogTimer.Stop();
            this.ToolTipManager.Dispose();
            this.StatusToolTip.Dispose();
        };

    }

    #endregion

    #region Methods

    //------------------------------
    // this method polls the stream endpoints once and skips the call when a previous poll is still running
    private async Task PollAsync()
    {

        // this if statement stops overlapping polls when the api answers slower than the timer ticks
        if (this.IsPolling)
        {
            this.RefreshRequested = true;
            return;
        }

        this.IsPolling = true;
        try
        {
            StreamStatusDto status = await this.ApiClient.GetStreamStatusAsync();
            List<DeviceStreamDto> devices = await this.ApiClient.GetStreamDevicesAsync(this.SelectedCategory(), this.SelectedAlertFilter(), this.TextSearch.Text.Trim());
            List<FeedEntryDto> feed = await this.ApiClient.GetStreamFeedAsync(this.LastFeedSequence, 100);

            this.UpdateStatusStrip(status);
            this.UpdateDeviceList(devices);
            this.AppendFeed(feed);

            CommandHistoryDto history = await this.ApiClient.GetCommandHistoryAsync();
            InsightsResponseDto insights = await this.ApiClient.GetInsightsAsync();
            this.CommandPanel.RenderHistory(history);
            this.Suggestions.Render(insights);

            // this if statement keeps the command panel in step with the latest state of the selected device
            if (this.SelectedMac != null && this.LatestDevicesByMac.TryGetValue(this.SelectedMac, out DeviceStreamDto? selected))
            {
                this.CommandPanel.SetDevice(selected);
                this.Timeline.UpdateDevice(selected);
            }

            await this.Timeline.RefreshAsync(this.ApiClient);

            this.OfflinePanel.Visible = false;
        }
        catch (Exception)
        {
            this.OfflinePanel.Visible = true;
        }
        finally
        {
            this.IsPolling = false;
            // this if statement ensures a filter change during a poll is never lost
            if (this.RefreshRequested)
            {
                this.RefreshRequested = false;
                _ = this.PollAsync();
            }
        }

    }

    //------------------------------
    // this method issues an override command to the API and refreshes the stream
    private async Task IssueCommandAsync(CommandRequestDto request)
    {

        this.CommandPanel.SetBusy(true);
        try
        {
            CommandDto command = await this.ApiClient.IssueCommandAsync(request);
            this.CommandPanel.ShowStatus("Sent: " + command.Label, false);
            await this.PollAsync();
        }
        catch (SmartXApiException ex)
        {
            this.CommandPanel.ShowStatus(ex.Message, true);
            this.ShowMessageBox(ex.Message, "Command rejected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception)
        {
            this.CommandPanel.ShowStatus("Failed to send command: Smart-X API is offline", true);
        }
        finally
        {
            this.CommandPanel.SetBusy(false);
        }

    }

    //------------------------------
    // this method requests an undo of the newest command from the API
    private async Task UndoAsync()
    {

        this.CommandPanel.SetBusy(true);
        try
        {
            CommandDto? command = await this.ApiClient.UndoLastCommandAsync();
            if (command == null)
            {
                this.CommandPanel.ShowStatus("There is no command to undo", true);
            }
            else
            {
                this.CommandPanel.ShowStatus("Undone: " + command.Label, false);
                await this.PollAsync();
            }
        }
        catch (SmartXApiException ex)
        {
            this.CommandPanel.ShowStatus(ex.Message, true);
            this.ShowMessageBox(ex.Message, "Command rejected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception)
        {
            this.CommandPanel.ShowStatus("Failed to undo command: Smart-X API is offline", true);
        }
        finally
        {
            this.CommandPanel.SetBusy(false);
        }

    }

    //------------------------------
    // this method applies an engine suggestion by issuing a command, filtering to a device, or searching
    private async Task ApplySuggestionAsync(SuggestionDto suggestion)
    {

        if (string.Equals(suggestion.Kind, "Command", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrEmpty(suggestion.MacAddress))
            {
                return;
            }

            CommandRequestDto request = new CommandRequestDto
            {
                Label = suggestion.Title
            };
            request.Changes.Add(new CommandChangeRequestDto
            {
                MacAddress = suggestion.MacAddress,
                State = suggestion.ProposedState
            });
            await this.IssueCommandAsync(request);
        }
        else if (string.Equals(suggestion.Kind, "Inspect", StringComparison.OrdinalIgnoreCase))
        {
            this.TextSearch.Text = suggestion.MacAddress ?? string.Empty;
        }
        else if (string.Equals(suggestion.Kind, "Search", StringComparison.OrdinalIgnoreCase))
        {
            this.TextSearch.Text = suggestion.Query ?? string.Empty;
        }

    }

    //------------------------------
    // this method reports a settled search to the action engine once the operator stops typing
    private async Task LogSearchAsync()
    {

        this.SearchLogTimer.Stop();
        string query = this.TextSearch.Text.Trim();

        // this if statement skips short text and repeats so the engine only learns deliberate searches
        if (query.Length < 3 || string.Equals(query, this.LastLoggedSearch, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        this.LastLoggedSearch = query;
        try
        {
            await this.ApiClient.LogSearchAsync(query);
        }
        // this catch ignores logging failures because search must keep working when the engine is unavailable
        catch (Exception)
        {
        }

    }

    //------------------------------
    // this method updates the status strip tiles with current stream statistics
    private void UpdateStatusStrip(StreamStatusDto status)
    {

        // the strip should show where to look before anything is read
        this.LabelStandardQueue.Text = status.StandardQueueDepth.ToString();
        this.LabelStandardQueue.ForeColor = status.StandardQueueDepth > 50 ? Theme.Warning : Theme.TextPrimary;

        this.LabelCriticalQueue.Text = status.CriticalQueueDepth.ToString();
        this.LabelCriticalQueue.ForeColor = status.CriticalQueueDepth > 0 ? Theme.Danger : Theme.TextPrimary;

        this.LabelProcessed.Text = $"{status.StandardProcessed} / {status.CriticalProcessed}";
        this.LabelLastCritical.Text = status.LastCriticalWaitMs.HasValue
            ? $"{status.LastCriticalWaitMs.Value:0.0} ms"
            : "-";

        this.LabelActiveAlerts.Text = status.ActiveAlertCount.ToString();
        this.LabelActiveAlerts.ForeColor = status.ActiveAlertCount > 0 ? Theme.Danger : Theme.TextPrimary;

        this.LabelSuppressed.Text = status.SuppressedDuplicateAlerts.ToString();
        this.LabelSuppressed.ForeColor = status.SuppressedDuplicateAlerts == 0 ? Theme.TextMuted : Theme.TextPrimary;

        bool isLive = status.LastPacketReceivedUtc.HasValue &&
            (DateTime.UtcNow - status.LastPacketReceivedUtc.Value).TotalSeconds <= 10;

        if (isLive)
        {
            this.LabelTraffic.Text = "live";
            this.LabelTraffic.ForeColor = Theme.Success;
            this.ToolTipManager.SetToolTip(this.LabelTraffic, string.Empty);
        }
        else
        {
            this.LabelTraffic.Text = "no traffic";
            this.LabelTraffic.ForeColor = Theme.Warning;
            this.ToolTipManager.SetToolTip(this.LabelTraffic, "Start SmartX.DeviceSimulator to stream live data");
        }

        this.LabelSimTime.Text = status.SimulatedUtc.ToString("HH:mm");

    }

    //------------------------------
    // this method updates the device rows in place and only rebuilds the list when the filtered set changes
    private void UpdateDeviceList(List<DeviceStreamDto> devices)
    {

        HashSet<string> incoming = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < devices.Count; i++)
        {
            incoming.Add(devices[i].MacAddress);
        }

        // this if statement compares the sets so a normal poll only edits cells and keeps scroll and selection
        bool sameSet = incoming.SetEquals(this.DeviceRowsByMac.Keys);
        string? selectedMac = this.ListDevices.SelectedItems.Count > 0 ? (string)this.ListDevices.SelectedItems[0].Tag! : null;

        this.ListDevices.BeginUpdate();
        try
        {
            if (!sameSet)
            {
                this.ListDevices.Items.Clear();
                this.DeviceRowsByMac.Clear();
            }

            this.LatestDevicesByMac.Clear();
            for (int i = 0; i < devices.Count; i++)
            {
                DeviceStreamDto device = devices[i];
                this.LatestDevicesByMac[device.MacAddress] = device;

                // this lookup finds the existing row by MAC in constant time
                if (!this.DeviceRowsByMac.TryGetValue(device.MacAddress, out ListViewItem? row))
                {
                    row = new ListViewItem(new string[5]) { Tag = device.MacAddress };
                    this.ListDevices.Items.Add(row);
                    this.DeviceRowsByMac[device.MacAddress] = row;
                }

                FillDeviceRow(row, device);
            }

            // this if statement restores the operator's selection after a rebuild
            if (!sameSet && selectedMac != null && this.DeviceRowsByMac.TryGetValue(selectedMac, out ListViewItem? selectedRow))
            {
                selectedRow.Selected = true;
            }
        }
        finally
        {
            this.ListDevices.EndUpdate();
        }

        this.LabelResultCount.Text = devices.Count == 1 ? "1 device" : $"{devices.Count} devices";

    }

    //------------------------------
    // this method prepends new feed entries to the packet feed list and trims old entries
    private void AppendFeed(List<FeedEntryDto> feed)
    {

        if (feed == null || feed.Count == 0)
        {
            return;
        }

        this.ListFeed.BeginUpdate();
        try
        {
            for (int i = 0; i < feed.Count; i++)
            {
                FeedEntryDto entry = feed[i];
                if (entry.Sequence > this.LastFeedSequence)
                {
                    this.LastFeedSequence = entry.Sequence;
                }

                string processedTime = entry.ProcessedUtc.ToLocalTime().ToString("HH:mm:ss");
                string lane = string.Equals(entry.Lane, "Critical", StringComparison.OrdinalIgnoreCase) ? "CRITICAL" : "standard";

                string reading;
                if (this.LatestDevicesByMac.TryGetValue(entry.MacAddress, out DeviceStreamDto? dev))
                {
                    reading = DisplayFormat.Reading(dev.ValueKind, entry.Unit, entry.Value);
                }
                else if ((entry.Unit ?? string.Empty).Contains('/'))
                {
                    reading = DisplayFormat.StateText(entry.Unit, entry.Value);
                }
                else
                {
                    reading = $"{entry.Value:0.0} {entry.Unit}".Trim();
                }

                string wait = $"{entry.WaitMs:0.0}";
                string note = entry.AnomalyReason ?? string.Empty;

                ListViewItem item = new ListViewItem(new string[]
                {
                    processedTime,
                    lane,
                    entry.DisplayName,
                    reading,
                    wait,
                    note
                });

                if (!string.IsNullOrEmpty(entry.AnomalyReason))
                {
                    item.ToolTipText = entry.AnomalyReason;
                }

                if (string.Equals(lane, "CRITICAL", StringComparison.OrdinalIgnoreCase))
                {
                    item.ForeColor = Theme.Danger;
                    item.Font = Theme.BodyStrong;
                }

                this.ListFeed.Items.Insert(0, item);
            }

            while (this.ListFeed.Items.Count > 150)
            {
                this.ListFeed.Items.RemoveAt(this.ListFeed.Items.Count - 1);
            }
        }
        finally
        {
            this.ListFeed.EndUpdate();
        }

    }

    //------------------------------
    // this method starts polling when the command stream view becomes active
    public void OnActivated()
    {

        this.IsActive = true;
        if (this.IsHandleCreated)
        {
            this.PollingTimer.Start();
            _ = this.PollAsync();
        }

    }

    //------------------------------
    // this method stops polling while the command stream view is hidden
    public void OnDeactivated()
    {

        this.IsActive = false;
        this.PollingTimer.Stop();
        this.SearchDebounceTimer.Stop();
        this.Timeline.HidePopup();

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method builds a small caption and value tile for the status strip
    // returns the value label so the poll can update it
    private Label AddStatTile(TableLayoutPanel strip, int col, string caption)
    {

        Panel tile = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(Theme.SpacingXs),
            BackColor = Theme.SurfaceRaised
        };

        Label labelCaption = new Label
        {
            Text = caption,
            Font = Theme.Caption,
            ForeColor = Theme.TextMuted,
            Dock = DockStyle.Top,
            Height = 20,
            AutoEllipsis = true
        };
        this.StatusToolTip.SetToolTip(labelCaption, caption);

        Label labelValue = new Label
        {
            Text = "-",
            Font = Theme.Heading3,
            ForeColor = Theme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };

        tile.Controls.Add(labelValue);
        tile.Controls.Add(labelCaption);
        strip.Controls.Add(tile, col, 0);

        return labelValue;

    }

    //------------------------------
    // this helper method fills the cells of a device row
    private static void FillDeviceRow(ListViewItem row, DeviceStreamDto device)
    {

        string name = device.DisplayName;
        string mac = device.MacAddress;
        string reading = DisplayFormat.Reading(device.ValueKind, device.Unit, device.LastValue);
        string overrideText = device.IsActuator
            ? DisplayFormat.StateText(device.Unit, device.OverrideState)
            : "-";

        string statusText;
        Color statusBack;
        string? tooltipText = null;

        if (device.HasDisconnectAlert)
        {
            statusText = "Offline";
            statusBack = RowOffline;
        }
        else if (device.HasAnomalyAlert)
        {
            statusText = "Out of range";
            statusBack = RowAnomaly;
            tooltipText = device.LastAnomalyReason;
        }
        else if (device.IsActuator && device.OverrideState.HasValue)
        {
            statusText = "Overridden";
            statusBack = RowOverride;
        }
        else if (!device.LastSeenUtc.HasValue)
        {
            statusText = "Never reported";
            statusBack = SystemColors.Window;
        }
        else
        {
            statusText = "OK";
            statusBack = SystemColors.Window;
        }

        row.UseItemStyleForSubItems = true;
        row.BackColor = statusBack;
        row.SubItems[0].Text = name;
        row.SubItems[1].Text = statusText;
        row.SubItems[2].Text = reading;
        row.SubItems[3].Text = overrideText;
        row.SubItems[4].Text = mac;

        if (tooltipText != null)
        {
            row.ToolTipText = tooltipText;
        }
        else
        {
            row.ToolTipText = $"{DisplayFormat.Category(device.Category)} at {device.LocationPath}";
        }

    }

    //------------------------------
    // this helper method extracts the selected category filter enum value
    // returns null when All categories is selected
    private int? SelectedCategory()
    {

        int idx = this.ComboCategory.SelectedIndex;
        if (idx <= 0)
        {
            return null;
        }

        Array values = Enum.GetValues(typeof(SensorCategory));
        if (idx - 1 < values.Length)
        {
            return (int)values.GetValue(idx - 1)!;
        }

        return null;

    }

    //------------------------------
    // this helper method maps the alert dropdown selection to the API filter keyword
    // returns null for All devices or the keyword
    private string? SelectedAlertFilter()
    {

        switch (this.ComboAlertState.SelectedIndex)
        {
            case 1:
                return "any";

            case 2:
                return "disconnected";

            case 3:
                return "anomaly";

            case 4:
                return "healthy";

            default:
                return null;
        }

    }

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
    // this method filters the device list to the given mac address when a toast is clicked
    public void FocusDevice(string macAddress)
    {

        this.TextSearch.Text = macAddress;

    }

    //------------------------------
    // this helper method refreshes the view immediately when push announces a change
    private void RequestPushRefresh()
    {

        if (this.IsActive)
        {
            _ = this.PollAsync();
        }

    }

    //------------------------------
    // this helper method handles a pushed alert change event
    private void OnLiveAlertChanged(object? sender, LiveAlertDto alert)
    {

        this.RequestPushRefresh();

    }

    //------------------------------
    // this helper method handles a pushed command or undo event
    private void OnLiveCommandsChanged(object? sender, CommandsChangedDto change)
    {

        this.RequestPushRefresh();

    }

    //------------------------------
    // this helper method renders pushed suggestion updates while the page is active
    private void OnLiveSuggestionsChanged(object? sender, InsightsResponseDto insights)
    {

        if (this.IsActive)
        {
            this.Suggestions.Render(insights);
        }

    }

    //------------------------------
    // this helper method adjusts the polling interval based on whether signalr push is connected
    private void OnLiveStateChanged(object? sender, LiveConnectionState state)
    {

        // push carries the urgent changes, polling becomes the slow safety net and speeds up again when push is lost
        this.PollingTimer.Interval = state == LiveConnectionState.Connected ? 5000 : 1500;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
