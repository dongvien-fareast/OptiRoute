using System;
using System.Collections.Generic;
using System.Text;

namespace OptiRoute.Grap
{
    public record RouteResult(
        List<NodeData> Nodes,
        double TotalDistanceMeters
    );
    
    public static class AStar
    {
        public static RouteResult FindShortestPath (
            RoadGraph graph,
            NodeData start,
            NodeData goal)
        {
            if (start is null || goal is null)
                return new RouteResult(new List<NodeData>(), 0);

            if (start.osmId == goal.osmId)
                return new RouteResult(new List<NodeData> { start }, 0);

            var openSet = new PriorityQueue<long, double>();
            var cameFrom = new Dictionary<long, long>();
            var gScore = new Dictionary<long, double> { [start.osmId] = 0 };
            var osmServices = new OsmServices();

            double hStart = osmServices.HaversineMeters(
                start.lon, start.lat,
                goal.lon, goal.lat);

            openSet.Enqueue(start.osmId, hStart);
            var closedSet = new HashSet<long>();

            while (openSet.Count > 0)
            {
                long currentId = openSet.Dequeue();

                if (currentId == goal.osmId)
                {
                    var path = ReconstructPath(graph, cameFrom, currentId, start, goal);
                    double totalDist = gScore.TryGetValue(goal.osmId, out var d) ? d : 0;
                    return new RouteResult(path, totalDist);
                }

                if (!closedSet.Add(currentId))
                    continue;

                foreach (var edge in graph.GetEdges(currentId))
                {
                    long neighborId = edge.ToNodeId;
                    if (closedSet.Contains(neighborId))
                        continue;

                    if (!graph.TryGetNode(neighborId, out var neighborNode))
                        continue;

                    double tentativeG = gScore[currentId] + edge.WeightMeters;

                    if (!gScore.TryGetValue(neighborId, out double currentNeighborG) || tentativeG < currentNeighborG)
                    {
                        cameFrom[neighborId] = currentId;
                        gScore[neighborId] = tentativeG;

                        double h = osmServices.HaversineMeters(
                            neighborNode.lon, neighborNode.lat,
                            goal.lon, goal.lat);

                        openSet.Enqueue(neighborId, tentativeG + h);
                    }
                }
            }

            return new RouteResult(new List<NodeData>(), 0);
        }

        private static List<NodeData> ReconstructPath(
            RoadGraph graph,
            Dictionary<long, long> cameFrom,
            long currentId,
            NodeData start,
            NodeData goal)
        {
            var path = new List<NodeData>();

            while (cameFrom.TryGetValue(currentId, out long prevId))
            {
                if (graph.TryGetNode(currentId, out var node))
                    path.Add(node);
                currentId = prevId;
            }

            path.Add(start);
            path.Reverse();

            if (path.Count > 0 && path[^1].osmId != goal.osmId)
                path.Add(goal);

            return path;
        }
    }
}
