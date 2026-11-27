using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Mapsui;
using Mapsui.Styles;
using Mapsui.UI.Avalonia;
using OptiRoute.Grap;

namespace OptiRoute;

public partial class MainWindow : Window
{
    private double lon = 106.7009;
    private double lat = 10.7769;
    private string path ="D:\OptiRoute\Data\hcmc.osm.pbf";
    private RoadGraph? roadGraph;

    public MainWindow()
    {
        InitializeComponent();

        _ = InitializeMapAndRouteAsync();
    }

    private async Task InitializeMapAndRouteAsync()
    {
        var mapUI = new MapUI();
        var loader = new OsmLoader();
        var finder = new OsmFinder();

        string[] testAddresses =
        {
            "Bến xe Miền Tây",
            "Nhà thờ Đức Bà",
            "Dinh Độc Lập",
            "Chợ Bến Thành",
            "Sân bay Tân Sơn Nhất",
            "Cầu Sài Gòn"
        };

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            mapUI.DrawTheMap(Map, lon, lat);
        });

        var routeSegments = new List<RouteSegmentStyle>();
        double totalRouteDistanceMeters = 0;

        List<Waypoint> wayPoints = await Task.Run(() =>
        {
            loader.LoadDataFromFile(path);
            roadGraph = RoadGraphBuilder.BuildGraph(loader.NodeList, loader.WayList);

            List<AddressRecord> foundAddresses = finder.GetCoordinatesFromAddresses(testAddresses);
            List<MatchedAddressNode> matchedNodes = OsmNodeMatcher.FindNearestNodes(foundAddresses, loader.NodeList, roadGraph);

            if (roadGraph != null && matchedNodes.Count >= 2)
            {
                Console.WriteLine("-----------------[AStar]-----------------");

                int totalLegs = matchedNodes.Count - 1;

                for (int i = 0; i < totalLegs; i++)
                {
                    var fromCandidate = matchedNodes[i].nearestNode;
                    var toCandidate = matchedNodes[i + 1].nearestNode;

                    if (fromCandidate == null || toCandidate == null ||
                        !roadGraph.TryGetNode(fromCandidate.osmId, out var startNode) ||
                        !roadGraph.TryGetNode(toCandidate.osmId, out var goalNode))
                    {
                        Console.WriteLine($"[Leg {i} -> {i + 1}] Invalid start or goal node.");
                        continue;
                    }

                    int startEdges = roadGraph.GetEdges(startNode.osmId).Count();
                    int goalEdges = roadGraph.GetEdges(goalNode.osmId).Count();

                    var sw = Stopwatch.StartNew();
                    RouteResult legResult = AStar.FindShortestPath(roadGraph, startNode, goalNode);
                    sw.Stop();

                    Console.WriteLine(
                        $"[Leg {i} -> {i + 1}] {startNode.osmId} (edges={startEdges}) -> {goalNode.osmId} (edges={goalEdges}) | " +
                        $"Nodes={legResult.Nodes.Count} | Dist={legResult.TotalDistanceMeters:F1}m | {sw.ElapsedMilliseconds}ms");

                    if (legResult.Nodes.Count > 1)
                    {
                        totalRouteDistanceMeters += legResult.TotalDistanceMeters;
                        Color legColor = RouteColorGenerator.FromLegProgress(i, totalLegs);
                        routeSegments.Add(new RouteSegmentStyle(legResult.Nodes, legColor, 5.5f));
                    }
                }

                Console.WriteLine("-----------------[Total Route Summary]-----------------");
                Console.WriteLine($"Segments Drawn: {routeSegments.Count}");
                Console.WriteLine($"Total Distance: {totalRouteDistanceMeters:F1} m");
            }

            return OsmNodeMatcher.ToWayPoints(matchedNodes);
        });

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (routeSegments.Count > 0)
            {
                mapUI.AddRouteSegmentsToMap(Map, routeSegments);
            }

            mapUI.AddPinsToMap(Map, wayPoints);
        });
    }
}