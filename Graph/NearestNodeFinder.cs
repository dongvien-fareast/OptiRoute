using System;
using System.Collections.Generic;
using Avalonia.Controls;

public class NearestNodeFinder
{
    private readonly RoadGraphBuilder graph;
    private readonly OsmHelper osmHelper = new OsmHelper();

    private readonly Dictionary<(int lonIdx, int latIdx), List<long>> grid = new();
    private const double CellSize = 0.005;

    public NearestNodeFinder(RoadGraphBuilder roadGraph)
    {
        graph = roadGraph ?? throw new ArgumentNullException(nameof(roadGraph));
    }

    private static (int lonIdx, int latIdx) GetGridCell(double lon, double lat)
    {
        return ((int)Math.Floor(lon/CellSize), (int)Math.Floor(lat/CellSize));
    }

    public void BuildGrid()
    {
        grid.Clear();

        foreach (var i in graph.Nodes)
        {
            var cell = GetGridCell(i.Value.lon, i.Value.lat);

            if (!grid.TryGetValue(cell, out var bucket))
            {
                bucket = new List<long>();
                grid[cell] = bucket;
            }

            bucket.Add(i.Key);
        }
    }

    public bool isValid (long nodeId, bool requireOutgoingEdge, out NodeData? node)
    {
        node = null;

        if (requireOutgoingEdge && !graph.Adjacency.ContainsKey(nodeId))
        {
            return false;
        }

        return graph.Nodes.TryGetValue(nodeId, out node);
    }

    private NearestResult MeasureDistance (NodeData node, WayPoint target)
    {
        double meters = osmHelper.HaversineMeters(node.lon, node.lat, target.lon, target.lat);

        return new NearestResult
        {
            Node = node,
            DistanceMeters = meters
        };
    }

    private static bool TryMarkVisited(long nodeId, HashSet<long> seen)
    {
        return seen.Add(nodeId);
    }

    public List<NearestResult> FindNearestNodes(WayPoint target, int topK = 5, bool requireOutgoingEdge = true)
    {
        var results = new List<NearestResult>();
        if (target == null || graph.Nodes.Count == 0 || topK <= 0)
        {
            return results;
        }

        var center = GetGridCell(target.lon, target.lat);
        var seen = new HashSet<long>();

        for (int ring = 0; ring <= 15 && (ring <= 1 || results.Count < topK); ring++)
        {
            for (int dLon = -ring; dLon <= ring; dLon++)
            {
                for (int dLat = -ring; dLat <= ring; dLat++)
                {
                    var cell = (center.lonIdx + dLon, center.latIdx + dLat);
                    if (!grid.TryGetValue(cell, out var bucket))
                    {
                        continue;
                    }

                    foreach (long nodeId in bucket)
                    {
                        if (!TryMarkVisited(nodeId, seen))
                        {
                            continue;
                        }

                        if (!isValid(nodeId, requireOutgoingEdge, out var node) || node == null)
                        {
                            continue;
                        }

                        results.Add(MeasureDistance(node, target));
                    }
                }
            }
        }

        results.Sort((a, b) => a.DistanceMeters.CompareTo(b.DistanceMeters));

        if (results.Count > topK)
        {
            results.RemoveRange(topK, results.Count - topK);
        }

        return results;
    }

}