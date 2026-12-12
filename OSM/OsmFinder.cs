using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace OptiRoute;
public class OsmFinder
{
    private const int delay = 1000;
    private static HttpClient httpClient = CreateClient();

    public static HttpClient CreateClient()
    {
        var client = new HttpClient();

        client.DefaultRequestHeaders.UserAgent.ParseAdd("OptiRouteApp/1.0 (student-project)");
        return client;
    }

    public List<WayPoint> FindAddress(string address)
    {
        var result = new List<WayPoint>();

        if (string.IsNullOrWhiteSpace(address))
        {
            return result;
        }

        string query = $"{address.Trim()}, Ho Chi Minh City";
        string url = $"https://nominatim.openstreetmap.org/search?format=jsonv2&q={Uri.EscapeDataString(query)}&addressdetails=1&limit=1";

        if (delay > 0)
        {
            Thread.Sleep(delay);
        }

        var items = httpClient.GetFromJsonAsync<NominatimPlace[]>(url).GetAwaiter().GetResult();

        if (items is null || items.Length == 0)
        {
            return result;
        }

        foreach (var item in items)
        {
            if (!double.TryParse(item.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) ||
                !double.TryParse(item.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out double lat))
            {
                continue;
            }

            result.Add(new WayPoint
            {
                lon = lon,
                lat = lat
            });
        }

        return result;
        
    }
}