public class NodeData
{
    public long osmId;
    public string osmType = "node";
    public double lon;
    public double lat;

    public NodeData(){}
    public NodeData (long osmId, string osmType, double lon, double lat)
    {
        this.osmId = osmId;
        this.osmType = osmType;
        this.lon = lon;
        this.lat = lat;
    }
}