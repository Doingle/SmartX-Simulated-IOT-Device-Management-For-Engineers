namespace SmartX.Api.Topology;

using SmartX.Api.Contracts;

/// <summary>
/// the warehouse east floor plan: zone rectangles, node positions and link quality rules for the mesh graph
/// </summary>
public static class MeshLayout
{
    #region Fields

    public const string GatewayId = "GATEWAY";
    public const string GatewayName = "Gateway - Shipping Office";
    public const double GatewayX = 114.0;
    public const double GatewayY = 50.0;
    public const int GatewayLocationNodeId = 9;
    public const double FloorWidthMetres = 120.0;
    public const double FloorHeightMetres = 60.0;

    private static readonly Dictionary<int, (string Name, int? ParentId, double X, double Y, double Width, double Height)> Zones =
        new Dictionary<int, (string Name, int? ParentId, double X, double Y, double Width, double Height)>
        {
            [1] = ("Warehouse East", null, 0, 0, 120, 60),
            [2] = ("Packing Floor", 1, 40, 0, 50, 60),
            [3] = ("Pack Station 1", 2, 45, 5, 15, 15),
            [4] = ("Pack Station 2", 2, 45, 40, 15, 15),
            [5] = ("Pack Station 3", 2, 70, 20, 15, 20),
            [6] = ("Receiving", 1, 0, 0, 40, 60),
            [7] = ("Conveyor Segment A", 6, 5, 5, 30, 20),
            [8] = ("Conveyor Segment B", 6, 5, 35, 30, 20),
            [9] = ("Shipping Dock", 1, 90, 0, 30, 60),
            [10] = ("Dispatch Lane 1", 9, 95, 20, 20, 20)
        };

    private static readonly Dictionary<string, (double X, double Y)> Positions =
        new Dictionary<string, (double X, double Y)>(StringComparer.OrdinalIgnoreCase)
        {
            ["AA:BB:CC:00:00:01"] = (76, 26),
            ["AA:BB:CC:00:00:02"] = (52, 12),
            ["AA:BB:CC:00:00:03"] = (65, 50),
            ["AA:BB:CC:00:00:04"] = (62, 8),
            ["AA:BB:CC:00:00:05"] = (20, 45),
            ["AA:BB:CC:00:00:06"] = (82, 34),
            ["AA:BB:CC:00:00:07"] = (30, 50),
            ["AA:BB:CC:00:00:08"] = (18, 15),
            ["AA:BB:CC:00:00:09"] = (79, 22),
            ["AA:BB:CC:00:00:0A"] = (100, 26),
            ["AA:BB:CC:00:00:0B"] = (108, 34),
            ["AA:BB:CC:00:00:0C"] = (73, 37),
            ["AA:BB:CC:00:00:0D"] = (12, 52),
            ["AA:BB:CC:00:01:01"] = (96, 48),
            ["AA:BB:CC:00:01:02"] = (88, 30),
            ["AA:BB:CC:00:01:03"] = (60, 30),
            ["AA:BB:CC:00:01:04"] = (40, 30),
            ["AA:BB:CC:00:01:05"] = (22, 20),
            ["AA:BB:CC:00:01:06"] = (28, 40)
        };

    #endregion

    #region Methods

    //------------------------------
    // this method returns the fixed floor plan position for a seeded device or computes a deterministic zone offset for new devices
    // returns the X and Y coordinates in metres clamped to the floor plan
    public static (double X, double Y) PositionFor(string macAddress, int locationNodeId)
    {

        if (Positions.TryGetValue(macAddress, out (double X, double Y) fixedPos))
        {
            return fixedPos;
        }

        double centreX = FloorWidthMetres / 2.0;
        double centreY = FloorHeightMetres / 2.0;
        if (Zones.TryGetValue(locationNodeId, out (string Name, int? ParentId, double X, double Y, double Width, double Height) zone))
        {
            centreX = zone.X + (zone.Width / 2.0);
            centreY = zone.Y + (zone.Height / 2.0);
        }

        int hashX = 0;
        int hashY = 0;
        string upper = (macAddress ?? string.Empty).ToUpperInvariant();
        for (int i = 0; i < upper.Length; i++)
        {
            hashX = (hashX + (upper[i] * 31)) % 9;
            hashY = (hashY + (upper[i] * 17)) % 9;
        }

        double x = Math.Clamp(centreX + (hashX - 4), 1.0, FloorWidthMetres - 1.0);
        double y = Math.Clamp(centreY + (hashY - 4), 1.0, FloorHeightMetres - 1.0);
        return (x, y);

    }

    //------------------------------
    // this method scores wireless link quality between two zones; relays have better antennas and shelving between zones weakens signals
    // returns a quality factor between 0.70 and 1.0
    public static double LinkQuality(int locationA, int locationB, bool eitherIsRelay)
    {

        double quality;
        if (locationA == locationB)
        {
            quality = 0.95;
        }
        else if (AreRelatedZones(locationA, locationB))
        {
            quality = 0.85;
        }
        else
        {
            quality = 0.70;
        }

        // this if statement rewards links involving a relay because relays carry higher gain antennas
        if (eitherIsRelay)
        {
            quality += 0.05;
        }

        return Math.Min(1.0, quality);

    }

    //------------------------------
    // this method looks up the display name for a floor plan zone id
    // returns the zone name or Unassigned
    public static string ZoneName(int locationNodeId)
    {

        return Zones.TryGetValue(locationNodeId, out (string Name, int? ParentId, double X, double Y, double Width, double Height) zone)
            ? zone.Name
            : "Unassigned";

    }

    //------------------------------
    // this method returns all ten floor plan zones as DTOs for the topology endpoint
    // returns the ordered list of zones
    public static List<ZoneDto> GetZones()
    {

        List<ZoneDto> list = new List<ZoneDto>(Zones.Count);
        foreach (KeyValuePair<int, (string Name, int? ParentId, double X, double Y, double Width, double Height)> pair in Zones)
        {
            list.Add(new ZoneDto
            {
                LocationNodeId = pair.Key,
                Name = pair.Value.Name,
                ParentId = pair.Value.ParentId,
                X = pair.Value.X,
                Y = pair.Value.Y,
                Width = pair.Value.Width,
                Height = pair.Value.Height
            });
        }

        list.Sort((a, b) => a.LocationNodeId.CompareTo(b.LocationNodeId));
        return list;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method checks whether one zone is the parent of the other or both share the same parent
    // returns true when the zones sit in the same warehouse area
    private static bool AreRelatedZones(int locationA, int locationB)
    {

        if (!Zones.TryGetValue(locationA, out (string Name, int? ParentId, double X, double Y, double Width, double Height) zoneA)
            || !Zones.TryGetValue(locationB, out (string Name, int? ParentId, double X, double Y, double Width, double Height) zoneB))
        {
            return false;
        }

        return zoneA.ParentId == locationB
            || zoneB.ParentId == locationA
            || (zoneA.ParentId.HasValue && zoneA.ParentId == zoneB.ParentId);

    }

    #endregion
}
//------------------------------EOF------------------------------\\

