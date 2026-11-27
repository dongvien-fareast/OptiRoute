using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using BruTile.Wms;

public class OsmFinder
{
    private const int delayMilliseconds = 1000;
    private static HttpClient httpClient = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OptiRouteApp/1.0 (student-project)");
        return client;
    }

    public List<AddressRecord> GetCoordinateFromAddress(string address)
    {
        string searchQuery = $"{address.Trim()}, Ho Chi Minh City";
        string url = $"https://nominatim.openstreetmap.org/search?format=jsonv2&q={Uri.EscapeDataString(searchQuery)}&addressdetails=1&limit=1";

        var addressList = new List<AddressRecord>();

        if (string.IsNullOrWhiteSpace(address))
        {
            return addressList;
        }

        if (delayMilliseconds > 0)
        {
            Thread.Sleep(delayMilliseconds);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = httpClient.Send(request);

        if (!response.IsSuccessStatusCode)
        {
            return addressList;
        }

        string jsonResponse = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        using var doc = JsonDocument.Parse(jsonResponse);
        var root = doc.RootElement;

        if (root.ValueKind != JsonValueKind.Array
            || root.GetArrayLength() == 0)
        {
            return addressList;
        }

        int id = 1;

        foreach(var item in root.EnumerateArray())
        {
            string latStr = item.TryGetProperty("lat", out var latProp) ? latProp.GetString() ?? "0" : "0";
            string lonStr = item.TryGetProperty("lon", out var lonProp) ? lonProp.GetString() ?? "0" : "0";

            if (double.TryParse(latStr, CultureInfo.InvariantCulture, out double lat)
                && double.TryParse(lonStr, CultureInfo.InvariantCulture, out double lon))
            {
                string displayName = item.TryGetProperty("display_name", out var d)
                                    && !string.IsNullOrEmpty(d.GetString())
                                    ? d.GetString()!
                                    : address.Trim();

                addressList.Add(new AddressRecord(
                    id++,
                    displayName,
                    lon,
                    lat
                ));
            }
        }

        return addressList;
    }

    public List<AddressRecord> GetCoordinatesFromAddresses(IEnumerable<string> addresses)
    {
        var allAddresses = new List<AddressRecord>();

        if (addresses == null)
        {
            Console.WriteLine("[OsmFinder]: The address list is null");
            return allAddresses;
        }

        int nextId = 1;

        Console.WriteLine("-----------------[OsmFinder]----------------");

        foreach (string addr in addresses)
        {
            List<AddressRecord> found = GetCoordinateFromAddress(addr);

            if (found.Count == 0)
            {
                Console.WriteLine($"[OsmFinder]: Not found for '{addr.Trim()}'");
                continue;
            }

            foreach (var rec in found)
            {
                var item = new AddressRecord(
                    nextId++,
                    rec.address,
                    rec.lon,
                    rec.lat
                );

                allAddresses.Add(item);

                Console.WriteLine($"#{item.id}");
                Console.WriteLine($"{item.address}");
                Console.WriteLine($"Lon = {item.lon}, Lat = {item.lat}\n");
            }
        }

        Console.WriteLine($"[OsmFinder] Total of address: {allAddresses.Count}");

        return allAddresses;
    }
}