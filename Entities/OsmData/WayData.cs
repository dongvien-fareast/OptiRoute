using System.Collections.Generic;

public class WayData
{
    public long osmId;
    public string osmType = "way";
    public bool isTwoWay = true;
    public List<long> Nodes = new List<long>();

    public WayData(){}
    public WayData (long osmId, string osmType, bool isTwoWay, List<long> nodes)
    {
        this.osmId = osmId;
        this.osmType = osmType;
        this.isTwoWay = isTwoWay;
        this.Nodes = nodes;
    }
}