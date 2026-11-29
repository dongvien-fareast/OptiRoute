using System;
using System.Collections.Generic;
using OptiRoute.Grap;

public  class NearestNeightborResult
{
    public List<MatchedAddressNode> order = new();
    public List<RouteResult> legs = new();
    public double totalDistanceMeters;
    public List<MatchedAddressNode> unreachAdd = new();
}
public static class NearestNeightbor
{
    public static NearestNeightborResult Solve(RoadGraph graph, List<MatchedAddressNode> stops, int startIndex = 0 )
    {
        var result = new NearestNeightborResult();
        if(stops == null || stops.Count == 0)
        {
            return result;      
        }
        return result;
    }
}