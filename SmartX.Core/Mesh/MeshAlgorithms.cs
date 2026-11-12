namespace SmartX.Core.Mesh;

using SmartX.Core.Collections;

/// <summary>
/// graph traversal, minimum spanning tree and shortest path algorithms over the mesh graph
/// </summary>
public static class MeshAlgorithms
{
    #region Methods

    //------------------------------
    // this method runs a breadth first search so nodes are found in order of hop count from the source
    // returns the visit order, hop counts, parents and every node the source cannot reach
    public static TraversalResult BreadthFirst(MeshGraph graph, string sourceId)
    {

        TraversalResult result = new TraversalResult { SourceId = sourceId };

        if (graph.ContainsVertex(sourceId))
        {
            Queue<string> frontier = new Queue<string>();
            frontier.Enqueue(sourceId);
            result.HopCount[sourceId] = 0;

            // this loop takes the oldest discovered node first which is what makes the search breadth first
            while (frontier.Count > 0)
            {
                string current = frontier.Dequeue();
                result.Order.Add(current);

                IReadOnlyList<MeshEdge> links = graph.LinksOf(current);
                for (int i = 0; i < links.Count; i++)
                {
                    string next = links[i].OtherEnd(current);

                    // this if statement skips nodes already discovered so each node is queued once
                    if (result.HopCount.ContainsKey(next))
                    {
                        continue;
                    }

                    result.HopCount[next] = result.HopCount[current] + 1;
                    result.Parent[next] = current;
                    frontier.Enqueue(next);
                }
            }
        }

        foreach (MeshVertex vertex in graph.Vertices)
        {
            if (!result.HopCount.ContainsKey(vertex.Id))
            {
                result.Unreachable.Add(vertex.Id);
            }
        }

        return result;

    }

    //------------------------------
    // this method finds articulation points with a depth first search, the nodes whose loss would split the mesh
    // returns the set of articulation point ids
    public static HashSet<string> FindArticulationPoints(MeshGraph graph)
    {

        HashSet<string> points = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> discovery = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> low = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int time = 0;

        // this loop starts a new search in every separate piece of the graph
        foreach (MeshVertex vertex in graph.Vertices)
        {
            if (!discovery.ContainsKey(vertex.Id))
            {
                VisitForArticulation(graph, vertex.Id, null, discovery, low, points, ref time);
            }
        }

        return points;

    }

    //------------------------------
    // this method grows a minimum spanning tree from the root with prim's algorithm on the indexed heap
    // returns the tree edges, the parent of every reached node and the total energy of the tree
    public static SpanningTreeResult Prim(MeshGraph graph, string rootId)
    {

        SpanningTreeResult result = new SpanningTreeResult { Algorithm = "Prim", RootId = rootId };
        if (!graph.ContainsVertex(rootId))
        {
            return result;
        }

        IndexedMinHeap<string, EnergyCost> heap = new IndexedMinHeap<string, EnergyCost>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, EnergyCost> cheapestLink = new Dictionary<string, EnergyCost>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> inTree = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        heap.Insert(rootId, EnergyCost.Zero);
        cheapestLink[rootId] = EnergyCost.Zero;

        // this loop always adds the node that is cheapest to connect to the tree built so far
        while (heap.TryExtractMin(out string current, out EnergyCost _))
        {
            inTree.Add(current);

            // this if statement records the link that brought the node in, the root has none
            if (result.ParentLink.TryGetValue(current, out MeshEdge? joining))
            {
                result.Edges.Add(joining);
                result.TotalCost = result.TotalCost + joining.Cost;
            }

            IReadOnlyList<MeshEdge> links = graph.LinksOf(current);
            for (int i = 0; i < links.Count; i++)
            {
                MeshEdge link = links[i];
                string next = link.OtherEnd(current);
                if (inTree.Contains(next))
                {
                    continue;
                }

                // this if statement offers a newly seen node to the heap or lowers its price when this link is cheaper
                if (!cheapestLink.TryGetValue(next, out EnergyCost known))
                {
                    cheapestLink[next] = link.Cost;
                    result.Parent[next] = current;
                    result.ParentLink[next] = link;
                    heap.Insert(next, link.Cost);
                }
                else if (link.Cost < known)
                {
                    cheapestLink[next] = link.Cost;
                    result.Parent[next] = current;
                    result.ParentLink[next] = link;
                    heap.TryDecreasePriority(next, link.Cost);
                }
            }
        }

        result.VerticesReached = inTree.Count;
        result.HeapSwaps = heap.SwapCount;
        return result;

    }

    //------------------------------
    // this method builds a minimum spanning forest with kruskal's algorithm as an independent check on prim
    // returns the forest edges and its total energy
    public static SpanningTreeResult Kruskal(MeshGraph graph)
    {

        SpanningTreeResult result = new SpanningTreeResult { Algorithm = "Kruskal" };
        List<MeshEdge> links = graph.AllLinks();
        links.Sort((a, b) => a.Cost.CompareTo(b.Cost));

        DisjointSet<string> sets = new DisjointSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (MeshVertex vertex in graph.Vertices)
        {
            sets.Add(vertex.Id);
        }

        // this loop takes links from cheapest up and keeps a link only when it joins two separate pieces
        for (int i = 0; i < links.Count; i++)
        {
            if (sets.Union(links[i].FromId, links[i].ToId))
            {
                result.Edges.Add(links[i]);
                result.TotalCost = result.TotalCost + links[i].Cost;
            }
        }

        result.VerticesReached = graph.VertexCount;
        return result;

    }

    //------------------------------
    // this method finds the cheapest route from the source to every node with dijkstra's algorithm on the indexed heap
    // returns the cheapest cost and parent link for every reachable node
    public static ShortestPathResult Dijkstra(MeshGraph graph, string sourceId)
    {

        ShortestPathResult result = new ShortestPathResult { SourceId = sourceId };
        if (!graph.ContainsVertex(sourceId))
        {
            return result;
        }

        IndexedMinHeap<string, EnergyCost> heap = new IndexedMinHeap<string, EnergyCost>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> settled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        heap.Insert(sourceId, EnergyCost.Zero);
        result.Distance[sourceId] = EnergyCost.Zero;

        // this loop settles the closest unsettled node, whose cost can no longer improve
        while (heap.TryExtractMin(out string current, out EnergyCost costSoFar))
        {
            settled.Add(current);

            IReadOnlyList<MeshEdge> links = graph.LinksOf(current);
            for (int i = 0; i < links.Count; i++)
            {
                MeshEdge link = links[i];
                string next = link.OtherEnd(current);
                if (settled.Contains(next))
                {
                    continue;
                }

                EnergyCost candidate = costSoFar + link.Cost;

                // this if statement records a first route or replaces a dearer one
                if (!result.Distance.TryGetValue(next, out EnergyCost known))
                {
                    result.Distance[next] = candidate;
                    result.Parent[next] = current;
                    result.ParentLink[next] = link;
                    heap.Insert(next, candidate);
                }
                else if (candidate < known)
                {
                    result.Distance[next] = candidate;
                    result.Parent[next] = current;
                    result.ParentLink[next] = link;
                    heap.TryDecreasePriority(next, candidate);
                }
            }
        }

        result.HeapSwaps = heap.SwapCount;
        return result;

    }

    //------------------------------
    // this method follows parent links from a node back to the root and prices every hop
    // returns the route, with Found false when the node has no path to the root
    public static MeshRoute BuildRoute(MeshGraph graph, IReadOnlyDictionary<string, string> parent, IReadOnlyDictionary<string, MeshEdge> parentLink, string startId, string rootId)
    {

        MeshRoute route = new MeshRoute();
        if (!graph.ContainsVertex(startId))
        {
            return route;
        }

        string current = startId;
        route.VertexIds.Add(current);

        // this loop climbs one parent at a time, the guard stops a broken parent map from looping forever
        while (!string.Equals(current, rootId, StringComparison.OrdinalIgnoreCase))
        {
            if (route.Links.Count > graph.VertexCount
                || !parent.TryGetValue(current, out string? next)
                || !parentLink.TryGetValue(current, out MeshEdge? link))
            {
                route.Found = false;
                return route;
            }

            route.Links.Add(link);
            route.TotalCost = route.TotalCost + link.Cost;
            current = next;
            route.VertexIds.Add(current);
        }

        route.Found = true;
        return route;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method is the recursive part of tarjan's search, low is the earliest node reachable through a back link
    private static void VisitForArticulation(MeshGraph graph, string id, string? parentId, Dictionary<string, int> discovery, Dictionary<string, int> low, HashSet<string> points, ref int time)
    {

        time++;
        discovery[id] = time;
        low[id] = time;
        int children = 0;

        IReadOnlyList<MeshEdge> links = graph.LinksOf(id);
        for (int i = 0; i < links.Count; i++)
        {
            string next = links[i].OtherEnd(id);

            if (!discovery.ContainsKey(next))
            {
                children++;
                VisitForArticulation(graph, next, id, discovery, low, points, ref time);
                low[id] = Math.Min(low[id], low[next]);

                // this if statement marks a non root node when a child subtree has no way back above it
                if (parentId != null && low[next] >= discovery[id])
                {
                    points.Add(id);
                }
            }
            else if (!string.Equals(next, parentId, StringComparison.OrdinalIgnoreCase))
            {
                low[id] = Math.Min(low[id], discovery[next]);
            }
        }

        // this if statement marks the search root only when it holds two or more separate subtrees together
        if (parentId == null && children > 1)
        {
            points.Add(id);
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\

