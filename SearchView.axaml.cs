using System;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using Mapsui.Layers;
using NetTopologySuite.Triangulate.Tri;
using Tmds.DBus.Protocol;

namespace OptiRoute;

public partial class SearchView : UserControl
{
    private readonly ObservableCollection<EnteredAddress> deliveries = new();
    private readonly OsmFinder osmFinder = new OsmFinder();
    private readonly OsmLoader osmLoader = new OsmLoader();
    private readonly RoadGraphBuilder roadGraph = new RoadGraphBuilder();
    private NearestNodeFinder? nearestFinder;
    private MapView? mapView;
    private Task? loadMapTask;
    private bool isMapLoaded;
   
    public SearchView()
    {
        InitializeComponent();

        deliveries.Add(new EnteredAddress());
        deliveries.Add(new EnteredAddress());

        DeliveryList.ItemsSource = deliveries;

        Loaded += LoadAllData;
    }

    private async void LoadAllData(object? sender, RoutedEventArgs e)
    {
        Loaded -= LoadAllData;

        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "hcmc.osm.pbf");

        loadMapTask = Task.Run(() =>
        {
            osmLoader.LoadDataFromFile(path);
            roadGraph.GraphBuild(osmLoader.NodeList, osmLoader.WayList);

            var finder = new NearestNodeFinder(roadGraph);
            finder.BuildGrid();
            nearestFinder = finder;
        });

        await loadMapTask;
        isMapLoaded = true;
        
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            Console.WriteLine("Map ready!");
        });
    }

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        deliveries.Add(new EnteredAddress());
        UpdateRemoveState();
    }

    private void OnRemoveClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is EnteredAddress item)
        {
            deliveries.Remove(item);
            UpdateRemoveState();
        }
    }

    private void UpdateRemoveState()
    {
        bool allowRemove = deliveries.Count > 2;

        foreach (var item in deliveries)
        {
            item.canRemove = allowRemove;
        }
    }

    public void AttachMapView(MapView view)
    {
        mapView = view;
    }

    private async void OnPlanClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button planBtn)
        {
            planBtn.IsEnabled = false;
        }

        try
        {
            // var mapUI = new MapUI();
            string warehouse = GetWarehouseAddress();
            List<string> deliveryList = GetDeliveryAddresses();
            var resolvedPoints = new List<WayPoint>();
            bool isAllAddressValid = await CheckAddress(warehouse, deliveryList, resolvedPoints);

            if (!isAllAddressValid)
            {
                return;
            }

            if (loadMapTask is not null && !isMapLoaded)
            {
                await loadMapTask;
            }

            if (nearestFinder is null)
            {
                return;
            }

            WayPoint warehouseWp = resolvedPoints[0];
            List<NearestResult> warehouseNearest = nearestFinder.FindNearestNodes(
                warehouseWp,
                topK: 5,
                requireOutgoingEdge: true
            );

            List<List<NearestResult>> deliveryNearestList = new();
            for (int i = 1; i < resolvedPoints.Count; i++)
            {
                var nearest = nearestFinder.FindNearestNodes(
                    resolvedPoints[i],
                    topK: 5,
                    requireOutgoingEdge: true
                );
                deliveryNearestList.Add(nearest);
            }

            Console.WriteLine($"Warehouse snapped to node: {warehouseNearest.FirstOrDefault()?.Node.id}");
            Console.WriteLine($"Snapped {deliveryNearestList.Count} delivery points.");

            if (warehouseNearest.Count == 0)
            {
                Console.WriteLine("Warehouse has no nearest node.");
                return;
            }

            var stops = new List<NearestResult>
            {
                warehouseNearest[0]
            };

            foreach (var candidates in deliveryNearestList)
            {
                if (candidates.Count > 0)
                {
                    stops.Add(candidates[0]);
                }
            }

            if (stops.Count < 2)
            {
                Console.WriteLine("At least 1 snapped delivery stop is required.");
                return;
            }

            NearestNeightborResult nnResult = await Task.Run(() =>
                NearestNeightbor.Solve(
                    roadGraph,
                    stops,
                    startIndex: 0,
                    returnToStart: true,
                    logAStar: true));

            Console.WriteLine($"Planned {nnResult.Legs.Count} leg(s), total distance: {nnResult.TotalDistanceMeters:F2} m");

            var segments = new List<RouteSegmentStyle>();
            int totalLegs = nnResult.Legs.Count;

            for (int i = 0; i < totalLegs; i++)
            {
                var leg = nnResult.Legs[i];
                if (leg?.Nodes == null || leg.Nodes.Count < 2)
                    continue;

                segments.Add(new RouteSegmentStyle
                {
                    Nodes = leg.Nodes,
                    Color = RouteColorGenerator.FromLegProgress(i, totalLegs),
                    Width = 5
                });
            }

            var orderList = nnResult.Order;
            var pinSource = (orderList.Count > 1 && orderList[^1].Node.id == orderList[0].Node.id)
                ? orderList.Take(orderList.Count - 1)
                : orderList;

            var orderedPins = pinSource
                .Select(item => new WayPoint
                {
                    lat = item.Node.lat,
                    lon = item.Node.lon
                })
                .ToList();

            var warehouseNode = nnResult.Order.FirstOrDefault()?.Node;

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (warehouseNode != null)
                {
                    mapView?.SetWarehouseLocation(warehouseNode.lon, warehouseNode.lat);
                }

                if (mapView != null)
                {
                    mapView.MapUI.AddRouteSegmentsToMap(mapView.Map, segments);
                    mapView.MapUI.AddPinsToMap(mapView.Map, orderedPins, zoomLevel: 13);
                }
            });
        }
        finally
        {
            if (sender is Button btn)
            {
                btn.IsEnabled = true;
            }
        }
    }

    private string GetWarehouseAddress()
    {
        string warehouse = WarehouseAddress.Text?.Trim() ?? string.Empty;
        return warehouse;
    }

    private List<string> GetDeliveryAddresses()
    {
        var list = new List<string>();

        if (DeliveryList.ItemsSource is null)
        {
            return list;
        }

        foreach (var item in DeliveryList.ItemsSource)
        {
            if (item is EnteredAddress entry)
            {
                if (entry.Address is not null)
                {
                    list.Add(entry.Address);
                }
            }
        }

        return list;
    }

    private async Task<bool> CheckAddress(string warehouse, IEnumerable<string> deliveryAddresses, List<WayPoint> resolvedPoints)
    {
        bool allValid = true;
        WarehouseAddressError.IsVisible = false;

        if (string.IsNullOrWhiteSpace(warehouse))
        {
            WarehouseAddressError.Text = "Warehouse address is requred";
            WarehouseAddressError.IsVisible = true;
            allValid = false;
        }
        else
        {
            List<WayPoint> warehousePoint = await Task.Run(() => osmFinder.FindAddress(warehouse));

            if (warehousePoint.Count == 0)
            {
                WarehouseAddressError.Text = "This address is not found";
                WarehouseAddressError.IsVisible = true;
                allValid = false;
            }
            else
            {
                resolvedPoints.Add(warehousePoint[0]);
            }
        }

        foreach (var entry in deliveries)
        {
            entry.DeliveryAddressError = string.Empty;
            entry.hasError = false;
        }

        foreach (var entry in deliveries)
        {
            string trimmed = entry.Address.Trim();

            if (string.IsNullOrWhiteSpace(trimmed))
            {
                entry.DeliveryAddressError = "Delivery address is required";
                entry.hasError = true;
                allValid = false;
                continue;
            }

            List<WayPoint> points = await Task.Run(() => osmFinder.FindAddress(trimmed));

            if (points.Count == 0)
            {
                entry.DeliveryAddressError = "This address is not found";
                entry.hasError = true;
                allValid = false;
                continue;
            }

            resolvedPoints.Add(points[0]);
        }

        int expectedCount = 1 + deliveries.Count;
        if (!allValid || resolvedPoints.Count != expectedCount)
        {
            return false;
        }

        Console.WriteLine("All addresses found");
        return true;
    }

    private void ClearWarehouseAddressContent(object? sender, RoutedEventArgs e)
    {
        WarehouseAddress.Clear();
        WarehouseAddressError.Text = string.Empty;
        WarehouseAddressError.IsVisible = false;
    }

    private void ClearDeliveryAddressContent(object? sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is EnteredAddress item)
        {
            item.Address = string.Empty;
        }
    }

    private void OnClearAllClick(object? sender, RoutedEventArgs e)
    {
        WarehouseAddress.Clear();
        WarehouseAddressError.Text = string.Empty;
        WarehouseAddressError.IsVisible = false;

        deliveries.Clear();
        deliveries.Add(new EnteredAddress());
        deliveries.Add(new EnteredAddress());
        
        UpdateRemoveState();
    }
}