using Microsoft.Data.SqlClient;
using ParkingControl.Models;

namespace ParkingControl.Data;

public class ClientRepository
{
    public List<Client> Search(string? text)
    {
        var result = new List<Client>();
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand(@"
            SELECT c.ClientId, c.FullName, c.Phone, c.Email, COUNT(v.VehicleId)
            FROM Clients c
            LEFT JOIN Vehicles v ON v.ClientId = c.ClientId
            WHERE (@Text IS NULL OR c.FullName LIKE @Pattern OR c.Phone LIKE @Pattern)
            GROUP BY c.ClientId, c.FullName, c.Phone, c.Email
            ORDER BY c.FullName;", conn);
        cmd.Parameters.AddWithValue("@Text", (object?)text ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Pattern", $"%{text ?? ""}%");
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            result.Add(new Client
            {
                ClientId = r.GetInt32(0),
                FullName = r.GetString(1),
                Phone = r.GetString(2),
                Email = r.IsDBNull(3) ? null : r.GetString(3),
                VehicleCount = r.GetInt32(4)
            });
        }
        return result;
    }

    public void Insert(Client client)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand(@"
            INSERT INTO Clients (FullName, Phone, Email)
            VALUES (@FullName, @Phone, @Email);", conn);
        cmd.Parameters.AddWithValue("@FullName", client.FullName);
        cmd.Parameters.AddWithValue("@Phone", client.Phone);
        cmd.Parameters.AddWithValue("@Email", (object?)client.Email ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void Update(Client client)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand(@"
            UPDATE Clients
            SET FullName = @FullName, Phone = @Phone, Email = @Email
            WHERE ClientId = @ClientId;", conn);
        cmd.Parameters.AddWithValue("@ClientId", client.ClientId);
        cmd.Parameters.AddWithValue("@FullName", client.FullName);
        cmd.Parameters.AddWithValue("@Phone", client.Phone);
        cmd.Parameters.AddWithValue("@Email", (object?)client.Email ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand("DELETE FROM Clients WHERE ClientId = @ClientId;", conn);
        cmd.Parameters.AddWithValue("@ClientId", id);
        cmd.ExecuteNonQuery();
    }

    public bool ExistsPhone(string phone, int? excludedClientId)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand(@"
            SELECT COUNT(*)
            FROM Clients
            WHERE Phone = @Phone AND (@ExcludedId IS NULL OR ClientId <> @ExcludedId);", conn);
        cmd.Parameters.AddWithValue("@Phone", phone);
        cmd.Parameters.AddWithValue("@ExcludedId", (object?)excludedClientId ?? DBNull.Value);
        return (int)cmd.ExecuteScalar()! > 0;
    }

    public bool HasVehicles(int clientId)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var cmd = new SqlCommand("SELECT COUNT(*) FROM Vehicles WHERE ClientId = @ClientId;", conn);
        cmd.Parameters.AddWithValue("@ClientId", clientId);
        return (int)cmd.ExecuteScalar()! > 0;
    }
}
