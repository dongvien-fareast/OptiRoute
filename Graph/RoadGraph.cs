using System;
using System.Collections.Generic;

public class RoadGraph
{
    public Dictionary<long, NodeData> Nodes = new();
    
    public Dictionary<long, List<GraphEdge>> Adjacency = new();

    public void AddNode(NodeData node)
    {
        if(node == null)
        {
            return;
        }

        Nodes[node.osmId] = node;

        if (!Adjacency.ContainsKey(node.osmId))
        {
            Adjacency[node.osmId] = new List<GraphEdge>();
        }
    }

    public void AddDirectedEdge(long fromId, long toId, double weightMeters)
    {
        if (!Nodes.ContainsKey(fromId) || !Nodes.ContainsKey(toId)) return;

        if (!Adjacency.ContainsKey(fromId))
        {
            Adjacency[fromId] = new List<GraphEdge>();
        }

        Adjacency[fromId].Add(new GraphEdge
        {
            ToNodeId = toId,
            WeightMeters = weightMeters
        });
    }

    //Lambda của Nhật dễ thương
    public IEnumerable<GraphEdge> GetEdges(long nodeId) =>
        Adjacency.TryGetValue(nodeId, out var edges) ? edges : Array.Empty<GraphEdge>();

    public bool TryGetNode(long nodeId, out NodeData node) =>
        Nodes.TryGetValue(nodeId, out node!);
}