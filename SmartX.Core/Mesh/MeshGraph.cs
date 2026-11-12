namespace SmartX.Core.Mesh;

/// <summary>
/// undirected adjacency list graph of the warehouse mesh where vertices are nodes and edges are wireless links
/// </summary>
public class MeshGraph
{
    #region Fields

    private readonly Dictionary<string, MeshVertex> VertexMap = new Dictionary<string, MeshVertex>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<MeshEdge>> Adjacency = new Dictionary<string, List<MeshEdge>>(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Properties

    public int EdgeCount { get; private set; }

    // vertex count
    public int VertexCount
    {
        get
        {
            return this.VertexMap.Count;
        }
    }

    // vertices
    public IReadOnlyCollection<MeshVertex> Vertices
    {
        get
        {
            return this.VertexMap.Values;
        }
    }

    #endregion

    #region Constructors

    // initialises an empty mesh graph
    public MeshGraph()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method adds a node with an empty neighbour list
    public void AddVertex(MeshVertex vertex)
    {

        // this if statement refuses a second node with the same id because ids are MAC addresses
        if (this.VertexMap.ContainsKey(vertex.Id))
        {
            throw new ArgumentException($"vertex {vertex.Id} already exists", nameof(vertex));
        }

        this.VertexMap[vertex.Id] = vertex;
        this.Adjacency[vertex.Id] = new List<MeshEdge>();

    }

    //------------------------------
    // this method adds one undirected link by storing it in both neighbour lists
    public void AddLink(MeshEdge edge)
    {

        // this if statement keeps the graph simple: no self links and no links to unknown nodes
        if (string.Equals(edge.FromId, edge.ToId, StringComparison.OrdinalIgnoreCase)
            || !this.VertexMap.ContainsKey(edge.FromId)
            || !this.VertexMap.ContainsKey(edge.ToId))
        {
            throw new ArgumentException("a link must join two different existing vertices", nameof(edge));
        }

        this.Adjacency[edge.FromId].Add(edge);
        this.Adjacency[edge.ToId].Add(edge);
        this.EdgeCount++;

    }

    //------------------------------
    // this method checks whether a node exists
    // returns true when the id is a vertex
    public bool ContainsVertex(string id)
    {

        return this.VertexMap.ContainsKey(id);

    }

    //------------------------------
    // this method looks up a node by id
    // returns true when found
    public bool TryGetVertex(string id, out MeshVertex vertex)
    {

        if (this.VertexMap.TryGetValue(id, out MeshVertex? found))
        {
            vertex = found;
            return true;
        }

        vertex = null!;
        return false;

    }

    //------------------------------
    // this method reads the links touching a node
    // returns the neighbour links, empty for an unknown node
    public IReadOnlyList<MeshEdge> LinksOf(string id)
    {

        return this.Adjacency.TryGetValue(id, out List<MeshEdge>? links) ? links : Array.Empty<MeshEdge>();

    }

    //------------------------------
    // this method lists every link once by only taking it from the neighbour list of its from node
    // returns all links
    public List<MeshEdge> AllLinks()
    {

        List<MeshEdge> links = new List<MeshEdge>(this.EdgeCount);
        foreach (KeyValuePair<string, List<MeshEdge>> pair in this.Adjacency)
        {
            for (int i = 0; i < pair.Value.Count; i++)
            {
                if (string.Equals(pair.Value[i].FromId, pair.Key, StringComparison.OrdinalIgnoreCase))
                {
                    links.Add(pair.Value[i]);
                }
            }
        }

        return links;

    }

    //------------------------------
    // this method builds a new graph holding only the nodes that pass the filter and the links between them
    // returns the filtered graph, used to drop nodes that are down
    public MeshGraph Filter(Func<MeshVertex, bool> keep)
    {

        MeshGraph filtered = new MeshGraph();
        foreach (MeshVertex vertex in this.VertexMap.Values)
        {
            if (keep(vertex))
            {
                filtered.AddVertex(vertex);
            }
        }

        List<MeshEdge> links = this.AllLinks();
        for (int i = 0; i < links.Count; i++)
        {
            if (filtered.ContainsVertex(links[i].FromId) && filtered.ContainsVertex(links[i].ToId))
            {
                filtered.AddLink(links[i]);
            }
        }

        return filtered;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

