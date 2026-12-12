using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using OptiRoute.Grap;

public  class NearestNeightborResult
{
    public List<NearestResult> Order = new();
    public List<RouteResult> Legs = new();
    public double TotalDistanceMeters;
    public List<NearestResult> UnreachAddr = new();
}
public static class NearestNeightbor
{
    public static NearestNeightborResult Solve(RoadGraphBuilder graph, List<NearestResult> stops, int startIndex = 0, bool returnToStart = true, bool logAStar = true)
    {
        var result = new NearestNeightborResult();
        if(stops == null || stops.Count == 0)
            return result;      

        startIndex = Math.Clamp(startIndex, 0, stops.Count -1);
        var unvisited = new List<NearestResult>(stops);
        var current = unvisited[startIndex];
        var startStop = unvisited[startIndex];
        unvisited.RemoveAt(startIndex);
        result.Order.Add(current);

        int step = 0;

        while(unvisited.Count > 0)
        {
            step++;
            NearestResult? bestStop = null;
            RouteResult? bestRoute = null;
            double bestDis = double.MaxValue;

            if (logAStar)
            {
                Console.WriteLine($"[NN Step {step}] From {current.Node.id} -> checking {unvisited.Count} candidate(s):");
            }

            foreach(var candidate in unvisited)
            {
                RouteResult route = AStar.FindShortestPath(graph, current.Node, candidate.Node);

                if (logAStar)
                {
                    if (route.Nodes.Count == 0)
                    {
                        Console.WriteLine($"  [A*] {current.Node.id} -> {candidate.Node.id}: NO PATH");
                    }
                    else
                    {
                        Console.WriteLine(
                            $"  [A*] {current.Node.id} -> {candidate.Node.id}: " +
                            $"{route.TotalDistanceMeters:F2} m | Nodes: {route.Nodes.Count}"
                        );
                    }
                }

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
                if (logAStar)
                {
                    Console.WriteLine($"[NN Step {step}] Unreachable: {unvisited.Count} stop(s).");
                }

                result.UnreachAddr.AddRange(unvisited);
                break;
            }

            if (logAStar)
            {
                Console.WriteLine($"  -> Picked {bestStop.Node.id} ({bestDis:F2} m)");
            }

            result.Order.Add(bestStop);
            result.Legs.Add(bestRoute);
            result.TotalDistanceMeters += bestDis;

            unvisited.Remove(bestStop);
            current = bestStop;

        }

        if (returnToStart && result.Order.Count > 1)
        {
            if (current.Node.id == startStop.Node.id)
            {
                result.Order.Add(startStop);
            }
            else
            {
                RouteResult backLeg = AStar.FindShortestPath(graph, current.Node, startStop.Node);

                if (logAStar)
                {
                    if (backLeg.Nodes.Count == 0)
                    {
                        Console.WriteLine($"[NN Return | A*] {current.Node.id} -> {startStop.Node.id}: NO PATH");
                    }
                    else
                    {
                        Console.WriteLine(
                            $"[NN Return | A*] {current.Node.id} -> {startStop.Node.id}: " +
                            $"{backLeg.TotalDistanceMeters:F2} m | Nodes: {backLeg.Nodes.Count}"
                        );
                    }
                }

                if (backLeg.Nodes.Count > 0)
                {
                    result.Legs.Add(backLeg);
                    result.TotalDistanceMeters += backLeg.TotalDistanceMeters;
                    result.Order.Add(startStop);
                }
            }
        }

        if (logAStar)
        {
            Console.WriteLine(
                $"[NN Done] Total: {result.TotalDistanceMeters:F2} m | " +
                $"Legs: {result.Legs.Count} | Unreached: {result.UnreachAddr.Count}"
            );
        }
        
        return result;
    }
}