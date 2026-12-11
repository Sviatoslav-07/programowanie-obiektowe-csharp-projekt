using Microsoft.Data.Sqlite;
using ParkingApp.Models;

namespace ParkingApp.Data;

public class SessionRepository : IRepository<ParkingSession>
{
    // Dane pojazdu pobierane od razu przez JOIN, żeby utworzyć pełny obiekt postoju.
    private const string Select = """
        SELECT s.Id, s.VehicleId, s.SpotNumber, s.EntryTime, s.ExitTime, s.TariffName, s.Fee,
               v.LicensePlate, v.Type
        FROM ParkingSessions s
        JOIN Vehicles v ON v.Id = s.VehicleId
        """;

    private readonly Database _db;

    public SessionRepository(Database db)
    {
        _db = db;
    }

    /// <summary>Wszystkie postoje — od najnowszych.</summary>
    public List<ParkingSession> GetAll() =>
        _db.Query($"{Select} ORDER BY s.EntryTime DESC", Map);

    public ParkingSession? GetById(int id) =>
        _db.Query($"{Select} WHERE s.Id = @id", Map, ("@id", id)).FirstOrDefault();

    /// <summary>Pojazdy, które teraz stoją na parkingu.</summary>
    public List<ParkingSession> GetActive() =>
        _db.Query($"{Select} WHERE s.ExitTime IS NULL ORDER BY s.SpotNumber", Map);

    public ParkingSession? GetActiveByVehicle(int vehicleId) =>
        _db.Query($"{Select} WHERE s.ExitTime IS NULL AND s.VehicleId = @vehicleId", Map,
            ("@vehicleId", vehicleId)).FirstOrDefault();

    /// <summary>Postoje rozpoczęte w podanym okresie [from, to).</summary>
    public List<ParkingSession> GetByPeriod(DateTime from, DateTime to) =>
        _db.Query($"{Select} WHERE s.EntryTime >= @from AND s.EntryTime < @to ORDER BY s.EntryTime DESC", Map,
            ("@from", from), ("@to", to));

    /// <summary>Suma opłat za wyjazdy w podanym okresie [from, to).</summary>
    public decimal GetRevenue(DateTime from, DateTime to) =>
        Convert.ToDecimal(_db.Scalar(
            "SELECT COALESCE(SUM(Fee), 0) FROM ParkingSessions WHERE ExitTime >= @from AND ExitTime < @to",
            ("@from", from), ("@to", to)));

    public void Add(ParkingSession s)
    {
        s.Id = _db.Insert("""
            INSERT INTO ParkingSessions (VehicleId, SpotNumber, EntryTime, ExitTime, TariffName, Fee)
            VALUES (@vehicleId, @spot, @entry, @exit, @tariff, @fee)
            """,
            ("@vehicleId", s.Vehicle.Id), ("@spot", s.SpotNumber), ("@entry", s.EntryTime),
            ("@exit", s.ExitTime), ("@tariff", s.TariffName), ("@fee", s.Fee));
    }

    /// <summary>Zapisuje wyjazd (pojazd, miejsce i czas wjazdu się nie zmieniają).</summary>
    public void Update(ParkingSession s)
    {
        _db.Execute("UPDATE ParkingSessions SET ExitTime = @exit, TariffName = @tariff, Fee = @fee WHERE Id = @id",
            ("@exit", s.ExitTime), ("@tariff", s.TariffName), ("@fee", s.Fee), ("@id", s.Id));
    }

    public void Delete(int id) =>
        _db.Execute("DELETE FROM ParkingSessions WHERE Id = @id", ("@id", id));

    private static ParkingSession Map(SqliteDataReader r)
    {
        Vehicle vehicle = Vehicle.Create((string)r["Type"], (string)r["LicensePlate"]);
        vehicle.Id = Convert.ToInt32(r["VehicleId"]);

        return new ParkingSession(
            Convert.ToInt32(r["Id"]),
            vehicle,
            Convert.ToInt32(r["SpotNumber"]),
            r.GetDateTime(r.GetOrdinal("EntryTime")),
            r["ExitTime"] is DBNull ? null : r.GetDateTime(r.GetOrdinal("ExitTime")),
            r["TariffName"] as string,
            r["Fee"] is DBNull ? null : Convert.ToDecimal(r["Fee"]));
    }
}
