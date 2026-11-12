namespace SmartX.Interface.Views;

using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SmartX.Interface.Contracts;
using Theme = SmartX.Interface.Theme.Theme;

/// <summary>
/// dark-card GDI+ canvas rendering the Warehouse East floor plan, mesh links, routing tree and node states
/// </summary>
public class MeshCanvasControl : Control
{
    #region Fields

    private static readonly Color CardBack = Color.FromArgb(18, 22, 30);
    private static readonly Color ZoneFill = Color.FromArgb(26, 32, 44);
    private static readonly Color GridLine = Color.FromArgb(51, 65, 85);
    private static readonly Color MutedLabel = Color.FromArgb(148, 163, 184);
    private static readonly Color BrightLabel = Color.FromArgb(203, 213, 225);
    private static readonly Color DeadLink = Color.FromArgb(127, 29, 29);
    private static readonly Color MstBlue = Color.FromArgb(59, 130, 246);
    private static readonly Color RouteAmber = Color.FromArgb(245, 158, 11);
    private static readonly Color CompareViolet = Color.FromArgb(167, 139, 250);

    private readonly ToolTip NodeToolTip;
    private readonly Dictionary<string, MeshNodeDto> NodesById = new Dictionary<string, MeshNodeDto>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> HighlightedRoute = new List<string>();
    private readonly List<string> ComparisonRoute = new List<string>();
    private TopologyDto? Topology;
    private string? SelectedId;
    private string? HoverId;
    private bool ShowAllLinksValue = true;
    private bool ShowRoutingTreeValue = true;

    #endregion

    #region Properties

    // toggles all radio links on the canvas
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowAllLinks
    {
        get
        {
            return this.ShowAllLinksValue;
        }
        set
        {
            this.ShowAllLinksValue = value;
            this.Invalidate();
        }
    }

    // toggles the Prim routing tree links on the canvas
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowRoutingTree
    {
        get
        {
            return this.ShowRoutingTreeValue;
        }
        set
        {
            this.ShowRoutingTreeValue = value;
            this.Invalidate();
        }
    }

    #endregion

    public event EventHandler<string>? NodeSelected;

    #region Constructors

    // initialises a new instance of MeshCanvasControl with double buffering and hover tooltip
    public MeshCanvasControl()
    {
        this.DoubleBuffered = true;
        this.ResizeRedraw = true;
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        this.BackColor = CardBack;
        this.NodeToolTip = new ToolTip();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method replaces the drawn topology and keeps the selection when the node still exists
    public void SetTopology(TopologyDto topology)
    {

        this.Topology = topology;
        this.NodesById.Clear();
        for (int i = 0; i < topology.Nodes.Count; i++)
        {
            MeshNodeDto node = topology.Nodes[i];
            this.NodesById[node.Id] = node;
        }

        if (this.SelectedId != null && !this.NodesById.ContainsKey(this.SelectedId))
        {
            this.SelectedId = null;
        }

        if (this.HoverId != null && !this.NodesById.ContainsKey(this.HoverId))
        {
            this.HoverId = null;
        }

        this.Invalidate();

    }

    //------------------------------
    // this method highlights a route from a node to the gateway, and optionally a second route for comparison
    public void SetHighlightedRoutes(IReadOnlyList<string> route, IReadOnlyList<string> comparison)
    {

        this.HighlightedRoute.Clear();
        if (route != null)
        {
            this.HighlightedRoute.AddRange(route);
        }

        this.ComparisonRoute.Clear();
        if (comparison != null)
        {
            this.ComparisonRoute.AddRange(comparison);
        }

        this.Invalidate();

    }

    //------------------------------
    // this method selects a node by id without raising NodeSelected
    public void SelectNode(string? nodeId)
    {

        this.SelectedId = nodeId;
        this.Invalidate();

    }

    //------------------------------
    // this method paints the floor plan zones, links, routing tree, highlighted routes, nodes and labels
    protected override void OnPaint(PaintEventArgs e)
    {

        base.OnPaint(e);

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (this.Topology == null)
        {
            this.DrawEmptyState(g);
            return;
        }

        (float scale, PointF origin) = this.GetTransform();

        this.DrawZones(g, this.Topology, scale, origin);

        if (this.ShowAllLinksValue)
        {
            this.DrawLinks(g, this.Topology, scale, origin);
        }

        if (this.ShowRoutingTreeValue)
        {
            this.DrawRoutingTree(g, this.Topology, scale, origin);
        }

        if (this.ComparisonRoute.Count >= 2)
        {
            this.DrawComparisonRoute(g, scale, origin);
        }

        if (this.HighlightedRoute.Count >= 2)
        {
            this.DrawHighlightedRoute(g, scale, origin);
        }

        this.DrawNodes(g, this.Topology, scale, origin);
        this.DrawLabels(g, this.Topology, scale, origin);

    }

    //------------------------------
    // this method tracks hover over mesh nodes and shows route details in the tooltip
    protected override void OnMouseMove(MouseEventArgs e)
    {

        base.OnMouseMove(e);

        string? hitId = this.FindNodeAt(e.Location);
        if (!string.Equals(hitId, this.HoverId, StringComparison.OrdinalIgnoreCase))
        {
            this.HoverId = hitId;
            if (hitId != null && this.NodesById.TryGetValue(hitId, out MeshNodeDto? node))
            {
                this.NodeToolTip.SetToolTip(this, this.FormatTooltip(node));
            }
            else
            {
                this.NodeToolTip.SetToolTip(this, string.Empty);
            }

            this.Invalidate();
        }

    }

    //------------------------------
    // this method selects the clicked mesh node and raises NodeSelected
    protected override void OnMouseClick(MouseEventArgs e)
    {

        base.OnMouseClick(e);

        string? hitId = this.FindNodeAt(e.Location);
        if (hitId != null)
        {
            this.SelectedId = hitId;
            this.Invalidate();
            this.NodeSelected?.Invoke(this, hitId);
        }

    }

    //------------------------------
    // this method clears the hover state when the cursor leaves the canvas
    protected override void OnMouseLeave(EventArgs e)
    {

        base.OnMouseLeave(e);

        if (this.HoverId != null)
        {
            this.HoverId = null;
            this.NodeToolTip.SetToolTip(this, string.Empty);
            this.Invalidate();
        }

    }

    //------------------------------
    // this method disposes the owned tooltip control
    protected override void Dispose(bool disposing)
    {

        if (disposing)
        {
            this.NodeToolTip.Dispose();
        }

        base.Dispose(disposing);

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method fits the floor plan into the control while keeping its proportions
    // returns the scale in pixels per metre and the top left pixel of the floor
    private (float Scale, PointF Origin) GetTransform()
    {

        float floorWidth = (float)(this.Topology?.FloorWidth ?? 120);
        float floorHeight = (float)(this.Topology?.FloorHeight ?? 60);
        const float margin = 24f;

        float scale = Math.Min((this.ClientSize.Width - (2 * margin)) / floorWidth, (this.ClientSize.Height - (2 * margin)) / floorHeight);
        scale = Math.Max(scale, 1f);
        float x = (this.ClientSize.Width - (floorWidth * scale)) / 2f;
        float y = (this.ClientSize.Height - (floorHeight * scale)) / 2f;
        return (scale, new PointF(x, y));

    }

    //------------------------------
    // this helper method converts a floor position in metres to a pixel on the control
    // returns the pixel point
    private PointF ToScreen(double metresX, double metresY, float scale, PointF origin)
    {

        return new PointF(origin.X + ((float)metresX * scale), origin.Y + ((float)metresY * scale));

    }

    //------------------------------
    // this method draws the centred loading message while no topology snapshot has arrived yet
    private void DrawEmptyState(Graphics g)
    {

        using SolidBrush brush = new SolidBrush(MutedLabel);
        using StringFormat format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString("Loading the mesh topology...", Theme.Body, brush, this.ClientRectangle, format);

    }

    //------------------------------
    // this method draws the root floor outline, top level zones and dashed sub zones with labels
    private void DrawZones(Graphics g, TopologyDto topology, float scale, PointF origin)
    {

        int? rootId = null;
        for (int i = 0; i < topology.Zones.Count; i++)
        {
            if (!topology.Zones[i].ParentId.HasValue)
            {
                rootId = topology.Zones[i].LocationNodeId;
                break;
            }
        }

        using SolidBrush topFill = new SolidBrush(ZoneFill);
        using SolidBrush textBrush = new SolidBrush(MutedLabel);
        using Pen solidPen = new Pen(GridLine, 1f);
        using Pen dashedPen = new Pen(GridLine, 1f) { DashStyle = DashStyle.Dash };

        for (int i = 0; i < topology.Zones.Count; i++)
        {
            ZoneDto zone = topology.Zones[i];
            PointF topLeft = this.ToScreen(zone.X, zone.Y, scale, origin);
            float w = (float)(zone.Width * scale);
            float h = (float)(zone.Height * scale);
            RectangleF rect = new RectangleF(topLeft.X, topLeft.Y, w, h);

            if (!zone.ParentId.HasValue)
            {
                g.DrawRectangle(solidPen, rect.X, rect.Y, rect.Width, rect.Height);
            }
            else if (zone.ParentId == rootId)
            {
                g.FillRectangle(topFill, rect);
                g.DrawRectangle(solidPen, rect.X, rect.Y, rect.Width, rect.Height);
            }
            else
            {
                g.DrawRectangle(dashedPen, rect.X, rect.Y, rect.Width, rect.Height);
            }

            g.DrawString(zone.Name, Theme.Caption, textBrush, rect.X + 4f, rect.Y + 4f);
        }

    }

    //------------------------------
    // this method draws all radio links faintly, dashing links whose endpoint is down
    private void DrawLinks(Graphics g, TopologyDto topology, float scale, PointF origin)
    {

        using Pen livePen = new Pen(GridLine, 1f);
        using Pen deadPen = new Pen(DeadLink, 1f) { DashStyle = DashStyle.Dash };

        for (int i = 0; i < topology.Links.Count; i++)
        {
            MeshLinkDto link = topology.Links[i];
            if (!this.NodesById.TryGetValue(link.FromId, out MeshNodeDto? from)
                || !this.NodesById.TryGetValue(link.ToId, out MeshNodeDto? to))
            {
                continue;
            }

            PointF p1 = this.ToScreen(from.X, from.Y, scale, origin);
            PointF p2 = this.ToScreen(to.X, to.Y, scale, origin);
            g.DrawLine(link.IsLive ? livePen : deadPen, p1, p2);
        }

    }

    //------------------------------
    // this method draws the bold Prim minimum spanning tree edges over the radio links
    private void DrawRoutingTree(Graphics g, TopologyDto topology, float scale, PointF origin)
    {

        using Pen mstPen = new Pen(MstBlue, 2.5f);

        for (int i = 0; i < topology.Links.Count; i++)
        {
            MeshLinkDto link = topology.Links[i];
            if (!link.InMst)
            {
                continue;
            }

            if (!this.NodesById.TryGetValue(link.FromId, out MeshNodeDto? from)
                || !this.NodesById.TryGetValue(link.ToId, out MeshNodeDto? to))
            {
                continue;
            }

            PointF p1 = this.ToScreen(from.X, from.Y, scale, origin);
            PointF p2 = this.ToScreen(to.X, to.Y, scale, origin);
            g.DrawLine(mstPen, p1, p2);
        }

    }

    //------------------------------
    // this method draws the dashed comparison route when Dijkstra differs from the tree route
    private void DrawComparisonRoute(Graphics g, float scale, PointF origin)
    {

        using Pen comparePen = new Pen(CompareViolet, 2f) { DashStyle = DashStyle.Dash };

        for (int i = 0; i < this.ComparisonRoute.Count - 1; i++)
        {
            if (!this.NodesById.TryGetValue(this.ComparisonRoute[i], out MeshNodeDto? from)
                || !this.NodesById.TryGetValue(this.ComparisonRoute[i + 1], out MeshNodeDto? to))
            {
                continue;
            }

            PointF p1 = this.ToScreen(from.X, from.Y, scale, origin);
            PointF p2 = this.ToScreen(to.X, to.Y, scale, origin);
            g.DrawLine(comparePen, p1, p2);
        }

    }

    //------------------------------
    // this method draws the active highlighted route with midpoint arrowheads towards the gateway
    private void DrawHighlightedRoute(Graphics g, float scale, PointF origin)
    {

        using Pen routePen = new Pen(RouteAmber, 4f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using SolidBrush arrowBrush = new SolidBrush(RouteAmber);

        for (int i = 0; i < this.HighlightedRoute.Count - 1; i++)
        {
            if (!this.NodesById.TryGetValue(this.HighlightedRoute[i], out MeshNodeDto? from)
                || !this.NodesById.TryGetValue(this.HighlightedRoute[i + 1], out MeshNodeDto? to))
            {
                continue;
            }

            PointF p1 = this.ToScreen(from.X, from.Y, scale, origin);
            PointF p2 = this.ToScreen(to.X, to.Y, scale, origin);
            g.DrawLine(routePen, p1, p2);
            this.DrawMidpointArrow(g, arrowBrush, p1, p2);
        }

    }

    //------------------------------
    // this method draws every node marker, status ring, articulation ring, selection ring and relay battery
    private void DrawNodes(Graphics g, TopologyDto topology, float scale, PointF origin)
    {

        using SolidBrush gatewayBrush = new SolidBrush(Theme.Accent);
        using SolidBrush okBrush = new SolidBrush(Theme.Success);
        using SolidBrush warnBrush = new SolidBrush(Theme.Warning);
        using SolidBrush downBrush = new SolidBrush(Theme.Danger);
        using SolidBrush batteryNormalBrush = new SolidBrush(BrightLabel);
        using Pen isolatedRing = new Pen(Theme.Warning, 2f) { DashStyle = DashStyle.Dash };
        using Pen articulationRing = new Pen(Color.White, 1.5f);
        using Pen selectedRing = new Pen(RouteAmber, 2f);
        using Pen crossPen = new Pen(Color.White, 2f);
        using StringFormat centerFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        for (int i = 0; i < topology.Nodes.Count; i++)
        {
            MeshNodeDto node = topology.Nodes[i];
            PointF center = this.ToScreen(node.X, node.Y, scale, origin);
            float radius = this.GetNodeRadius(node.Kind);

            SolidBrush fillBrush = okBrush;
            if (node.Kind == MeshNodeKind.Gateway)
            {
                fillBrush = gatewayBrush;
            }
            else if (string.Equals(node.Status, "down", StringComparison.OrdinalIgnoreCase))
            {
                fillBrush = downBrush;
            }
            else if (string.Equals(node.Status, "isolated", StringComparison.OrdinalIgnoreCase) || node.HasAnomalyAlert)
            {
                fillBrush = warnBrush;
            }

            this.DrawNodeShape(g, node.Kind, center, fillBrush, centerFormat);

            if (string.Equals(node.Status, "down", StringComparison.OrdinalIgnoreCase))
            {
                float c = radius * 0.55f;
                g.DrawLine(crossPen, center.X - c, center.Y - c, center.X + c, center.Y + c);
                g.DrawLine(crossPen, center.X - c, center.Y + c, center.X + c, center.Y - c);
            }

            if (string.Equals(node.Status, "isolated", StringComparison.OrdinalIgnoreCase))
            {
                float r = radius + 5f;
                g.DrawEllipse(isolatedRing, center.X - r, center.Y - r, r * 2f, r * 2f);
            }

            if (node.IsArticulationPoint)
            {
                float r = radius + 4f;
                g.DrawEllipse(articulationRing, center.X - r, center.Y - r, r * 2f, r * 2f);
            }

            if (string.Equals(node.Id, this.SelectedId, StringComparison.OrdinalIgnoreCase))
            {
                float r = radius + 7f;
                g.DrawEllipse(selectedRing, center.X - r, center.Y - r, r * 2f, r * 2f);
            }

            if (node.Kind == MeshNodeKind.Relay && node.BatteryPercent.HasValue)
            {
                string pct = $"{node.BatteryPercent.Value:0}%";
                SolidBrush pctBrush = node.BatteryPercent.Value < 25 ? downBrush : batteryNormalBrush;
                g.DrawString(pct, Theme.Caption, pctBrush, center.X, center.Y + radius + 9f, centerFormat);
            }
        }

    }

    //------------------------------
    // this method draws short labels beside relays, the gateway, and any hovered or selected node
    private void DrawLabels(Graphics g, TopologyDto topology, float scale, PointF origin)
    {

        using SolidBrush textBrush = new SolidBrush(BrightLabel);

        for (int i = 0; i < topology.Nodes.Count; i++)
        {
            MeshNodeDto node = topology.Nodes[i];
            bool isAlwaysShown = node.Kind == MeshNodeKind.Gateway || node.Kind == MeshNodeKind.Relay;
            bool isFocused = string.Equals(node.Id, this.HoverId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(node.Id, this.SelectedId, StringComparison.OrdinalIgnoreCase);

            if (!isAlwaysShown && !isFocused)
            {
                continue;
            }

            string label = node.DisplayName.StartsWith("Relay - ", StringComparison.OrdinalIgnoreCase)
                ? node.DisplayName.Substring("Relay - ".Length)
                : node.DisplayName;

            PointF center = this.ToScreen(node.X, node.Y, scale, origin);
            float radius = this.GetNodeRadius(node.Kind);
            g.DrawString(label, Theme.Caption, textBrush, center.X + radius + 5f, center.Y - 7f);
        }

    }

    //------------------------------
    // this helper method draws the geometric marker for a mesh node kind
    private void DrawNodeShape(Graphics g, MeshNodeKind kind, PointF center, Brush fill, StringFormat centerFormat)
    {

        switch (kind)
        {
            case MeshNodeKind.Gateway:
            {
                const float size = 22f;
                RectangleF rect = new RectangleF(center.X - (size / 2f), center.Y - (size / 2f), size, size);
                using GraphicsPath path = CreateRoundedRect(rect, 4f);
                g.FillPath(fill, path);
                using SolidBrush whiteBrush = new SolidBrush(Color.White);
                g.DrawString("GW", Theme.Caption, whiteBrush, rect, centerFormat);
                break;
            }

            case MeshNodeKind.Relay:
            {
                const float half = 8f;
                PointF[] diamond = new[]
                {
                    new PointF(center.X, center.Y - half),
                    new PointF(center.X + half, center.Y),
                    new PointF(center.X, center.Y + half),
                    new PointF(center.X - half, center.Y)
                };
                g.FillPolygon(fill, diamond);
                break;
            }

            case MeshNodeKind.Actuator:
            {
                const float size = 13f;
                g.FillRectangle(fill, center.X - (size / 2f), center.Y - (size / 2f), size, size);
                break;
            }

            default:
            {
                const float size = 12f;
                g.FillEllipse(fill, center.X - (size / 2f), center.Y - (size / 2f), size, size);
                break;
            }
        }

    }

    //------------------------------
    // this helper method returns the visual half-size in pixels for a node kind
    private float GetNodeRadius(MeshNodeKind kind)
    {

        switch (kind)
        {
            case MeshNodeKind.Gateway:
                return 11f;
            case MeshNodeKind.Relay:
                return 8f;
            case MeshNodeKind.Actuator:
                return 6.5f;
            default:
                return 6f;
        }

    }

    //------------------------------
    // this helper method draws a small arrowhead at the midpoint of a route segment
    private void DrawMidpointArrow(Graphics g, Brush brush, PointF from, PointF to)
    {

        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = (float)Math.Sqrt((dx * dx) + (dy * dy));
        if (length < 8f)
        {
            return;
        }

        float ux = dx / length;
        float uy = dy / length;
        float midX = (from.X + to.X) / 2f;
        float midY = (from.Y + to.Y) / 2f;

        PointF tip = new PointF(midX + (ux * 5f), midY + (uy * 5f));
        PointF left = new PointF(midX - (ux * 4f) - (uy * 4f), midY - (uy * 4f) + (ux * 4f));
        PointF right = new PointF(midX - (ux * 4f) + (uy * 4f), midY - (uy * 4f) - (ux * 4f));
        g.FillPolygon(brush, new[] { tip, left, right });

    }

    //------------------------------
    // this helper method creates a rounded rectangle path for the gateway marker
    private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
    {

        float d = radius * 2f;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;

    }

    //------------------------------
    // this helper method finds the nearest mesh node within 14 pixels of the cursor
    // returns the node id or null when nothing is within range
    private string? FindNodeAt(Point cursor)
    {

        if (this.Topology == null)
        {
            return null;
        }

        (float scale, PointF origin) = this.GetTransform();
        string? bestId = null;
        double bestDistSq = 14.0 * 14.0;

        for (int i = 0; i < this.Topology.Nodes.Count; i++)
        {
            MeshNodeDto node = this.Topology.Nodes[i];
            PointF pos = this.ToScreen(node.X, node.Y, scale, origin);
            double dx = cursor.X - pos.X;
            double dy = cursor.Y - pos.Y;
            double distSq = (dx * dx) + (dy * dy);
            if (distSq <= bestDistSq)
            {
                bestDistSq = distSq;
                bestId = node.Id;
            }
        }

        return bestId;

    }

    //------------------------------
    // this helper method formats the multi-line hover tooltip for a mesh node
    private string FormatTooltip(MeshNodeDto node)
    {

        string hops = node.HopCount.HasValue ? node.HopCount.Value.ToString() : "-";
        string nextHop = "-";
        if (!string.IsNullOrEmpty(node.NextHopId) && this.NodesById.TryGetValue(node.NextHopId, out MeshNodeDto? nextNode))
        {
            nextHop = nextNode.DisplayName;
        }

        string energy = node.RouteCostMicrojoules.HasValue
            ? $"{node.RouteCostMicrojoules.Value:0.0} uJ"
            : "no route";

        return $"{node.DisplayName}\n{node.Id}  \u00B7  {node.Kind}  \u00B7  {node.LocationName}\nstatus: {node.Status}   hops: {hops}   next hop: {nextHop}\nroute energy: {energy}";

    }

    #endregion
}
//------------------------------EOF------------------------------\\
