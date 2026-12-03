using ParkingControl.Data;
using ParkingControl.Models;

namespace ParkingControl.Services;

public class ParkingService
{
    private readonly ClientRepository _clients = new();
    private readonly VehicleRepository _vehicles = new();
    private readonly SpaceRepository _spaces = new();
    private readonly SessionRepository _sessions = new();
    private readonly TariffRepository _tariffs = new();
    private readonly ReportRepository _reports = new();

    public List<Client> SearchClients(string? text) => _clients.Search(text);
    public List<Vehicle> SearchVehicles(string? text) => _vehicles.Search(text);
    public List<ParkingSpace> GetFreeSpaces() => _spaces.GetFree();
    public List<ParkingSession> SearchSessions(string? text, bool onlyActive) => _sessions.Search(text, onlyActive);
    public List<Tariff> GetTariffs() => _tariffs.GetAll();

    public List<ReportRow> GetReport(DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
            throw new InvalidOperationException("Начало периода не может быть позже окончания.");
        return _reports.GetZoneReport(from, to);
    }

    public void SaveClient(Client client)
    {
        client.FullName = client.FullName.Trim();
        client.Phone = client.Phone.Trim();
        client.Email = string.IsNullOrWhiteSpace(client.Email) ? null : client.Email.Trim();

        ValidationService.RequireNotEmpty(client.FullName, "ФИО");
        ValidationService.RequirePhone(client.Phone);
        ValidationService.RequireEmail(client.Email);

        if (_clients.ExistsPhone(client.Phone, client.ClientId == 0 ? null : client.ClientId))
            throw new InvalidOperationException("Клиент с таким телефоном уже существует.");

        if (client.ClientId == 0)
            _clients.Insert(client);
        else
            _clients.Update(client);
    }

    public void DeleteClient(int id)
    {
        if (_clients.HasVehicles(id))
            throw new InvalidOperationException("Нельзя удалить клиента: у него есть автомобили.");
        _clients.Delete(id);
    }

    public void SaveVehicle(Vehicle vehicle)
    {
        vehicle.PlateNumber = vehicle.PlateNumber.Trim().ToUpperInvariant();
        vehicle.Model = vehicle.Model.Trim();

        if (vehicle.ClientId <= 0)
            throw new InvalidOperationException("Выберите клиента.");
        ValidationService.RequirePlate(vehicle.PlateNumber);
        ValidationService.RequireNotEmpty(vehicle.Model, "Модель");

        if (_vehicles.ExistsPlate(vehicle.PlateNumber, vehicle.VehicleId == 0 ? null : vehicle.VehicleId))
            throw new InvalidOperationException("Автомобиль с таким госномером уже существует.");

        if (vehicle.VehicleId == 0)
            _vehicles.Insert(vehicle);
        else
            _vehicles.Update(vehicle);
    }

    public void DeleteVehicle(int id)
    {
        if (_vehicles.HasSessions(id))
            throw new InvalidOperationException("Нельзя удалить автомобиль: по нему есть сессии.");
        _vehicles.Delete(id);
    }

    public int OpenSession(int vehicleId, int spaceId, int tariffId)
    {
        if (vehicleId <= 0 || spaceId <= 0 || tariffId <= 0)
            throw new InvalidOperationException("Выберите автомобиль, место и тариф.");
        return _sessions.OpenSessionWithLock(vehicleId, spaceId, tariffId);
    }

    public decimal CloseSession(int sessionId) => _sessions.CloseSession(sessionId);
}
