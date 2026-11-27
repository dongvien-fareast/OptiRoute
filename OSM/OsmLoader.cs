using System;
using System.Collections.Generic;
using System.IO;
using ExCSS;
using OsmSharp;
using OsmSharp.API;
using OsmSharp.Streams;

public class OsmLoader
{
    public List<NodeData> NodeList = new();
    public List<WayData> WayList = new();

    public void LoadDataFromFile(string path)
    {
        NodeList.Clear();
        WayList.Clear();

        if (!File.Exists(path))
        {
            Console.WriteLine("File Not Found");
            return;
        }

        using var stream = File.OpenRead(path);
        var source = new PBFOsmStreamSource(stream);

        foreach (var e in source)
        {
            //Load Node
            if (e.Type == OsmGeoType.Node && e is Node node)
            {
                if (node.Id is null
                    || node.Longitude is null
                    || node.Latitude is null)
                {
                    continue;
                }

                NodeList.Add(new NodeData (
                    node.Id.Value,
                    "node",
                    node.Longitude.Value,
                    node.Latitude.Value
                ));
            }
            // Load Way
            else if (e.Type == OsmGeoType.Way && e is Way way)
            {
                if (way.Id is null ||
                    way.Nodes is null ||
                    way.Nodes.Length < 2)
                {
                    continue;
                }

                if (way.Tags is null ||
                    !way.Tags.ContainsKey("highway"))
                {
                    continue;
                }

                bool isOneWay = false;
                bool isReverseOneWay = false;

                if (way.Tags.TryGetValue("oneway", out var onewayVal) && onewayVal != null)
                {
                    string v = onewayVal.Trim().ToLowerInvariant();
                    if (v == "yes" || v == "1" || v == "true")
                    {
                        isOneWay = true;
                    }
                    else if (v == "-1" || v == "reverse")
                    {
                        isReverseOneWay = true;
                    }
                }
                else if (way.Tags.TryGetValue("junction", out var junctionVal) &&
                         junctionVal?.Trim().ToLowerInvariant() == "roundabout")
                {
                    isOneWay = true;
                }

                var wayNodes = new List<long>(way.Nodes.Length);
                if (isReverseOneWay)
                {
                    for (int i = way.Nodes.Length - 1; i >= 0; i--)
                    {
                        wayNodes.Add(way.Nodes[i]);
                    }
                }
                else
                {
                    foreach (long nodeId in way.Nodes)
                    {
                        wayNodes.Add(nodeId);
                    }
                }

                bool isTwoWay = !isOneWay && !isReverseOneWay;

                WayList.Add(new WayData(
                    way.Id.Value,
                    "way",
                    isTwoWay,
                    wayNodes
                ));
            }
        }

        Console.WriteLine("-----------------[OsmLoader]----------------");
        Console.WriteLine("Number of Nodes: " + NodeList.Count);
        Console.WriteLine("Number of Ways: " + WayList.Count);
    }
}