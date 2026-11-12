namespace SmartX.Api.Topology;

using SmartX.Core.Mesh;

/// <summary>
/// cached snapshot of the warehouse mesh graph and its traversal and routing results
/// </summary>
public class TopologySnapshot
{
    #region Properties

    public int Version { get; set; }
    public string Signature { get; set; } = string.Empty;
    public DateTime GeneratedUtc { get; set; }
    public MeshGraph FullGraph { get; set; } = null!;
    public MeshGraph LiveGraph { get; set; } = null!;
    public HashSet<string> DownIds { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> IsolatedIds { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> AnomalyIds { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Guid> SensorIds { get; set; } = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
    public TraversalResult Reachability { get; set; } = null!;
    public HashSet<string> ArticulationPoints { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public SpanningTreeResult LivePrim { get; set; } = null!;
    public SpanningTreeResult BaselinePrim { get; set; } = null!;
    public SpanningTreeResult LiveKruskal { get; set; } = null!;
    public ShortestPathResult LiveDijkstra { get; set; } = null!;
    public double ComputeMicroseconds { get; set; }

    #endregion

    #region Constructors

    // initialises an empty topology snapshot
    public TopologySnapshot()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

