using System.Collections.Generic;
using Mapsui.Styles;
using OptiRoute.Grap;

namespace OptiRoute;

public class RouteSegmentStyle
{
    public List<NodeData> Nodes { get; set; } = new();
    public Color Color { get; set; } = Color.Blue;
    public double Width { get; set; } = 5;
}