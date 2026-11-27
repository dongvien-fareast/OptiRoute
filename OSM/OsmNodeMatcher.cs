using System;
using System.Collections.Generic;

public static class OsmNodeMatcher
{
    private const double EarthRadiusMeters = 6371000.0;

    public static MatchedAddressNode? FindNearestNode(AddressRecord address, IEnumerable<NodeData> nodeList, RoadGraph? graph = null)
    {
        if (address == null || nodeList == null)
            return null;

        NodeData? bestNode = null;
        var osmServices = new OsmServices();
        double minDistance = double.MaxValue;

        foreach (var node in nodeList)
        {
            if (node == null)
                continue;


            if (graph != null &&
                (!graph.Adjacency.TryGetValue(node.osmId, out var edges) ||
                 edges == null ||
                 edges.Count == 0))
            {
                continue;
            }

            double dist = osmServices.HaversineMeters(address.lon, address.lat, node.lon, node.lat);
            if (dist < minDistance)
            {
                minDistance = dist;
                bestNode = node;
            }
        }

        if (bestNode == null)
            return null;

        Console.WriteLine($"{address.address}");
        Console.WriteLine($"Node {bestNode.osmId}");
        Console.WriteLine($"Distance: {minDistance:F2} m\n");

        return new MatchedAddressNode
        {
            address = address,
            nearestNode = bestNode,
            distance = minDistance
        };
    }

    public static List<MatchedAddressNode> FindNearestNodes(IEnumerable<AddressRecord> addresses, IEnumerable<NodeData> nodeList, RoadGraph graph)
    {
        var results = new List<MatchedAddressNode>();
        if (addresses == null || nodeList == null)
        {
            Console.WriteLine("[OsmNodeMatcher] The address list is null");
            return results;
        }

        Console.WriteLine("-----------------[OsmMatcher]----------------");

        foreach (var addr in addresses)
        {
            var matched = FindNearestNode(addr, nodeList, graph);

            if (matched != null)
            {
                results.Add(matched);
            }
        }

        Console.WriteLine($"[OsmNodeMatcher]: {results.Count} address.");

        return results;
    }

    public static List<Waypoint> ToWayPoints(IEnumerable<MatchedAddressNode> matchedNodes)
    {
        var wayPoints = new List<Waypoint>();

        if (matchedNodes == null)
        {
            Console.WriteLine("[WayPoint] The matched nodes list is null");
            return wayPoints;
        }

        Console.WriteLine("-----------------[WayPoints]-----------------");

        int index = 1;

        foreach (var item in matchedNodes)
        {
            if (item == null || item.address == null || item.nearestNode == null)
                continue;

            var wp = new Waypoint
            {
                order = index++,
                name = item.address.address,
                lon = item.nearestNode.lon,
                lat = item.nearestNode.lat,
                osmNodeId = item.nearestNode.osmId,
                distanceToNodeMeters = item.distance
            };

            wayPoints.Add(wp);
            Console.WriteLine($"#{wp.order}");
            Console.WriteLine($"{wp.name}");
            Console.WriteLine($"Node {wp.osmNodeId}\n");
        }

        Console.WriteLine($"[WayPoint]: {wayPoints.Count} waypoints.");
        return wayPoints;
    }
}