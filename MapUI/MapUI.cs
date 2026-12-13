using System;
using System.Collections.Generic;
using System.Linq;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling;
using Mapsui.UI.Avalonia;
using NetTopologySuite.Geometries;

namespace OptiRoute;

public class MapUI
{
    private List<(WayPoint wp, int index, int total)> allPins = new();
    private MemoryLayer? pinLayer;
    private double lastResolution = -1;
    private const double ClusterPixels = 60;

    private double lon = 106.7009;
    private double lat = 10.7769;
    private Map map = new Map();
    public void DrawTheMap(MapControl mapControl)
    {
        map.Layers.Add(OpenStreetMap.CreateTileLayer());
        mapControl.Map = map;

        var mercator = SphericalMercator.FromLonLat(lon, lat);
        var centerPoint = new MPoint(mercator.x, mercator.y);
        var zoomResolution = map.Navigator.Resolutions[15];

        map.Navigator.CenterOnAndZoomTo(centerPoint, zoomResolution);
    }

    public void ZoomIn()
    {
        map.Navigator.ZoomIn();
    }

    public void ZoomOut()
    {
        map.Navigator.ZoomOut();
    }

    public void BackToCenter()
    {
        var mercator = SphericalMercator.FromLonLat(lon, lat);
        var centerPoint = new MPoint(mercator.x, mercator.y);

        map.Navigator.CenterOn(centerPoint);
    }

    public void BackToWareHouse()
    {
        
    }

    public void AddPinsToMap(MapControl mapControl, List<WayPoint> results, int zoomLevel = 15)
    {
        if (mapControl?.Map == null || results == null)
            return;

        allPins = results.Select((wp, i) => (wp, i, results.Count)).ToList();

        var old = mapControl.Map.Layers.FirstOrDefault(l => l.Name == "PinsLayer");
        if (old != null) mapControl.Map.Layers.Remove(old);

        pinLayer = new MemoryLayer { Name = "PinsLayer" };
        mapControl.Map.Layers.Add(pinLayer);

        mapControl.Map.Navigator.ViewportChanged -= OnViewportChanged;
        mapControl.Map.Navigator.ViewportChanged += OnViewportChanged;

        if (results.Count > 0)
        {
            var first = SphericalMercator.FromLonLat(results[0].lon, results[0].lat);
            var resolutions = mapControl.Map.Navigator.Resolutions;
            int safeZoomIndex = Math.Clamp(zoomLevel, 0, resolutions.Count - 1);
            mapControl.Map.Navigator.CenterOnAndZoomTo(new MPoint(first.x, first.y), resolutions[safeZoomIndex]);
        }

        lastResolution = -1;
        RebuildClusters(mapControl.Map);
        mapControl.Map.Refresh();
    }

    public void AddRouteToMap(MapControl mapControl, IEnumerable<NodeData> routeNodes)
    {
        if (mapControl?.Map == null || routeNodes == null)
            return;

        var coordinates = new List<Coordinate>();

        foreach (var node in routeNodes)
        {
            if (node == null)
                continue;

            var mercator = SphericalMercator.FromLonLat(node.lon, node.lat);
            coordinates.Add(new Coordinate(mercator.x, mercator.y));
        }

        var existingLayer = mapControl.Map.Layers.FirstOrDefault(l => l.Name == "RouteLayer");
        if (existingLayer != null)
        {
            mapControl.Map.Layers.Remove(existingLayer);
        }

        if (coordinates.Count < 2)
        {
            mapControl.Map.Refresh();
            return;
        }

        var lineString = new LineString(coordinates.ToArray());
        var routeFeature = new GeometryFeature(lineString)
        {
            Styles =
            {
                new VectorStyle
                {
                    Line = new Pen(new Color(0, 122, 255), 5)
                }
            }
        };

        var routeLayer = new MemoryLayer
        {
            Features = new[] { routeFeature },
            Name = "RouteLayer"
        };

        mapControl.Map.Layers.Add(routeLayer);
        mapControl.Map.Refresh();
    }

    public void AddRouteSegmentsToMap(MapControl mapControl, IEnumerable<RouteSegmentStyle> segments)
    {
        if (mapControl?.Map == null || segments == null)
            return;

        var features = new List<IFeature>();

        foreach (var segment in segments)
        {
            if (segment?.Nodes == null)
                continue;

            var coordinates = new List<Coordinate>();

            foreach (var node in segment.Nodes)
            {
                if (node == null)
                    continue;

                var mercator = SphericalMercator.FromLonLat(node.lon, node.lat);
                coordinates.Add(new Coordinate(mercator.x, mercator.y));
            }

            if (coordinates.Count < 2)
                continue;

            var lineString = new LineString(coordinates.ToArray());
            var feature = new GeometryFeature(lineString)
            {
                Styles =
                {
                    new VectorStyle
                    {
                        Line = new Pen(segment.Color, segment.Width)
                    }
                }
            };

            features.Add(feature);
        }

        var existingLayer = mapControl.Map.Layers.FirstOrDefault(l => l.Name == "RouteLayer");
        if (existingLayer != null)
        {
            mapControl.Map.Layers.Remove(existingLayer);
        }

        if (features.Count > 0)
        {
            var routeLayer = new MemoryLayer
            {
                Features = features,
                Name = "RouteLayer"
            };

            mapControl.Map.Layers.Add(routeLayer);
        }

        mapControl.Map.Refresh();
    }

    private void OnViewportChanged(object? sender, ViewportChangedEventArgs e)
    {
        double res = map.Navigator.Viewport.Resolution;
        if (Math.Abs(res - lastResolution) < 1e-6) return; // only panning, skip
        RebuildClusters(map);
    }

    private void RebuildClusters(Map m)
    {
        if (pinLayer == null) return;

        double res = m.Navigator.Viewport.Resolution;
        lastResolution = res;
        double cell = ClusterPixels * res;

        var buckets = new Dictionary<(long, long), List<(MPoint p, int index, int total)>>();
        foreach (var (wp, index, total) in allPins)
        {
            var merc = SphericalMercator.FromLonLat(wp.lon, wp.lat);
            var key = ((long)Math.Floor(merc.x / cell), (long)Math.Floor(merc.y / cell));
            if (!buckets.TryGetValue(key, out var list))
                buckets[key] = list = new();
            list.Add((new MPoint(merc.x, merc.y), index, total));
        }

        var features = new List<IFeature>();
        foreach (var group in buckets.Values)
        {
            if (group.Count == 1)
            {
                var (p, i, total) = group[0];
                var f = new PointFeature(p);
                f.Styles.Add(new SymbolStyle
                {
                    Fill = new Brush(RouteColorGenerator.FromLegProgress(i, total)),
                    Outline = new Pen(Color.White, 2),
                    SymbolScale = 1.2,
                    SymbolType = SymbolType.Ellipse
                });
                f.Styles.Add(CreatePinNumberStyle(i));
                features.Add(f);
            }
            else
            {
                var center = new MPoint(group.Average(g => g.p.X), group.Average(g => g.p.Y));
                var f = new PointFeature(center);
                f.Styles.Add(new SymbolStyle
                {
                    Fill = new Brush(new Color(0, 122, 255)),
                    Outline = new Pen(Color.White, 3),
                    SymbolScale = 1.2 + Math.Min(group.Count, 20) * 0.04,
                    SymbolType = SymbolType.Ellipse
                });
                f.Styles.Add(CreateClusterLabel(group.Count));
                features.Add(f);
            }
        }

        pinLayer.Features = features;
        pinLayer.DataHasChanged();
    }

    private static LabelStyle CreateClusterLabel(int count)
    {
        var style = CreatePinNumberStyle(count);
        style.Text = count.ToString();
        return style;
    }

    private static LabelStyle CreatePinNumberStyle(int pinNumber)
    {
        return new LabelStyle
        {
            Text = pinNumber.ToString(),
            ForeColor = Color.White,
            BackColor = null,
            Halo = new Pen(new Color(0, 0, 0, 180), 1.5),
            Font = new Font
            {
                Size = 11,
                Bold = true
            },
            HorizontalAlignment = LabelStyle.HorizontalAlignmentEnum.Center,
            VerticalAlignment = LabelStyle.VerticalAlignmentEnum.Center,
            Offset = new Offset(0, 0),
            CollisionDetection = false
        };
    }
}