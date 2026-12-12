using System;
using System.Collections.Generic;

public class RoadGraphBuilder
{
    private readonly OsmHelper osmHelper = new OsmHelper();
    public Dictionary<long, NodeData> Nodes = new();
    public Dictionary<long, List<GraphEdge>> Adjacency = new();

    public void GraphBuild(IEnumerable<NodeData> nodeList, IEnumerable<WayData> wayList)
    {
        Nodes.Clear();
        Adjacency.Clear();

        foreach (var node in nodeList)
        {
            Nodes[node.id] = node;
        }

        foreach (var way in wayList)
        {
            var seq = way.Nodes;
            
            for (int i = 0; i < seq.Count - 1; i++)
            {
                long fromId = seq[i];
                long toId = seq[i+1];

                if (!Nodes.TryGetValue(fromId, out var fromNode) ||
                    !Nodes.TryGetValue(toId, out var toNode))
                {
                    continue;
                }

                double dist = osmHelper.HaversineMeters(fromNode.lon, fromNode.lat, toNode.lon, toNode.lat);
                AddDirectedEdge(fromId, toId, way.id, dist);

                if (way.isTwoWay)
                {
                    AddDirectedEdge(toId, fromId, way.id, dist);
                }
            }
        }

        Console.WriteLine($"Total nodes in the graph: {Adjacency.Count}");
    }

    private void AddDirectedEdge(long fromId, long toId, long wayId, double distance)
    {
        if (!Adjacency.TryGetValue(fromId, out var edges))
        {
            edges = new List<GraphEdge>();
            Adjacency[fromId] = edges;
        }

        edges.Add(new GraphEdge
        {
           ToNodeId = toId,
           WayId = wayId,
           DistanceMeters = distance
        });
    }

    public IEnumerable<GraphEdge> GetEdges(long nodeId) =>
        Adjacency.TryGetValue(nodeId, out var edges) ? edges : Array.Empty<GraphEdge>();

    public bool TryGetNode(long nodeId, out NodeData node) =>
        Nodes.TryGetValue(nodeId, out node!);
}