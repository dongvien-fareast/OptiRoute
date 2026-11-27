public class AddressRecord
{
    public long id;
    public string address = string.Empty;
    public double lon;
    public double lat;

    public AddressRecord(){}
    public AddressRecord(long id, string address, double lon, double lat)
    {
        this.id = id;
        this.address = address;
        this.lon = lon;
        this.lat = lat;
    }
}