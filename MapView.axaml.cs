using Avalonia.Controls;
using Mapsui;
using Mapsui.Projections;
using Mapsui.UI.Avalonia;

namespace OptiRoute;

public partial class MapView : UserControl
{
    private readonly MapUI mapUI = new MapUI();
    public MapUI MapUI => mapUI;
    private double warehouseLon = 106.7009;
    private double warehouseLat = 10.7769;
    private bool hasWarehouse;

    public MapView()
    {
        InitializeComponent();
        mapUI.DrawTheMap(Map);
    }

    public void SetWarehouseLocation(double lon, double lat)
    {
        warehouseLon = lon;
        warehouseLat = lat;
        hasWarehouse = true;
    }

    private void OnZoomInClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        mapUI.ZoomIn();
    }

    private void OnZoomOutClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        mapUI.ZoomOut();
    }

    private void BackToWarehouse(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!hasWarehouse)
        {
            mapUI.BackToCenter();
            return;
        }

        var mercator = SphericalMercator.FromLonLat(warehouseLon, warehouseLat);
        var warehousePoint = new MPoint(mercator.x, mercator.y);
        var resolutions = Map.Map?.Navigator.Resolutions;

        if (resolutions != null && resolutions.Count > 15)
        {
            Map.Map?.Navigator.CenterOnAndZoomTo(warehousePoint, resolutions[15]);
        }
        else
        {
            Map.Map?.Navigator.CenterOn(warehousePoint);
        }
    }
}