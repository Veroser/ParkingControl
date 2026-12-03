namespace ParkingControl.Models;

public class ReportRow
{
    public string ZoneName { get; set; } = string.Empty;
    public int TotalSpaces { get; set; }
    public int OccupiedSpaces { get; set; }
    public int FreeSpaces => TotalSpaces - OccupiedSpaces;
    public decimal OccupancyPercent => TotalSpaces == 0
        ? 0
        : Math.Round((decimal)OccupiedSpaces * 100 / TotalSpaces, 1);
    public int SessionCount { get; set; }
    public decimal AccruedPayments { get; set; }
    public decimal AverageDurationMinutes { get; set; }
}
