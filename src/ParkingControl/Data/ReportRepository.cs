using Microsoft.Data.SqlClient;
using ParkingControl.Models;

namespace ParkingControl.Data;

public class ReportRepository
{
    public List<ReportRow> GetZoneReport(DateTime from, DateTime to)
    {
        var result = new List<ReportRow>();
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand(@"
            WITH SpaceStats AS (
                SELECT z.ZoneId, z.Name,
                       COUNT(s.SpaceId) AS TotalSpaces,
                       COUNT(ps.SessionId) AS OccupiedSpaces
                FROM ParkingZones z
                LEFT JOIN ParkingSpaces s ON s.ZoneId = z.ZoneId AND s.IsActive = 1
                LEFT JOIN ParkingSessions ps ON ps.SpaceId = s.SpaceId AND ps.ExitTime IS NULL
                GROUP BY z.ZoneId, z.Name
            ),
            PaymentStats AS (
                SELECT s.ZoneId,
                       COUNT(*) AS SessionCount,
                       SUM(p.Amount) AS AccruedPayments,
                       AVG(CAST(DATEDIFF(MINUTE, ps.EntryTime, ps.ExitTime) AS DECIMAL(10,2))) AS AverageMinutes
                FROM Payments p
                JOIN ParkingSessions ps ON ps.SessionId = p.SessionId
                JOIN ParkingSpaces s ON s.SpaceId = ps.SpaceId
                WHERE p.PaidAt >= @From
                  AND p.PaidAt < DATEADD(DAY, 1, @To)
                GROUP BY s.ZoneId
            )
            SELECT ss.Name,
                   ss.TotalSpaces,
                   ss.OccupiedSpaces,
                   ISNULL(ps.SessionCount, 0) AS SessionCount,
                   ISNULL(ps.AccruedPayments, 0) AS AccruedPayments,
                   ISNULL(ps.AverageMinutes, 0) AS AverageMinutes
            FROM SpaceStats ss
            LEFT JOIN PaymentStats ps ON ps.ZoneId = ss.ZoneId
            ORDER BY ss.Name;", conn);
        cmd.Parameters.AddWithValue("@From", from.Date);
        cmd.Parameters.AddWithValue("@To", to.Date);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            result.Add(new ReportRow
            {
                ZoneName = r.GetString(0),
                TotalSpaces = r.GetInt32(1),
                OccupiedSpaces = r.GetInt32(2),
                SessionCount = r.GetInt32(3),
                AccruedPayments = r.IsDBNull(4) ? 0m : r.GetDecimal(4),
                AverageDurationMinutes = r.IsDBNull(5) ? 0m : r.GetDecimal(5)
            });
        }
        return result;
    }
}
