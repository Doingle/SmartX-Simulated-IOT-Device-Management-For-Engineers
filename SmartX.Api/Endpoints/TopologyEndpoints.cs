namespace SmartX.Api.Endpoints;

using System.Globalization;
using System.Text.RegularExpressions;
using SmartX.Api.Contracts;
using SmartX.Api.Topology;
using SmartX.Core.Devices;
using SmartX.Core.Mesh;
using SmartX.Core.Telemetry;

/// <summary>
/// provides extension methods for mapping mesh topology, routing and history range HTTP endpoints
/// </summary>
public static class TopologyEndpoints
{
    #region Fields

    // this regex matches a MAC address format
    private static readonly Regex MacRegex = new Regex(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", RegexOptions.Compiled);

    #endregion

    #region Methods

    //------------------------------
    // this method maps topology, route, reachability and history range endpoints to the web application
    // returns the endpoint route builder
    public static IEndpointRouteBuilder MapTopologyEndpoints(this IEndpointRouteBuilder app)
    {

        // GET /api/topology
        app.MapGet("/api/topology", (TopologyService topology) =>
        {
            TopologySnapshot snapshot = topology.GetSnapshot();
            HashSet<string> liveMstPairs = BuildEdgePairSet(snapshot.LivePrim.Edges);
            HashSet<string> baselineMstPairs = BuildEdgePairSet(snapshot.BaselinePrim.Edges);

            List<MeshNodeDto> nodes = new List<MeshNodeDto>(snapshot.FullGraph.VertexCount);
            foreach (MeshVertex v in snapshot.FullGraph.Vertices)
            {
                string status = snapshot.DownIds.Contains(v.Id)
                    ? "down"
                    : (snapshot.IsolatedIds.Contains(v.Id) ? "isolated" : "online");

                double? routeCost = null;
                if (status == "online")
                {
                    MeshRoute route = topology.RouteFor(snapshot, v.Id, false);
                    if (route.Found)
                    {
                        routeCost = route.TotalCost.Microjoules;
                    }
                }

                nodes.Add(new MeshNodeDto
                {
                    Id = v.Id,
                    SensorId = snapshot.SensorIds.TryGetValue(v.Id, out Guid sid) ? sid : null,
                    DisplayName = v.DisplayName,
                    Kind = v.Kind,
                    X = v.X,
                    Y = v.Y,
                    LocationName = v.LocationName,
                    BatteryPercent = v.BatteryPercent,
                    Status = status,
                    HasAnomalyAlert = snapshot.AnomalyIds.Contains(v.Id),
                    IsArticulationPoint = snapshot.ArticulationPoints.Contains(v.Id),
                    HopCount = snapshot.Reachability.HopCount.TryGetValue(v.Id, out int hops) ? hops : null,
                    RouteCostMicrojoules = routeCost,
                    NextHopId = snapshot.LivePrim.Parent.TryGetValue(v.Id, out string? parentId) ? parentId : null
                });
            }

            nodes.Sort((a, b) =>
            {
                bool aGw = string.Equals(a.Id, MeshLayout.GatewayId, StringComparison.OrdinalIgnoreCase);
                bool bGw = string.Equals(b.Id, MeshLayout.GatewayId, StringComparison.OrdinalIgnoreCase);
                if (aGw != bGw)
                {
                    return aGw ? -1 : 1;
                }

                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });

            List<MeshEdge> allLinks = snapshot.FullGraph.AllLinks();
            List<MeshLinkDto> links = new List<MeshLinkDto>(allLinks.Count);
            for (int i = 0; i < allLinks.Count; i++)
            {
                MeshEdge edge = allLinks[i];
                string pair = PairKey(edge.FromId, edge.ToId);
                links.Add(new MeshLinkDto
                {
                    FromId = edge.FromId,
                    ToId = edge.ToId,
                    DistanceMetres = Math.Round(edge.DistanceMetres, 2),
                    LinkQuality = edge.LinkQuality,
                    CostMicrojoules = Math.Round(edge.Cost.Microjoules, 2),
                    InMst = liveMstPairs.Contains(pair),
                    InBaselineMst = baselineMstPairs.Contains(pair),
                    IsLive = !snapshot.DownIds.Contains(edge.FromId) && !snapshot.DownIds.Contains(edge.ToId)
                });
            }

            double primTotal = snapshot.LivePrim.TotalCost.Microjoules;
            double kruskalTotal = snapshot.LiveKruskal.TotalCost.Microjoules;

            TopologyDto dto = new TopologyDto
            {
                Version = snapshot.Version,
                GeneratedUtc = DateTime.SpecifyKind(snapshot.GeneratedUtc, DateTimeKind.Utc),
                GatewayId = MeshLayout.GatewayId,
                FloorWidth = MeshLayout.FloorWidthMetres,
                FloorHeight = MeshLayout.FloorHeightMetres,
                Zones = MeshLayout.GetZones(),
                Nodes = nodes,
                Links = links,
                MstTotalMicrojoules = Math.Round(primTotal, 2),
                KruskalTotalMicrojoules = Math.Round(kruskalTotal, 2),
                TotalsMatch = Math.Abs(primTotal - kruskalTotal) <= 0.001,
                BaselineMstTotalMicrojoules = Math.Round(snapshot.BaselinePrim.TotalCost.Microjoules, 2),
                ReachableCount = snapshot.Reachability.Order.Count,
                DownIds = snapshot.DownIds.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList(),
                IsolatedIds = snapshot.IsolatedIds.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList(),
                ArticulationIds = snapshot.ArticulationPoints.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList(),
                ComputeMicroseconds = Math.Round(snapshot.ComputeMicroseconds, 1)
            };

            return Results.Ok(dto);
        });

        // GET /api/topology/route/{id}
        app.MapGet("/api/topology/route/{id}", (string id, TopologyService topology, DeviceRegistry registry) =>
        {
            TopologySnapshot snapshot = topology.GetSnapshot();
            string? nodeId = ResolveNodeId(id, snapshot, registry);
            if (nodeId == null || !snapshot.FullGraph.TryGetVertex(nodeId, out MeshVertex vertex))
            {
                return Results.NotFound(new { error = "no mesh node matches that MAC address, id or name" });
            }

            string status = snapshot.DownIds.Contains(nodeId)
                ? "down"
                : (snapshot.IsolatedIds.Contains(nodeId) ? "isolated" : "online");

            MeshRoute mstRoute = topology.RouteFor(snapshot, nodeId, false);
            MeshRoute baselineRoute = topology.RouteFor(snapshot, nodeId, true);
            MeshRoute shortestRoute = topology.ShortestRouteFor(snapshot, nodeId);

            bool rerouted = mstRoute.Found
                && baselineRoute.Found
                && !SequenceEqualsIgnoreCase(mstRoute.VertexIds, baselineRoute.VertexIds);

            List<string> blockerIds = topology.BlockedBy(snapshot, nodeId);
            List<string> blockerNames = ResolveNames(blockerIds, snapshot.FullGraph);

            string message;
            if (status == "down")
            {
                message = $"{vertex.DisplayName} is down, it cannot send or relay packets until it reconnects";
            }
            else if (status == "isolated")
            {
                message = blockerNames.Count > 0
                    ? $"{vertex.DisplayName} is up but cut off from the gateway, blocked by {string.Join(", ", blockerNames)}"
                    : $"{vertex.DisplayName} is up but cut off from the gateway";
            }
            else if (rerouted)
            {
                List<string> downOnBaseline = new List<string>();
                for (int i = 0; i < baselineRoute.VertexIds.Count; i++)
                {
                    string vid = baselineRoute.VertexIds[i];
                    if (snapshot.DownIds.Contains(vid))
                    {
                        downOnBaseline.Add(vid);
                    }
                }

                List<string> downNames = ResolveNames(downOnBaseline, snapshot.FullGraph);
                message = downNames.Count > 0
                    ? $"rerouted around {string.Join(", ", downNames)}"
                    : $"rerouted via {mstRoute.HopCount} hops for {mstRoute.TotalCost}";
            }
            else
            {
                message = $"{mstRoute.HopCount} hops to the gateway for {mstRoute.TotalCost}";
            }

            return Results.Ok(new RouteDto
            {
                Query = id,
                NodeFound = true,
                NodeId = vertex.Id,
                DisplayName = vertex.DisplayName,
                Status = status,
                MstRoute = ToRouteDetailDto(mstRoute, snapshot.FullGraph),
                ShortestRoute = ToRouteDetailDto(shortestRoute, snapshot.FullGraph),
                BaselineRoute = ToRouteDetailDto(baselineRoute, snapshot.FullGraph),
                Rerouted = rerouted,
                BlockedBy = blockerNames,
                Message = message
            });
        });

        // GET /api/topology/reachability
        app.MapGet("/api/topology/reachability", (string? without, TopologyService topology) =>
        {
            TopologySnapshot snapshot = topology.GetSnapshot();
            List<string> withoutIds = new List<string>();
            if (!string.IsNullOrWhiteSpace(without))
            {
                string[] parts = without.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    withoutIds.Add(MacRegex.IsMatch(parts[i]) ? DeviceRegistry.NormaliseMac(parts[i]) : parts[i]);
                }
            }

            TraversalResult traversal = withoutIds.Count > 0
                ? topology.ReachabilityWithout(withoutIds)
                : snapshot.Reachability;

            List<ReachabilityNodeDto> reachable = new List<ReachabilityNodeDto>(traversal.Order.Count);
            for (int i = 0; i < traversal.Order.Count; i++)
            {
                string nodeId = traversal.Order[i];
                string name = snapshot.FullGraph.TryGetVertex(nodeId, out MeshVertex vertex) ? vertex.DisplayName : nodeId;
                reachable.Add(new ReachabilityNodeDto
                {
                    Id = nodeId,
                    DisplayName = name,
                    HopCount = traversal.HopCount.TryGetValue(nodeId, out int hops) ? hops : 0
                });
            }

            return Results.Ok(new ReachabilityDto
            {
                SourceId = traversal.SourceId,
                Reachable = reachable,
                UnreachableIds = traversal.Unreachable,
                DownIds = snapshot.DownIds.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList(),
                ArticulationIds = snapshot.ArticulationPoints.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList(),
                WithoutIds = withoutIds
            });
        });

        // GET /api/telemetry/{sensorId:guid}/range
        app.MapGet("/api/telemetry/{sensorId:guid}/range", (
            Guid sensorId,
            string? from,
            string? to,
            int? take,
            DeviceRegistry registry,
            TelemetryHistoryIndex history) =>
        {
            if (!registry.TryResolveMac(sensorId, out string mac)
                || !registry.TryRead(mac, d => (d.DisplayName, d.Unit), out (string DisplayName, string Unit) device))
            {
                return Results.NotFound(new { error = "unknown sensor" });
            }

            DateTime? parsedFrom = null;
            if (!string.IsNullOrWhiteSpace(from))
            {
                if (!DateTime.TryParse(from, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed))
                {
                    return Results.BadRequest(new { error = "from and to must be ISO 8601 timestamps" });
                }

                parsedFrom = parsed;
            }

            DateTime? parsedTo = null;
            if (!string.IsNullOrWhiteSpace(to))
            {
                if (!DateTime.TryParse(to, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed))
                {
                    return Results.BadRequest(new { error = "from and to must be ISO 8601 timestamps" });
                }

                parsedTo = parsed;
            }

            bool hasBounds = history.TryGetBounds(sensorId, out DateTime firstUtc, out DateTime lastUtc);
            DateTime toUtc = parsedTo ?? (hasBounds ? lastUtc : DateTime.UtcNow);
            DateTime fromUtc = parsedFrom ?? toUtc.AddMinutes(-60);

            if (fromUtc > toUtc)
            {
                return Results.BadRequest(new { error = "from must be before to" });
            }

            int limit = take.HasValue ? Math.Clamp(take.Value, 1, 5000) : 1000;
            HistoryQueryResult query = history.Query(sensorId, fromUtc, toUtc);

            bool truncated = query.Points.Count > limit;
            List<KeyValuePair<DateTime, TimelinePoint>> slice = truncated
                ? query.Points.GetRange(query.Points.Count - limit, limit)
                : query.Points;

            List<HistoryPointDto> points = new List<HistoryPointDto>(slice.Count);
            for (int i = 0; i < slice.Count; i++)
            {
                points.Add(new HistoryPointDto
                {
                    TimestampUtc = DateTime.SpecifyKind(slice[i].Key, DateTimeKind.Utc),
                    Value = slice[i].Value.Value,
                    IsAnomaly = slice[i].Value.IsAnomaly,
                    AnomalyReason = slice[i].Value.AnomalyReason
                });
            }

            return Results.Ok(new HistoryDto
            {
                SensorId = sensorId,
                DisplayName = device.DisplayName,
                Unit = device.Unit,
                FromUtc = DateTime.SpecifyKind(query.FromUtc, DateTimeKind.Utc),
                ToUtc = DateTime.SpecifyKind(query.ToUtc, DateTimeKind.Utc),
                FirstAvailableUtc = hasBounds ? DateTime.SpecifyKind(firstUtc, DateTimeKind.Utc) : null,
                LastAvailableUtc = hasBounds ? DateTime.SpecifyKind(lastUtc, DateTimeKind.Utc) : null,
                TotalPoints = query.TotalPoints,
                Returned = points.Count,
                Truncated = truncated,
                NodesVisited = query.NodesVisited,
                TreeHeight = query.TreeHeight,
                Rotations = query.Rotations,
                ElapsedMicroseconds = Math.Round(query.ElapsedMicroseconds, 1),
                Points = points
            });
        });

        return app;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method resolves a route query to a vertex id in gateway, MAC, Guid, then name order
    // returns the matching vertex id or null
    private static string? ResolveNodeId(string query, TopologySnapshot snapshot, DeviceRegistry registry)
    {

        string trimmed = (query ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (string.Equals(trimmed, MeshLayout.GatewayId, StringComparison.OrdinalIgnoreCase))
        {
            return MeshLayout.GatewayId;
        }

        if (MacRegex.IsMatch(trimmed))
        {
            string mac = DeviceRegistry.NormaliseMac(trimmed);
            return snapshot.FullGraph.ContainsVertex(mac) ? mac : null;
        }

        if (Guid.TryParse(trimmed, out Guid sensorId) && registry.TryResolveMac(sensorId, out string resolvedMac))
        {
            return snapshot.FullGraph.ContainsVertex(resolvedMac) ? resolvedMac : null;
        }

        List<(string MacAddress, string DisplayName)> devices = registry.ReadAll(d => (d.MacAddress, d.DisplayName));
        devices.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
        for (int i = 0; i < devices.Count; i++)
        {
            if (devices[i].DisplayName.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                && snapshot.FullGraph.ContainsVertex(devices[i].MacAddress))
            {
                return devices[i].MacAddress;
            }
        }

        return null;

    }

    //------------------------------
    // this helper method maps a MeshRoute into a RouteDetailDto with human-readable vertex names
    // returns the populated RouteDetailDto
    private static RouteDetailDto ToRouteDetailDto(MeshRoute route, MeshGraph graph)
    {

        RouteDetailDto dto = new RouteDetailDto
        {
            Found = route.Found,
            HopCount = route.HopCount,
            TotalMicrojoules = route.Found ? Math.Round(route.TotalCost.Microjoules, 2) : 0
        };

        for (int i = 0; i < route.Links.Count; i++)
        {
            MeshEdge link = route.Links[i];
            string fromId = route.VertexIds[i];
            string toId = route.VertexIds[i + 1];
            string fromName = graph.TryGetVertex(fromId, out MeshVertex fromVertex) ? fromVertex.DisplayName : fromId;
            string toName = graph.TryGetVertex(toId, out MeshVertex toVertex) ? toVertex.DisplayName : toId;

            dto.Hops.Add(new RouteHopDto
            {
                FromId = fromId,
                FromName = fromName,
                ToId = toId,
                ToName = toName,
                DistanceMetres = Math.Round(link.DistanceMetres, 2),
                LinkQuality = link.LinkQuality,
                CostMicrojoules = Math.Round(link.Cost.Microjoules, 2)
            });
        }

        return dto;

    }

    //------------------------------
    // this helper method converts a list of vertex ids into their display names from the graph
    // returns the list of display names
    private static List<string> ResolveNames(List<string> ids, MeshGraph graph)
    {

        List<string> names = new List<string>(ids.Count);
        for (int i = 0; i < ids.Count; i++)
        {
            names.Add(graph.TryGetVertex(ids[i], out MeshVertex vertex) ? vertex.DisplayName : ids[i]);
        }

        return names;

    }

    //------------------------------
    // this helper method builds an undirected edge key set for O(1) MST membership checks
    // returns the set of normalised endpoint pairs
    private static HashSet<string> BuildEdgePairSet(List<MeshEdge> edges)
    {

        HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < edges.Count; i++)
        {
            set.Add(PairKey(edges[i].FromId, edges[i].ToId));
        }

        return set;

    }

    //------------------------------
    // this helper method orders two endpoint ids so an undirected link has one canonical key
    // returns the canonical pair key
    private static string PairKey(string a, string b)
    {

        return string.Compare(a, b, StringComparison.OrdinalIgnoreCase) <= 0 ? $"{a}|{b}" : $"{b}|{a}";

    }

    //------------------------------
    // this helper method compares two vertex id sequences case-insensitively
    // returns true when both routes visit the exact same vertices in order
    private static bool SequenceEqualsIgnoreCase(List<string> a, List<string> b)
    {

        if (a.Count != b.Count)
        {
            return false;
        }

        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

