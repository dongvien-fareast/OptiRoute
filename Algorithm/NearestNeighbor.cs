using System;
using System.Collections.Generic;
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
            
        }
        
        return result;
    }
}