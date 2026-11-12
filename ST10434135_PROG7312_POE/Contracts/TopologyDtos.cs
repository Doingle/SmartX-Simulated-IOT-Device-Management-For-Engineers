namespace SmartX.Interface.Contracts;

// client enum classifying vertices in the warehouse mesh topology
public enum MeshNodeKind
{
    Gateway = 0,
    Sensor = 1,
    Actuator = 2,
    Relay = 3
}

// client dto for one floor plan zone rectangle
public class ZoneDto
{
    public int LocationNodeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}

// client dto for one vertex in the warehouse mesh topology
public class MeshNodeDto
{
    public string Id { get; set; } = string.Empty;
    public Guid? SensorId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public MeshNodeKind Kind { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public double? BatteryPercent { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool HasAnomalyAlert { get; set; }
    public bool IsArticulationPoint { get; set; }
    public int? HopCount { get; set; }
    public double? RouteCostMicrojoules { get; set; }
    public string? NextHopId { get; set; }
}

// client dto for one wireless link between two mesh nodes
public class MeshLinkDto
{
    public string FromId { get; set; } = string.Empty;
    public string ToId { get; set; } = string.Empty;
    public double DistanceMetres { get; set; }
    public double LinkQuality { get; set; }
    public double CostMicrojoules { get; set; }
    public bool InMst { get; set; }
    public bool InBaselineMst { get; set; }
    public bool IsLive { get; set; }
}

// client dto for the full warehouse mesh topology snapshot
public class TopologyDto
{
    public int Version { get; set; }
    public DateTime GeneratedUtc { get; set; }
    public string GatewayId { get; set; } = string.Empty;
    public double FloorWidth { get; set; }
    public double FloorHeight { get; set; }
    public List<ZoneDto> Zones { get; set; } = new List<ZoneDto>();
    public List<MeshNodeDto> Nodes { get; set; } = new List<MeshNodeDto>();
    public List<MeshLinkDto> Links { get; set; } = new List<MeshLinkDto>();
    public double MstTotalMicrojoules { get; set; }
    public double KruskalTotalMicrojoules { get; set; }
    public bool TotalsMatch { get; set; }
    public double BaselineMstTotalMicrojoules { get; set; }
    public int ReachableCount { get; set; }
    public List<string> DownIds { get; set; } = new List<string>();
    public List<string> IsolatedIds { get; set; } = new List<string>();
    public List<string> ArticulationIds { get; set; } = new List<string>();
    public double ComputeMicroseconds { get; set; }
}

// client dto for one hop along a mesh route
public class RouteHopDto
{
    public string FromId { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string ToId { get; set; } = string.Empty;
    public string ToName { get; set; } = string.Empty;
    public double DistanceMetres { get; set; }
    public double LinkQuality { get; set; }
    public double CostMicrojoules { get; set; }
}

// client dto for the hops and total energy of a single route
public class RouteDetailDto
{
    public bool Found { get; set; }
    public int HopCount { get; set; }
    public double TotalMicrojoules { get; set; }
    public List<RouteHopDto> Hops { get; set; } = new List<RouteHopDto>();
}

// client dto comparing the live mst route, shortest path and baseline route for one mesh node
public class RouteDto
{
    public string Query { get; set; } = string.Empty;
    public bool NodeFound { get; set; }
    public string NodeId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public RouteDetailDto MstRoute { get; set; } = new RouteDetailDto();
    public RouteDetailDto ShortestRoute { get; set; } = new RouteDetailDto();
    public RouteDetailDto BaselineRoute { get; set; } = new RouteDetailDto();
    public bool Rerouted { get; set; }
    public List<string> BlockedBy { get; set; } = new List<string>();
    public string Message { get; set; } = string.Empty;
}

// client dto for one reachable node and its hop count from the gateway
public class ReachabilityNodeDto
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int HopCount { get; set; }
}

// client dto for breadth first reachability from the gateway
public class ReachabilityDto
{
    public string SourceId { get; set; } = string.Empty;
    public List<ReachabilityNodeDto> Reachable { get; set; } = new List<ReachabilityNodeDto>();
    public List<string> UnreachableIds { get; set; } = new List<string>();
    public List<string> DownIds { get; set; } = new List<string>();
    public List<string> ArticulationIds { get; set; } = new List<string>();
    public List<string> WithoutIds { get; set; } = new List<string>();
}

// client dto for one reading in a history range query
public class HistoryPointDto
{
    public DateTime TimestampUtc { get; set; }
    public double Value { get; set; }
    public bool IsAnomaly { get; set; }
    public string? AnomalyReason { get; set; }
}

// client dto for a time range history query response with tree statistics
public class HistoryDto
{
    public Guid SensorId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public DateTime? FirstAvailableUtc { get; set; }
    public DateTime? LastAvailableUtc { get; set; }
    public int TotalPoints { get; set; }
    public int Returned { get; set; }
    public bool Truncated { get; set; }
    public int NodesVisited { get; set; }
    public int TreeHeight { get; set; }
    public int Rotations { get; set; }
    public double ElapsedMicroseconds { get; set; }
    public List<HistoryPointDto> Points { get; set; } = new List<HistoryPointDto>();
}
//------------------------------EOF------------------------------\\

