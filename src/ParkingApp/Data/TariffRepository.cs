using Microsoft.Data.Sqlite;
using ParkingApp.Tariffs;

namespace ParkingApp.Data;

public class TariffRepository : IRepository<Tariff>
{
    private readonly Database _db;

    public TariffRepository(Database db)
    {
        _db = db;
    }

    public List<Tariff> GetAll() =>
        _db.Query("SELECT * FROM Tariffs ORDER BY Id", Map);

    public Tariff? GetById(int id) =>
        _db.Query("SELECT * FROM Tariffs WHERE Id = @id", Map, ("@id", id)).FirstOrDefault();

    public void Add(Tariff t)
    {
        t.Id = _db.Insert("""
            INSERT INTO Tariffs (Name, Type, Price, FreeMinutes)
            VALUES (@name, @type, @price, @free)
            """,
            ("@name", t.Name), ("@type", t.GetType().Name), ("@price", t.Price), ("@free", FreeMinutesOf(t)));
    }

    public void Update(Tariff t)
    {
        _db.Execute("""
            UPDATE Tariffs SET Name = @name, Type = @type, Price = @price, FreeMinutes = @free
            WHERE Id = @id
            """,
            ("@name", t.Name), ("@type", t.GetType().Name), ("@price", t.Price), ("@free", FreeMinutesOf(t)),
            ("@id", t.Id));
    }

    public void Delete(int id) =>
        _db.Execute("DELETE FROM Tariffs WHERE Id = @id", ("@id", id));

    private static int FreeMinutesOf(Tariff t) => t is HourlyTariff hourly ? hourly.FreeMinutes : 0;

    private static Tariff Map(SqliteDataReader r)
    {
        string name = (string)r["Name"];
        decimal price = Convert.ToDecimal(r["Price"]);

        // Kolumna Type mówi, którą podklasę utworzyć.
        Tariff tariff = (string)r["Type"] switch
        {
            nameof(HourlyTariff) => new HourlyTariff(name, price, Convert.ToInt32(r["FreeMinutes"])),
            nameof(DailyTariff) => new DailyTariff(name, price),
            var type => throw new InvalidDataException($"Nieznany typ taryfy w bazie: {type}")
        };
        tariff.Id = Convert.ToInt32(r["Id"]);
        return tariff;
    }
}
