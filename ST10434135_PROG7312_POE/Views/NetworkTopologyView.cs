namespace SmartX.Interface.Views;

using System.Drawing;
using System.Windows.Forms;
using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using Theme = SmartX.Interface.Theme.Theme;

/// <summary>
/// pillar 3 dashboard visualising the Warehouse East mesh topology and breadth first reachability
/// </summary>
public class NetworkTopologyView : UserControl, IActivatableView
{
    #region Fields

    private static readonly Color RowOffline = Color.FromArgb(254, 226, 226);
    private static readonly Color RowWarning = Color.FromArgb(254, 243, 199);

    private readonly SmartXApiClient ApiClient;
    private readonly LiveUpdatesClient Live;
    private readonly System.Windows.Forms.Timer PollingTimer;
    private readonly ToolTip StatusToolTip;
    private readonly Panel OfflinePanel;
    private readonly Label LabelNodes;
    private readonly Label LabelOnline;
    private readonly Label LabelDown;
    private readonly Label LabelIsolated;
    private readonly Label LabelArticulation;
    private readonly Label LabelTreeEnergy;
    private readonly Label LabelPrimKruskal;
    private readonly Label LabelUpdated;
    private readonly MeshCanvasControl Canvas;
    private readonly ListView ListReachability;
    private readonly Panel PanelRightColumn;
    private readonly RouteTrackerControl RouteTracker;
    private readonly HistoryLogControl HistoryLog;
    private bool IsActive;
    private bool IsPolling;
    private bool RefreshRequested;
    private bool SuppressListSelection;
    private int LastVersion;
    private string? SelectedNodeId;

    #endregion

    public event EventHandler<string>? NodeSelected;

    #region Constructors

    // initialises a new instance of NetworkTopologyView configuring the status strip, mesh canvas and reachability list
    public NetworkTopologyView(SmartXApiClient apiClient, LiveUpdatesClient live)
    {
        this.ApiClient = apiClient;
        this.Live = live;
        this.StatusToolTip = new ToolTip();

        this.AutoScaleMode = AutoScaleMode.Dpi;
        this.Dock = DockStyle.Fill;
        this.BackColor = Theme.LightBackground;

        this.PollingTimer = new System.Windows.Forms.Timer
        {
            Interval = this.Live.State == LiveConnectionState.Connected ? 5000 : 2000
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

        this.LabelNodes = this.AddStatTile(statusStrip, 0, "Mesh nodes");
        this.LabelOnline = this.AddStatTile(statusStrip, 1, "Online");
        this.LabelDown = this.AddStatTile(statusStrip, 2, "Down");
        this.LabelIsolated = this.AddStatTile(statusStrip, 3, "Isolated");
        this.LabelArticulation = this.AddStatTile(statusStrip, 4, "Single points of failure");
        this.LabelTreeEnergy = this.AddStatTile(statusStrip, 5, "Routing tree energy");
        this.LabelPrimKruskal = this.AddStatTile(statusStrip, 6, "Prim vs Kruskal");
        this.LabelUpdated = this.AddStatTile(statusStrip, 7, "Topology updated");

        root.Controls.Add(statusStrip, 0, 0);

        TableLayoutPanel body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(Theme.SpacingSm)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        TableLayoutPanel leftColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5
        };
        leftColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 64F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 36F));

        Panel canvasHeader = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.LightBackground
        };

        Label labelMeshTitle = new Label
        {
            Text = "WAREHOUSE EAST MESH",
            Font = Theme.BodyStrong,
            ForeColor = Theme.Background,
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        CheckBox checkAllLinks = new CheckBox
        {
            Text = "All links",
            Font = Theme.Caption,
            ForeColor = Theme.Background,
            Checked = true,
            AutoSize = true,
            Dock = DockStyle.Right,
            Padding = new Padding(Theme.SpacingSm, 4, 0, 0)
        };

        CheckBox checkRoutingTree = new CheckBox
        {
            Text = "Routing tree",
            Font = Theme.Caption,
            ForeColor = Theme.Background,
            Checked = true,
            AutoSize = true,
            Dock = DockStyle.Right,
            Padding = new Padding(Theme.SpacingSm, 4, 0, 0)
        };

        canvasHeader.Controls.Add(labelMeshTitle);
        canvasHeader.Controls.Add(checkAllLinks);
        canvasHeader.Controls.Add(checkRoutingTree);
        leftColumn.Controls.Add(canvasHeader, 0, 0);

        this.Canvas = new MeshCanvasControl
        {
            Dock = DockStyle.Fill
        };
        leftColumn.Controls.Add(this.Canvas, 0, 1);

        checkAllLinks.CheckedChanged += (s, e) => this.Canvas.ShowAllLinks = checkAllLinks.Checked;
        checkRoutingTree.CheckedChanged += (s, e) => this.Canvas.ShowRoutingTree = checkRoutingTree.Checked;

        FlowLayoutPanel legend = this.BuildLegend();
        leftColumn.Controls.Add(legend, 0, 2);

        Label labelReachability = new Label
        {
            Text = "REACHABILITY FROM THE GATEWAY (BREADTH FIRST)",
            Font = Theme.BodyStrong,
            ForeColor = Theme.Background,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };
        leftColumn.Controls.Add(labelReachability, 0, 3);

        this.ListReachability = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ShowItemToolTips = true
        };
        this.ListReachability.Columns.Add("Hop", 44);
        this.ListReachability.Columns.Add("Node", 170);
        this.ListReachability.Columns.Add("Kind", 70);
        this.ListReachability.Columns.Add("Status", 80);
        this.ListReachability.Columns.Add("Next hop", 150);
        this.ListReachability.Columns.Add("Route energy", 100);
        ListViewLayout.AttachAutoFit(this.ListReachability, new int[] { 44, 170, 70, 80, 150, 100 }, new double[] { 0, 3, 0, 0, 2, 1 });
        leftColumn.Controls.Add(this.ListReachability, 0, 4);

        this.PanelRightColumn = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.LightBackground,
            Padding = new Padding(Theme.SpacingSm, 0, 0, 0)
        };

        this.RouteTracker = new RouteTrackerControl(this.ApiClient)
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, Theme.SpacingSm)
        };
        this.HistoryLog = new HistoryLogControl(this.ApiClient)
        {
            Dock = DockStyle.Fill
        };

        TableLayoutPanel rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        rightLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));
        rightLayout.Controls.Add(this.RouteTracker, 0, 0);
        rightLayout.Controls.Add(this.HistoryLog, 0, 1);

        this.PanelRightColumn.Controls.Add(rightLayout);

        body.Controls.Add(leftColumn, 0, 0);
        body.Controls.Add(this.PanelRightColumn, 1, 0);
        root.Controls.Add(body, 0, 1);

        this.Controls.Add(root);
        this.Controls.Add(this.OfflinePanel);

        this.Canvas.NodeSelected += (s, nodeId) => this.HandleNodeSelection(nodeId, true);
        this.RouteTracker.RouteTracked += (s, route) => this.HandleRouteTracked(route);
        this.ListReachability.SelectedIndexChanged += (s, e) =>
        {
            if (this.SuppressListSelection || this.ListReachability.SelectedItems.Count == 0)
            {
                return;
            }

            if (this.ListReachability.SelectedItems[0].Tag is string nodeId)
            {
                this.HandleNodeSelection(nodeId, false);
            }
        };

        this.PollingTimer.Tick += async (s, e) =>
        {
            if (this.IsActive)
            {
                await this.PollAsync();
            }
        };

        this.Live.TopologyChanged += this.OnLiveTopologyChanged;
        this.Live.AlertChanged += this.OnLiveAlertChanged;
        this.Live.StateChanged += this.OnLiveStateChanged;

        this.Disposed += (s, e) =>
        {
            this.Live.TopologyChanged -= this.OnLiveTopologyChanged;
            this.Live.AlertChanged -= this.OnLiveAlertChanged;
            this.Live.StateChanged -= this.OnLiveStateChanged;
            this.PollingTimer.Stop();
            this.PollingTimer.Dispose();
            this.StatusToolTip.Dispose();
        };
    }

    #endregion

    #region Methods

    //------------------------------
    // this method starts polling when the network topology view becomes active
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
    // this method stops polling while the network topology view is hidden
    public void OnDeactivated()
    {

        this.IsActive = false;
        this.PollingTimer.Stop();

    }

    //------------------------------
    // this method fetches the live mesh topology once and skips overlapping calls
    // returns a task that completes once the view is updated
    private async Task PollAsync()
    {

        // this if statement prevents overlapping polls when the api responds slower than the timer
        if (this.IsPolling)
        {
            this.RefreshRequested = true;
            return;
        }

        this.IsPolling = true;
        try
        {
            TopologyDto topology = await this.ApiClient.GetTopologyAsync();
            bool versionChanged = topology.Version != this.LastVersion;
            this.LastVersion = topology.Version;
            this.Canvas.SetTopology(topology);
            this.UpdateStatusStrip(topology);
            this.UpdateReachabilityList(topology);
            this.RouteTracker.SetSuggestions(topology.Nodes);
            this.HistoryLog.SetSensors(topology.Nodes);

            // an outage can change the tracked route, so it is re-tracked when the topology version changes
            if (versionChanged)
            {
                _ = this.RouteTracker.RefreshAsync();
            }

            this.OfflinePanel.Visible = false;
        }
        catch (Exception)
        {
            this.OfflinePanel.Visible = true;
        }
        finally
        {
            this.IsPolling = false;
            if (this.RefreshRequested && this.IsActive)
            {
                this.RefreshRequested = false;
                _ = this.PollAsync();
            }
            else
            {
                this.RefreshRequested = false;
            }
        }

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
    // this helper method builds the compact colour legend beneath the mesh canvas
    private FlowLayoutPanel BuildLegend()
    {

        FlowLayoutPanel legend = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Theme.LightBackground,
            Padding = new Padding(0, 4, 0, 0)
        };

        this.AddLegendItem(legend, Theme.Success, "online");
        this.AddLegendItem(legend, Theme.Warning, "anomaly");
        this.AddLegendItem(legend, Theme.Warning, "isolated");
        this.AddLegendItem(legend, Theme.Danger, "down");
        this.AddLegendItem(legend, Color.White, "single point of failure");
        this.AddLegendItem(legend, Color.FromArgb(59, 130, 246), "routing tree");
        this.AddLegendItem(legend, Color.FromArgb(245, 158, 11), "selected route");

        return legend;

    }

    //------------------------------
    // this helper method adds one coloured swatch and caption to the legend bar
    private void AddLegendItem(FlowLayoutPanel legend, Color swatchColour, string text)
    {

        Panel swatch = new Panel
        {
            Size = new Size(10, 10),
            BackColor = swatchColour,
            Margin = new Padding(0, 4, 4, 0)
        };

        Label label = new Label
        {
            Text = text,
            Font = Theme.Caption,
            ForeColor = Theme.Background,
            AutoSize = true,
            Margin = new Padding(0, 2, 12, 0)
        };

        legend.Controls.Add(swatch);
        legend.Controls.Add(label);

    }

    //------------------------------
    // this helper method updates the eight status strip tiles from the latest topology snapshot
    private void UpdateStatusStrip(TopologyDto topology)
    {

        int onlineCount = 0;
        for (int i = 0; i < topology.Nodes.Count; i++)
        {
            if (string.Equals(topology.Nodes[i].Status, "online", StringComparison.OrdinalIgnoreCase))
            {
                onlineCount++;
            }
        }

        this.LabelNodes.Text = topology.Nodes.Count.ToString();
        this.LabelOnline.Text = onlineCount.ToString();

        this.LabelDown.Text = topology.DownIds.Count.ToString();
        this.LabelDown.ForeColor = topology.DownIds.Count > 0 ? Theme.Danger : Theme.TextPrimary;

        this.LabelIsolated.Text = topology.IsolatedIds.Count.ToString();
        this.LabelIsolated.ForeColor = topology.IsolatedIds.Count > 0 ? Theme.Warning : Theme.TextPrimary;

        this.LabelArticulation.Text = topology.ArticulationIds.Count.ToString();
        this.LabelArticulation.ForeColor = topology.ArticulationIds.Count > 0 ? Theme.Warning : Theme.TextPrimary;

        this.LabelTreeEnergy.Text = $"{topology.MstTotalMicrojoules:0} uJ";

        this.LabelPrimKruskal.Text = topology.TotalsMatch ? "match" : "mismatch";
        this.LabelPrimKruskal.ForeColor = topology.TotalsMatch ? Theme.Success : Theme.Danger;

        this.LabelUpdated.Text = topology.GeneratedUtc.ToLocalTime().ToString("HH:mm:ss");
        this.StatusToolTip.SetToolTip(this.LabelUpdated, $"version {topology.Version}, computed in {topology.ComputeMicroseconds:0} us");

    }

    //------------------------------
    // this helper method populates the reachability list in breadth-first order from the gateway
    private void UpdateReachabilityList(TopologyDto topology)
    {

        Dictionary<string, string> namesById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < topology.Nodes.Count; i++)
        {
            namesById[topology.Nodes[i].Id] = topology.Nodes[i].DisplayName;
        }

        List<MeshNodeDto> sorted = new List<MeshNodeDto>(topology.Nodes);
        sorted.Sort((a, b) =>
        {
            int rankA = GetStatusSortRank(a.Status);
            int rankB = GetStatusSortRank(b.Status);
            int rankCompare = rankA.CompareTo(rankB);
            if (rankCompare != 0)
            {
                return rankCompare;
            }

            int hopA = a.HopCount ?? int.MaxValue;
            int hopB = b.HopCount ?? int.MaxValue;
            int hopCompare = hopA.CompareTo(hopB);
            if (hopCompare != 0)
            {
                return hopCompare;
            }

            return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
        });

        this.SuppressListSelection = true;
        this.ListReachability.BeginUpdate();
        try
        {
            this.ListReachability.Items.Clear();

            for (int i = 0; i < sorted.Count; i++)
            {
                MeshNodeDto node = sorted[i];
                string hopText = node.HopCount.HasValue ? node.HopCount.Value.ToString() : "-";
                string nextHopText = "-";
                if (!string.IsNullOrEmpty(node.NextHopId) && namesById.TryGetValue(node.NextHopId, out string? nextName))
                {
                    nextHopText = nextName;
                }
                string energyText = node.RouteCostMicrojoules.HasValue
                    ? $"{node.RouteCostMicrojoules.Value:0.0} uJ"
                    : "-";

                ListViewItem row = new ListViewItem(hopText);
                row.SubItems.Add(node.DisplayName);
                row.SubItems.Add(node.Kind.ToString());
                row.SubItems.Add(node.Status);
                row.SubItems.Add(nextHopText);
                row.SubItems.Add(energyText);
                row.Tag = node.Id;
                row.UseItemStyleForSubItems = true;

                if (string.Equals(node.Status, "down", StringComparison.OrdinalIgnoreCase))
                {
                    row.BackColor = RowOffline;
                }
                else if (string.Equals(node.Status, "isolated", StringComparison.OrdinalIgnoreCase) || node.HasAnomalyAlert)
                {
                    row.BackColor = RowWarning;
                }
                else
                {
                    row.BackColor = SystemColors.Window;
                }

                row.ToolTipText = $"{node.Id} at {node.LocationName}";
                if (string.Equals(node.Id, this.SelectedNodeId, StringComparison.OrdinalIgnoreCase))
                {
                    row.Selected = true;
                }

                this.ListReachability.Items.Add(row);
            }
        }
        finally
        {
            this.ListReachability.EndUpdate();
            this.SuppressListSelection = false;
        }

    }

    //------------------------------
    // this helper method orders online nodes before isolated and down nodes
    private static int GetStatusSortRank(string status)
    {

        if (string.Equals(status, "online", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (string.Equals(status, "isolated", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return 2;

    }

    //------------------------------
    // this helper method synchronises selection between the canvas and reachability list and raises NodeSelected
    private void HandleNodeSelection(string nodeId, bool fromCanvas)
    {

        this.SelectedNodeId = nodeId;

        if (fromCanvas)
        {
            this.SelectReachabilityRow(nodeId);
        }
        else
        {
            this.Canvas.SelectNode(nodeId);
        }

        _ = this.RouteTracker.TrackAsync(nodeId);
        _ = this.HistoryLog.SelectByNodeIdAsync(nodeId);
        this.NodeSelected?.Invoke(this, nodeId);

    }

    //------------------------------
    // this helper method highlights the tracked routing tree and shortest path on the mesh canvas
    private void HandleRouteTracked(RouteDto route)
    {

        this.SelectedNodeId = route.NodeId;
        this.Canvas.SelectNode(route.NodeId);
        this.SelectReachabilityRow(route.NodeId);

        List<string> mstIds = ExtractRouteIds(route.MstRoute);
        List<string> shortestIds = ExtractRouteIds(route.ShortestRoute);
        bool differs = shortestIds.Count > 0 && !mstIds.SequenceEqual(shortestIds, StringComparer.OrdinalIgnoreCase);

        this.Canvas.SetHighlightedRoutes(mstIds, differs ? shortestIds : Array.Empty<string>());

    }

    //------------------------------
    // this helper method turns a route's hop list into an ordered list of node ids
    private static List<string> ExtractRouteIds(RouteDetailDto detail)
    {

        List<string> ids = new List<string>();
        if (!detail.Found || detail.Hops.Count == 0)
        {
            return ids;
        }

        for (int i = 0; i < detail.Hops.Count; i++)
        {
            ids.Add(detail.Hops[i].FromId);
        }
        ids.Add(detail.Hops[detail.Hops.Count - 1].ToId);
        return ids;

    }

    //------------------------------
    // this helper method selects the reachability row matching nodeId without re-triggering selection events
    private void SelectReachabilityRow(string nodeId)
    {

        this.SuppressListSelection = true;
        try
        {
            for (int i = 0; i < this.ListReachability.Items.Count; i++)
            {
                ListViewItem item = this.ListReachability.Items[i];
                bool match = item.Tag is string id && string.Equals(id, nodeId, StringComparison.OrdinalIgnoreCase);
                item.Selected = match;
                if (match)
                {
                    item.EnsureVisible();
                }
            }
        }
        finally
        {
            this.SuppressListSelection = false;
        }

    }

    //------------------------------
    // this helper method refreshes the topology view when a topology change is pushed
    private void OnLiveTopologyChanged(object? sender, TopologyChangedDto change)
    {

        if (this.IsActive)
        {
            _ = this.PollAsync();
        }

    }

    //------------------------------
    // this helper method refreshes the topology view when an alert change is pushed
    private void OnLiveAlertChanged(object? sender, LiveAlertDto alert)
    {

        if (this.IsActive)
        {
            _ = this.PollAsync();
        }

    }

    //------------------------------
    // this helper method adjusts the polling interval based on whether signalr push is connected
    private void OnLiveStateChanged(object? sender, LiveConnectionState state)
    {

        this.PollingTimer.Interval = state == LiveConnectionState.Connected ? 5000 : 2000;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

