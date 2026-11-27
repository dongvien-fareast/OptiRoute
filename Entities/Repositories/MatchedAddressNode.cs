public class MatchedAddressNode
{
    public AddressRecord address = new();
    public NodeData nearestNode = new();
    public double distance = new();

    public MatchedAddressNode(){}
    public MatchedAddressNode(AddressRecord address, NodeData nearestNode, double distance)
    {
        this.address = address;
        this.nearestNode = nearestNode;
        this.distance = distance;
    }
}