using Microsoft.Data.SqlClient;
using ParkingControl.Models;

namespace ParkingControl.Data;

public class TariffRepository
{
    public List<Tariff> GetAll()
    {
        var result = new List<Tariff>();
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand(@"
            SELECT TariffId, Name, PricePerHour
            FROM Tariffs
            ORDER BY Name;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            result.Add(new Tariff
            {
                TariffId = r.GetInt32(0),
                Name = r.GetString(1),
                PricePerHour = r.GetDecimal(2)
            });
        }
        return result;
    }
}
