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

        var features = new List<IFeature>();
        int totalPins = results.Count;

        for (int i = 0; i < totalPins; i++)
        {
            var result = results[i];
            var lonLatMercator = SphericalMercator.FromLonLat(result.lon, result.lat);
            var mPoint = new MPoint(lonLatMercator.x, lonLatMercator.y);
            var feature = new PointFeature(mPoint);
            feature["Label"] = result;

            Color pinColor = RouteColorGenerator.FromLegProgress(i, totalPins);

            var pinStyle = new SymbolStyle
            {
                Fill = new Brush(pinColor),
                Outline = new Pen(Color.White, 2),
                SymbolScale = 1.2,
                SymbolType = SymbolType.Ellipse
            };

            var numberStyle = CreatePinNumberStyle(i);

            feature.Styles.Add(pinStyle);
            feature.Styles.Add(numberStyle);
            features.Add(feature);
        }

        var pinLayer = new MemoryLayer
        {
            Features = features,
            Name = "PinsLayer"
        };

        var existingLayer = mapControl.Map.Layers.FirstOrDefault(l => l.Name == "PinsLayer");
        if (existingLayer != null)
        {
            mapControl.Map.Layers.Remove(existingLayer);
        }

        mapControl.Map.Layers.Add(pinLayer);

        if (results.Count > 0)
        {
            var firstPoint = results[0];
            var firstMercator = SphericalMercator.FromLonLat(firstPoint.lon, firstPoint.lat);
            var targetPoint = new MPoint(firstMercator.x, firstMercator.y);

            var resolutions = mapControl.Map.Navigator.Resolutions;
            int safeZoomIndex = Math.Clamp(zoomLevel, 0, resolutions.Count - 1);

            mapControl.Map.Navigator.CenterOnAndZoomTo(targetPoint, resolutions[safeZoomIndex]);
        }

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