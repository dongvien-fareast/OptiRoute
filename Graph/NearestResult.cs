public class NearestResult
{
    public NodeData Node = null!;
    public double DistanceMeters;

    public NearestResult() { }

    public NearestResult(NodeData node, double distanceMeters)
    {
        this.Node = node;
        this.DistanceMeters = distanceMeters;
    }
}