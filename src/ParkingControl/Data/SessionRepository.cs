using System.Data;
using Microsoft.Data.SqlClient;
using ParkingControl.Models;

namespace ParkingControl.Data;

public class SessionRepository
{
    public List<ParkingSession> Search(string? text, bool onlyActive)
    {
        var list = new List<ParkingSession>();
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        var pattern = string.IsNullOrWhiteSpace(text) ? null : $"%{text.Trim()}%";
        var cmd = new SqlCommand(@"
            SELECT ps.SessionId, ps.VehicleId, ps.SpaceId, ps.TariffId,
                   ps.EntryTime, ps.ExitTime, ps.TotalCost,
                   v.PlateNumber, s.SpaceNumber, t.Name
            FROM ParkingSessions ps
            JOIN Vehicles v      ON v.VehicleId = ps.VehicleId
            JOIN ParkingSpaces s ON s.SpaceId   = ps.SpaceId
            JOIN Tariffs t       ON t.TariffId  = ps.TariffId
            WHERE (@OnlyActive = 0 OR ps.ExitTime IS NULL)
              AND (@Pattern IS NULL OR v.PlateNumber LIKE @Pattern OR s.SpaceNumber LIKE @Pattern)
            ORDER BY ps.EntryTime DESC;", conn);
        cmd.Parameters.AddWithValue("@OnlyActive", onlyActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@Pattern", (object?)pattern ?? DBNull.Value);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ParkingSession
            {
                SessionId = r.GetInt32(0),
                VehicleId = r.GetInt32(1),
                SpaceId = r.GetInt32(2),
                TariffId = r.GetInt32(3),
                EntryTime = r.GetDateTime(4),
                ExitTime = r.IsDBNull(5) ? null : r.GetDateTime(5),
                TotalCost = r.IsDBNull(6) ? null : r.GetDecimal(6),
                PlateNumber = r.GetString(7),
                SpaceNumber = r.GetString(8),
                TariffName = r.GetString(9)
            });
        }
        return list;
    }

    public int OpenSessionWithLock(int vehicleId, int spaceId, int tariffId)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        using var transaction = conn.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using (var spaceCommand = new SqlCommand(@"
                SELECT COUNT(*)
                FROM ParkingSpaces WITH (UPDLOCK, HOLDLOCK)
                WHERE SpaceId = @SpaceId AND IsActive = 1;", conn, transaction))
            {
                spaceCommand.Parameters.AddWithValue("@SpaceId", spaceId);
                if ((int)spaceCommand.ExecuteScalar()! == 0)
                    throw new InvalidOperationException("Выбранное место недоступно.");
            }

            using (var busySpaceCommand = new SqlCommand(@"
                SELECT COUNT(*)
                FROM ParkingSessions WITH (UPDLOCK, HOLDLOCK)
                WHERE SpaceId = @SpaceId AND ExitTime IS NULL;", conn, transaction))
            {
                busySpaceCommand.Parameters.AddWithValue("@SpaceId", spaceId);
                if ((int)busySpaceCommand.ExecuteScalar()! > 0)
                    throw new InvalidOperationException("Место уже занято.");
            }

            using (var activeVehicleCommand = new SqlCommand(@"
                SELECT COUNT(*)
                FROM ParkingSessions WITH (UPDLOCK, HOLDLOCK)
                WHERE VehicleId = @VehicleId AND ExitTime IS NULL;", conn, transaction))
            {
                activeVehicleCommand.Parameters.AddWithValue("@VehicleId", vehicleId);
                if ((int)activeVehicleCommand.ExecuteScalar()! > 0)
                    throw new InvalidOperationException("У автомобиля уже есть активная сессия.");
            }

            using var insertCommand = new SqlCommand(@"
                INSERT INTO ParkingSessions (VehicleId, SpaceId, TariffId, EntryTime)
                OUTPUT INSERTED.SessionId
                VALUES (@VehicleId, @SpaceId, @TariffId, SYSDATETIME());", conn, transaction);
            insertCommand.Parameters.AddWithValue("@VehicleId", vehicleId);
            insertCommand.Parameters.AddWithValue("@SpaceId", spaceId);
            insertCommand.Parameters.AddWithValue("@TariffId", tariffId);
            var sessionId = (int)insertCommand.ExecuteScalar()!;

            transaction.Commit();
            return sessionId;
        }
        catch
        {
            if (transaction.Connection is not null)
                transaction.Rollback();
            throw;
        }
    }

    public decimal CloseSession(int sessionId)
    {
        using var conn = DbConnectionFactory.Create();
        conn.Open();
        using var transaction = conn.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            DateTime entryTime;
            DateTime? exitTime;
            decimal pricePerHour;
            DateTime currentTime;

            using (var readCommand = new SqlCommand(@"
                SELECT ps.EntryTime, ps.ExitTime, t.PricePerHour, SYSDATETIME()
                FROM ParkingSessions ps WITH (UPDLOCK, HOLDLOCK)
                JOIN Tariffs t ON t.TariffId = ps.TariffId
                WHERE ps.SessionId = @SessionId;", conn, transaction))
            {
                readCommand.Parameters.AddWithValue("@SessionId", sessionId);
                using var r = readCommand.ExecuteReader();
                if (!r.Read())
                    throw new InvalidOperationException("Сессия не найдена.");
                entryTime = r.GetDateTime(0);
                exitTime = r.IsDBNull(1) ? null : r.GetDateTime(1);
                pricePerHour = r.GetDecimal(2);
                currentTime = r.GetDateTime(3);
            }

            if (exitTime is not null)
                throw new InvalidOperationException("Сессия уже закрыта.");

            var exit = currentTime;
            if (exit <= entryTime)
                throw new InvalidOperationException("Время выезда должно быть позже времени въезда.");

            var hours = (decimal)(exit - entryTime).TotalHours;
            var totalCost = Math.Round(hours * pricePerHour, 2, MidpointRounding.AwayFromZero);

            using (var updateCommand = new SqlCommand(@"
                UPDATE ParkingSessions
                SET ExitTime = @ExitTime, TotalCost = @TotalCost
                WHERE SessionId = @SessionId AND ExitTime IS NULL;", conn, transaction))
            {
                updateCommand.Parameters.AddWithValue("@ExitTime", exit);
                updateCommand.Parameters.AddWithValue("@TotalCost", totalCost);
                updateCommand.Parameters.AddWithValue("@SessionId", sessionId);
                if (updateCommand.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Сессия уже закрыта.");
            }

            using (var paymentCommand = new SqlCommand(@"
                INSERT INTO Payments (SessionId, Amount, PaidAt)
                VALUES (@SessionId, @Amount, @PaidAt);", conn, transaction))
            {
                paymentCommand.Parameters.AddWithValue("@SessionId", sessionId);
                paymentCommand.Parameters.AddWithValue("@Amount", totalCost);
                paymentCommand.Parameters.AddWithValue("@PaidAt", exit);
                paymentCommand.ExecuteNonQuery();
            }

            transaction.Commit();
            return totalCost;
        }
        catch
        {
            if (transaction.Connection is not null)
                transaction.Rollback();
            throw;
        }
    }
}
