namespace SmartX.Interface.Views;

using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using SmartX.Interface.Contracts;
using SmartX.Interface.Services;
using Theme = SmartX.Interface.Theme.Theme;

/// <summary>
/// allows operators to search and track a node's routing tree path and shortest path to the gateway
/// </summary>
public class RouteTrackerControl : UserControl
{
    #region Fields

    private static readonly Color BodyText = Color.FromArgb(71, 85, 105);

    private readonly SmartXApiClient ApiClient;
    private readonly TextBox TextQuery;
    private readonly Button ButtonTrack;
    private readonly Label LabelNode;
    private readonly Label LabelMessage;
    private readonly ListView ListHops;
    private readonly Label LabelComparison;
    private string? LastQuery;

    #endregion

    public event EventHandler<RouteDto>? RouteTracked;

    #region Constructors

    // initialises a new instance of RouteTrackerControl configuring the search row, hop list and comparison summary
    public RouteTrackerControl(SmartXApiClient apiClient)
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));

        Label header = new Label
        {
            Text = "ROUTE TRACKER",
            Font = Theme.BodyStrong,
            ForeColor = Theme.Background,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };
        root.Controls.Add(header, 0, 0);

        TableLayoutPanel searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = new Padding(0, 3, 0, 3)
        };
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
        searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        this.TextQuery = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "MAC address, sensor id or name",
            Font = Theme.Body,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.CustomSource,
            Margin = new Padding(0, 0, Theme.SpacingSm, 0)
        };

        this.ButtonTrack = new Button
        {
            Text = "Track",
            Font = Theme.BodyStrong,
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.Accent,
            FlatStyle = FlatStyle.Flat,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        this.ButtonTrack.FlatAppearance.BorderSize = 0;

        searchRow.Controls.Add(this.TextQuery, 0, 0);
        searchRow.Controls.Add(this.ButtonTrack, 1, 0);
        root.Controls.Add(searchRow, 0, 1);

        this.LabelNode = new Label
        {
            Text = "No node tracked",
            Font = Theme.Heading3,
            ForeColor = Theme.Background,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(this.LabelNode, 0, 2);

        this.LabelMessage = new Label
        {
            Text = "Click a node on the mesh or search above.",
            Font = Theme.Caption,
            ForeColor = BodyText,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.TopLeft
        };
        root.Controls.Add(this.LabelMessage, 0, 3);

        this.ListHops = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            Dock = DockStyle.Fill,
            Font = Theme.Body
        };
        this.ListHops.Columns.Add("Hop", 40);
        this.ListHops.Columns.Add("From", 120);
        this.ListHops.Columns.Add("To", 120);
        this.ListHops.Columns.Add("Distance", 70);
        this.ListHops.Columns.Add("Quality", 60);
        this.ListHops.Columns.Add("Energy", 80);
        ListViewLayout.AttachAutoFit(this.ListHops, new int[] { 40, 120, 120, 70, 60, 80 }, new double[] { 0, 1, 1, 0, 0, 0 });
        root.Controls.Add(this.ListHops, 0, 4);

        this.LabelComparison = new Label
        {
            Text = string.Empty,
            Font = Theme.Caption,
            ForeColor = BodyText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft
        };
        root.Controls.Add(this.LabelComparison, 0, 5);

        this.Controls.Add(root);

        this.ButtonTrack.Click += async (s, e) => await this.TrackAsync(this.TextQuery.Text);
        this.TextQuery.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await this.TrackAsync(this.TextQuery.Text);
            }
        };
    }

    #endregion

    #region Methods

    //------------------------------
    // this method fills the autocomplete list with node names and MAC addresses from the latest topology
    public void SetSuggestions(IEnumerable<MeshNodeDto> nodes)
    {

        AutoCompleteStringCollection suggestions = new AutoCompleteStringCollection();
        foreach (MeshNodeDto node in nodes)
        {
            if (!string.IsNullOrWhiteSpace(node.DisplayName))
            {
                suggestions.Add(node.DisplayName);
            }
            if (!string.IsNullOrWhiteSpace(node.Id))
            {
                suggestions.Add(node.Id);
            }
        }

        this.TextQuery.AutoCompleteCustomSource = suggestions;

    }

    //------------------------------
    // this method tracks a node by MAC, id or name and shows its route, used by the button and by canvas clicks
    // returns a task that completes when the route is shown
    public async Task TrackAsync(string query)
    {

        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        string trimmed = query.Trim();
        this.ButtonTrack.Enabled = false;
        try
        {
            RouteDto? route = await this.ApiClient.GetRouteAsync(trimmed);
            if (route == null || !route.NodeFound)
            {
                this.LabelNode.Text = "No match";
                this.LabelMessage.Text = "No mesh node matches that MAC address, id or name";
                this.LabelMessage.ForeColor = Theme.Danger;
                this.ListHops.Items.Clear();
                this.LabelComparison.Text = string.Empty;
                return;
            }

            this.LastQuery = trimmed;
            this.TextQuery.Text = trimmed;
            this.LabelNode.Text = $"{route.DisplayName}  ({route.NodeId})";
            this.LabelMessage.Text = route.Message;

            if (string.Equals(route.Status, "down", StringComparison.OrdinalIgnoreCase))
            {
                this.LabelMessage.ForeColor = Theme.Danger;
            }
            else if (string.Equals(route.Status, "isolated", StringComparison.OrdinalIgnoreCase) || route.Rerouted)
            {
                this.LabelMessage.ForeColor = Theme.Warning;
            }
            else
            {
                this.LabelMessage.ForeColor = BodyText;
            }

            this.FillHops(route);
            this.UpdateComparison(route);
            this.RouteTracked?.Invoke(this, route);
        }
        catch (Exception)
        {
            this.LabelMessage.Text = "The gateway did not answer, try again";
            this.LabelMessage.ForeColor = Theme.Danger;
        }
        finally
        {
            this.ButtonTrack.Enabled = true;
        }

    }

    //------------------------------
    // this method re-runs the last tracked query when the topology version changes
    // returns a task that completes when the refreshed route is shown
    public async Task RefreshAsync()
    {

        if (!string.IsNullOrWhiteSpace(this.LastQuery))
        {
            await this.TrackAsync(this.LastQuery);
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method fills the hop list from the tracked routing tree route
    private void FillHops(RouteDto route)
    {

        this.ListHops.BeginUpdate();
        try
        {
            this.ListHops.Items.Clear();
            if (!route.MstRoute.Found)
            {
                ListViewItem empty = new ListViewItem("-");
                empty.SubItems.Add("no live route");
                empty.SubItems.Add("-");
                empty.SubItems.Add("-");
                empty.SubItems.Add("-");
                empty.SubItems.Add("-");
                empty.ForeColor = BodyText;
                this.ListHops.Items.Add(empty);
                return;
            }

            for (int i = 0; i < route.MstRoute.Hops.Count; i++)
            {
                RouteHopDto hop = route.MstRoute.Hops[i];
                ListViewItem row = new ListViewItem((i + 1).ToString(CultureInfo.InvariantCulture));
                row.SubItems.Add(hop.FromName);
                row.SubItems.Add(hop.ToName);
                row.SubItems.Add($"{hop.DistanceMetres.ToString("0.0", CultureInfo.InvariantCulture)} m");
                row.SubItems.Add($"{(hop.LinkQuality * 100.0).ToString("0", CultureInfo.InvariantCulture)}%");
                row.SubItems.Add($"{hop.CostMicrojoules.ToString("0.0", CultureInfo.InvariantCulture)} uJ");
                this.ListHops.Items.Add(row);
            }
        }
        finally
        {
            this.ListHops.EndUpdate();
        }

    }

    //------------------------------
    // this helper method updates the comparison summary between the routing tree path and Dijkstra's shortest path
    private void UpdateComparison(RouteDto route)
    {

        if (!route.MstRoute.Found || !route.ShortestRoute.Found)
        {
            this.LabelComparison.Text = string.Empty;
            return;
        }

        if (route.ShortestRoute.TotalMicrojoules < route.MstRoute.TotalMicrojoules - 0.05)
        {
            double difference = route.MstRoute.TotalMicrojoules - route.ShortestRoute.TotalMicrojoules;
            this.LabelComparison.Text =
                $"Shortest path (Dijkstra): {route.ShortestRoute.HopCount} hops, {route.ShortestRoute.TotalMicrojoules.ToString("0.0", CultureInfo.InvariantCulture)} uJ. The routing tree route costs {difference.ToString("0.0", CultureInfo.InvariantCulture)} uJ more for this node but keeps the whole mesh's energy lowest.";
        }
        else
        {
            this.LabelComparison.Text =
                $"The routing tree route is also the shortest path for this node ({route.MstRoute.TotalMicrojoules.ToString("0.0", CultureInfo.InvariantCulture)} uJ).";
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\

