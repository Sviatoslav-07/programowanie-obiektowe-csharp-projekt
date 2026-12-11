using Microsoft.Data.Sqlite;
using ParkingApp.Models;

namespace ParkingApp.Data;

public class VehicleRepository : IRepository<Vehicle>
{
    private readonly Database _db;

    public VehicleRepository(Database db)
    {
        _db = db;
    }

    public List<Vehicle> GetAll() =>
        _db.Query("SELECT * FROM Vehicles ORDER BY LicensePlate", Map);

    public Vehicle? GetById(int id) =>
        _db.Query("SELECT * FROM Vehicles WHERE Id = @id", Map, ("@id", id)).FirstOrDefault();

    public Vehicle? GetByPlate(string licensePlate) =>
        _db.Query("SELECT * FROM Vehicles WHERE LicensePlate = @plate", Map,
            ("@plate", Vehicle.NormalizePlate(licensePlate))).FirstOrDefault();

    public void Add(Vehicle v)
    {
        v.Id = _db.Insert("INSERT INTO Vehicles (LicensePlate, Type) VALUES (@plate, @type)",
            ("@plate", v.LicensePlate), ("@type", v.GetType().Name));
    }

    public void Update(Vehicle v)
    {
        _db.Execute("UPDATE Vehicles SET LicensePlate = @plate, Type = @type WHERE Id = @id",
            ("@plate", v.LicensePlate), ("@type", v.GetType().Name), ("@id", v.Id));
    }

    public void Delete(int id) =>
        _db.Execute("DELETE FROM Vehicles WHERE Id = @id", ("@id", id));

    private static Vehicle Map(SqliteDataReader r)
    {
        // Kolumna Type mówi, którą podklasę utworzyć (Car lub Motorcycle).
        Vehicle vehicle = Vehicle.Create((string)r["Type"], (string)r["LicensePlate"]);
        vehicle.Id = Convert.ToInt32(r["Id"]);
        return vehicle;
    }
}
