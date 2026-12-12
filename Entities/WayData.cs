using System.Collections.Generic;

public class WayData
{
    public long id;
    public bool isTwoWay = true;
    public List<long> Nodes = new List<long>();

    public WayData(){}
    public WayData(long id, bool isTwoWay, List<long> Nodes)
    {
        this.id = id;
        this.isTwoWay = isTwoWay;
        this.Nodes = Nodes;
    }
}