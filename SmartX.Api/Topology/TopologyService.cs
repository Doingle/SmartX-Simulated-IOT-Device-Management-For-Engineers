namespace SmartX.Api.Topology;

using System.Diagnostics;
using System.Text;
using SmartX.Core.Analysis;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Mesh;

/// <summary>
/// builds, caches and queries the live warehouse mesh topology and its routing trees
/// </summary>
public class TopologyService
{
    #region Fields

    private readonly DeviceRegistry Registry;
    private readonly AlertStateTracker Alerts;
    private readonly ILogger<TopologyService> Logger;
    private readonly object SyncRoot = new object();
    private TopologySnapshot? Current;
    private int VersionCounter;

    #endregion

    #region Constructors

    // initialises a new instance of TopologyService
    public TopologyService(DeviceRegistry registry, AlertStateTracker alerts, ILogger<TopologyService> logger)
    {
        this.Registry = registry;
        this.Alerts = alerts;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method returns the current topology and only rebuilds the graph when the mesh actually changed
    // returns the cached or freshly computed snapshot
    public TopologySnapshot GetSnapshot()
    {

        List<(string MacAddress, string DisplayName, SensorCategory Category, int LocationNodeId, double? LastValue, Guid SensorId)> devices =
            this.Registry.ReadAll(d => (d.MacAddress, d.DisplayName, d.Category, d.LocationNodeId, d.LastValue, d.SensorId));

        HashSet<string> down = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> anomalies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<KeyValuePair<AlertKey, DateTime>> active = this.Alerts.Snapshot();
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i].Key.Kind == AlertKind.Disconnected)
            {
                down.Add(active[i].Key.MacAddress);
            }
            else
            {
                anomalies.Add(active[i].Key.MacAddress);
            }
        }

        string signature = BuildSignature(devices, down);

        lock (this.SyncRoot)
        {
            // this if statement reuses the last result while nothing that affects routing has changed
            if (this.Current != null && this.Current.Signature == signature)
            {
                this.Current.AnomalyIds = anomalies;
                return this.Current;
            }

            long started = Stopwatch.GetTimestamp();
            TopologySnapshot snapshot = this.Build(devices, down, anomalies, signature);
            snapshot.ComputeMicroseconds = Stopwatch.GetElapsedTime(started).TotalMicroseconds;
            snapshot.Version = ++this.VersionCounter;
            this.Current = snapshot;
            this.Logger.LogInformation("mesh topology recomputed: version {Version}, {Down} down, {Isolated} isolated", snapshot.Version, snapshot.DownIds.Count, snapshot.IsolatedIds.Count);
            return snapshot;
        }

    }

    //------------------------------
    // this method builds the live or baseline MST route from a node back to the gateway
    // returns the route from the node to the gateway
    public MeshRoute RouteFor(TopologySnapshot snapshot, string nodeId, bool baseline)
    {

        MeshGraph graph = baseline ? snapshot.FullGraph : snapshot.LiveGraph;
        SpanningTreeResult tree = baseline ? snapshot.BaselinePrim : snapshot.LivePrim;
        return MeshAlgorithms.BuildRoute(graph, tree.Parent, tree.ParentLink, nodeId, MeshLayout.GatewayId);

    }

    //------------------------------
    // this method builds the cheapest single-node route from Dijkstra's parent map
    // returns the shortest route to the gateway
    public MeshRoute ShortestRouteFor(TopologySnapshot snapshot, string nodeId)
    {

        return MeshAlgorithms.BuildRoute(
            snapshot.LiveGraph,
            snapshot.LiveDijkstra.Parent,
            snapshot.LiveDijkstra.ParentLink,
            nodeId,
            MeshLayout.GatewayId);

    }

    //------------------------------
    // this method finds the down nodes standing between an isolated node and the gateway in the full graph
    // returns the ids of the down nodes along the baseline BFS path
    public List<string> BlockedBy(TopologySnapshot snapshot, string nodeId)
    {

        // these are the down nodes standing between an isolated node and the gateway
        List<string> blockers = new List<string>();
        TraversalResult fullBfs = MeshAlgorithms.BreadthFirst(snapshot.FullGraph, MeshLayout.GatewayId);

        string current = nodeId;
        int steps = 0;
        while (!string.Equals(current, MeshLayout.GatewayId, StringComparison.OrdinalIgnoreCase)
            && steps <= snapshot.FullGraph.VertexCount
            && fullBfs.Parent.TryGetValue(current, out string? next))
        {
            if (snapshot.DownIds.Contains(next))
            {
                blockers.Add(next);
            }

            current = next;
            steps++;
        }

        return blockers;

    }

    //------------------------------
    // this method runs breadth first reachability on the full graph with the given node ids removed
    // returns the traversal result showing which nodes would become unreachable
    public TraversalResult ReachabilityWithout(IEnumerable<string> removedIds)
    {

        // the simulator uses this to learn which devices a knocked out relay cuts off, independent of alert timing
        HashSet<string> removed = new HashSet<string>(removedIds, StringComparer.OrdinalIgnoreCase);
        MeshGraph filtered = this.GetSnapshot().FullGraph.Filter(v => !removed.Contains(v.Id));
        return MeshAlgorithms.BreadthFirst(filtered, MeshLayout.GatewayId);

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method builds a cache key from the device count, down nodes and low-battery relays
    // returns the signature string
    private static string BuildSignature(
        List<(string MacAddress, string DisplayName, SensorCategory Category, int LocationNodeId, double? LastValue, Guid SensorId)> devices,
        HashSet<string> down)
    {

        // battery only changes link costs when it crosses the threshold, so only that crossing needs a rebuild
        List<string> sortedDown = new List<string>(down);
        sortedDown.Sort(StringComparer.OrdinalIgnoreCase);

        List<string> lowBattery = new List<string>();
        for (int i = 0; i < devices.Count; i++)
        {
            if (devices[i].Category == SensorCategory.NetworkRelay
                && devices[i].LastValue.HasValue
                && devices[i].LastValue!.Value < RadioModel.LowBatteryPercent)
            {
                lowBattery.Add(devices[i].MacAddress);
            }
        }
        lowBattery.Sort(StringComparer.OrdinalIgnoreCase);

        StringBuilder sb = new StringBuilder();
        sb.Append(devices.Count);
        sb.Append('|');
        sb.Append(string.Join(",", sortedDown));
        sb.Append('|');
        sb.Append(string.Join(",", lowBattery));
        return sb.ToString();

    }

    //------------------------------
    // this helper method constructs the full and live mesh graphs and runs traversal and routing algorithms
    // returns the completed TopologySnapshot
    private TopologySnapshot Build(
        List<(string MacAddress, string DisplayName, SensorCategory Category, int LocationNodeId, double? LastValue, Guid SensorId)> devices,
        HashSet<string> down,
        HashSet<string> anomalies,
        string signature)
    {

        // 1. Full graph: gateway plus one vertex per registered device
        MeshGraph full = new MeshGraph();
        Dictionary<string, int> locations = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, Guid> sensorIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        List<MeshVertex> vertexList = new List<MeshVertex>(devices.Count + 1);

        MeshVertex gateway = new MeshVertex(
            MeshLayout.GatewayId,
            MeshLayout.GatewayName,
            MeshNodeKind.Gateway,
            MeshLayout.GatewayX,
            MeshLayout.GatewayY,
            MeshLayout.ZoneName(MeshLayout.GatewayLocationNodeId));
        full.AddVertex(gateway);
        locations[MeshLayout.GatewayId] = MeshLayout.GatewayLocationNodeId;
        vertexList.Add(gateway);

        for (int i = 0; i < devices.Count; i++)
        {
            (string mac, string displayName, SensorCategory category, int locationNodeId, double? lastValue, Guid sensorId) = devices[i];
            (double x, double y) = MeshLayout.PositionFor(mac, locationNodeId);
            MeshNodeKind kind = category switch
            {
                SensorCategory.NetworkRelay => MeshNodeKind.Relay,
                SensorCategory.Actuator => MeshNodeKind.Actuator,
                _ => MeshNodeKind.Sensor
            };

            MeshVertex vertex = new MeshVertex(mac, displayName, kind, x, y, MeshLayout.ZoneName(locationNodeId));
            if (category == SensorCategory.NetworkRelay)
            {
                vertex.BatteryPercent = lastValue;
            }

            full.AddVertex(vertex);
            locations[mac] = locationNodeId;
            sensorIds[mac] = sensorId;
            vertexList.Add(vertex);
        }

        // 2. Links: connect every pair of vertices within radio range
        for (int i = 0; i < vertexList.Count; i++)
        {
            for (int j = i + 1; j < vertexList.Count; j++)
            {
                MeshVertex a = vertexList[i];
                MeshVertex b = vertexList[j];
                double distance = RadioModel.Distance(a, b);
                if (distance > RadioModel.MaxRangeMetres)
                {
                    continue;
                }

                bool eitherIsRelay = a.Kind == MeshNodeKind.Relay || b.Kind == MeshNodeKind.Relay;
                double quality = MeshLayout.LinkQuality(locations[a.Id], locations[b.Id], eitherIsRelay);
                double? weakestBattery = WeakestBattery(a.BatteryPercent, b.BatteryPercent);
                EnergyCost cost = RadioModel.LinkCost(distance, quality, weakestBattery);
                full.AddLink(new MeshEdge(a.Id, b.Id, distance, quality, cost));
            }
        }

        // 3. Live graph: drop nodes with an active Disconnected alert
        MeshGraph live = full.Filter(v => !down.Contains(v.Id));

        // 4. BFS reachability from the gateway
        TraversalResult reachability = MeshAlgorithms.BreadthFirst(live, MeshLayout.GatewayId);
        HashSet<string> isolated = new HashSet<string>(reachability.Unreachable, StringComparer.OrdinalIgnoreCase);

        // 5. Articulation points on the live graph (excluding the gateway)
        HashSet<string> articulation = MeshAlgorithms.FindArticulationPoints(live);
        articulation.Remove(MeshLayout.GatewayId);

        // 6. Prim's MST on the live and baseline graphs
        SpanningTreeResult livePrim = MeshAlgorithms.Prim(live, MeshLayout.GatewayId);
        SpanningTreeResult baselinePrim = MeshAlgorithms.Prim(full, MeshLayout.GatewayId);

        // 7. Kruskal's MST on the reachable live component as an independent cross check
        HashSet<string> reachableSet = new HashSet<string>(reachability.Order, StringComparer.OrdinalIgnoreCase);
        SpanningTreeResult liveKruskal = MeshAlgorithms.Kruskal(live.Filter(v => reachableSet.Contains(v.Id)));

        // 8. Dijkstra's shortest paths from the gateway on the live graph
        ShortestPathResult liveDijkstra = MeshAlgorithms.Dijkstra(live, MeshLayout.GatewayId);

        // 9. Warn if Prim and Kruskal ever disagree
        if (Math.Abs(livePrim.TotalCost.Microjoules - liveKruskal.TotalCost.Microjoules) > 0.001)
        {
            this.Logger.LogWarning(
                "MST total mismatch: Prim {Prim} uJ vs Kruskal {Kruskal} uJ",
                livePrim.TotalCost.Microjoules,
                liveKruskal.TotalCost.Microjoules);
        }

        return new TopologySnapshot
        {
            Signature = signature,
            GeneratedUtc = DateTime.UtcNow,
            FullGraph = full,
            LiveGraph = live,
            DownIds = down,
            IsolatedIds = isolated,
            AnomalyIds = anomalies,
            SensorIds = sensorIds,
            Reachability = reachability,
            ArticulationPoints = articulation,
            LivePrim = livePrim,
            BaselinePrim = baselinePrim,
            LiveKruskal = liveKruskal,
            LiveDijkstra = liveDijkstra
        };

    }

    //------------------------------
    // this helper method picks the lower non-null battery level between two link endpoints
    // returns the weakest battery percentage or null when both ends are mains powered
    private static double? WeakestBattery(double? a, double? b)
    {

        if (a.HasValue && b.HasValue)
        {
            return Math.Min(a.Value, b.Value);
        }

        return a ?? b;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

