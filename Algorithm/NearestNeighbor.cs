using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using OptiRoute.Grap;

public  class NearestNeightborResult
{
    public List<MatchedAddressNode> Order = new();
    public List<RouteResult> Legs = new();
    public double TotalDistanceMeters;
    public List<MatchedAddressNode> UnreachAddr = new();
}
public static class NearestNeightbor
{
    public static NearestNeightborResult Solve(RoadGraph graph, List<MatchedAddressNode> stops, int startIndex = 0 )
    {
        var result = new NearestNeightborResult();
        if(stops == null || stops.Count == 0)
            return result;      

        startIndex = Math.Clamp(startIndex, 0, stops.Count -1);
        var unvisited = new List<MatchedAddressNode>(stops);
        var current = unvisited[startIndex];
        unvisited.RemoveAt(startIndex);
        result.Order.Add(current);

        while(unvisited.Count > 0)
        {
            MatchedAddressNode? bestStop = null;
            RouteResult? bestRoute = null;
            double bestDis = double.MaxValue;
            foreach(var candidate in unvisited)
            {
                RouteResult route = AStar.FindShortestPath(graph, current.nearestNode, candidate.nearestNode);
                if(route.Nodes.Count == 0)
                {
                    continue;
                }

                if(route.TotalDistanceMeters < bestDis)
                {
                    bestDis = route.TotalDistanceMeters;
                    bestStop = candidate;
                    bestRoute = route;
                }
            }

            if(bestStop == null || bestRoute == null)
            {
                result.UnreachAddr.AddRange(unvisited);
                break;
            }
            result.Order.Add(bestStop);
            result.Legs.Add(bestRoute);
            result.TotalDistanceMeters += bestDis;

            unvisited.Remove(bestStop);
            current = bestStop;

        }
        
        return result;
    }
}