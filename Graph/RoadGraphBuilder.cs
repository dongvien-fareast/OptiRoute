using System;
using System.Collections.Generic;

public static class RoadGraphBuilder
{
    public static RoadGraph BuildGraph(IEnumerable<NodeData> nodeList, IEnumerable<WayData> wayList)
    {
        var graph = new RoadGraph();
        var osmServices = new OsmServices();

        if (nodeList != null)
        {
            foreach (var node in nodeList)
            {
                if (node != null)
                {
                    graph.AddNode(node);
                }
            }
        }

        int edgeCount = 0;

        if (wayList != null)
        {
            foreach (var way in wayList)
            {
                if (way == null || way.Nodes == null || way.Nodes.Count < 2)
                    continue;

                for (int i = 0; i < way.Nodes.Count - 1; i++)
                {
                    long uId = way.Nodes[i];
                    long vId = way.Nodes[i + 1];

                    if (!graph.Nodes.TryGetValue(uId, out var uNode) ||
                        !graph.Nodes.TryGetValue(vId, out var vNode))
                    {
                        continue;
                    }

                    double dist = osmServices.HaversineMeters(uNode.lon, uNode.lat, vNode.lon, vNode.lat);
                    graph.AddDirectedEdge(uId, vId, dist);
                    edgeCount++;

                    if (way.isTwoWay)
                    {
                        graph.AddDirectedEdge(vId, uId, dist);
                        edgeCount++;
                    }
                }
            }
        }

        Console.WriteLine("-----------------[RoadGraph]-----------------");
        Console.WriteLine($"Nodes: {graph.Nodes.Count}");
        Console.WriteLine($"Edges: {edgeCount}");

        return graph;
    }
}