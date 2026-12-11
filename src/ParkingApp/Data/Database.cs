using Microsoft.Data.Sqlite;

namespace ParkingApp.Data;

/// <summary>
/// Dostęp do pliku bazy SQLite: tworzy tabele przy pierwszym uruchomieniu
/// i udostępnia repozytoriom metody do wykonywania zapytań z parametrami.
/// </summary>
public class Database
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS Vehicles (
            Id           INTEGER PRIMARY KEY AUTOINCREMENT,
            LicensePlate TEXT    NOT NULL UNIQUE,
            Type         TEXT    NOT NULL
        );

        -- Oba typy taryf w jednej tabeli; FreeMinutes używa tylko taryfa godzinowa.
        CREATE TABLE IF NOT EXISTS Tariffs (
            Id          INTEGER PRIMARY KEY AUTOINCREMENT,
            Name        TEXT    NOT NULL UNIQUE,
            Type        TEXT    NOT NULL,
            Price       REAL    NOT NULL,
            FreeMinutes INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS ParkingSessions (
            Id         INTEGER PRIMARY KEY AUTOINCREMENT,
            VehicleId  INTEGER NOT NULL REFERENCES Vehicles(Id),
            SpotNumber INTEGER NOT NULL,
            EntryTime  TEXT    NOT NULL,
            ExitTime   TEXT,
            TariffName TEXT,
            Fee        REAL
        );

        -- Jedno miejsce i jeden pojazd mogą mieć tylko jeden trwający postój.
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Active_Spot
            ON ParkingSessions(SpotNumber) WHERE ExitTime IS NULL;
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Active_Vehicle
            ON ParkingSessions(VehicleId) WHERE ExitTime IS NULL;
        """;

    private readonly string _connectionString;

    public Database(string filePath)
    {
        FilePath = filePath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            ForeignKeys = true
        }.ToString();
    }

    public string FilePath { get; }

    /// <summary>Tworzy tabele (jeśli ich nie ma) i dodaje przykładowe taryfy do pustej bazy.</summary>
    public void Initialize()
    {
        Execute(Schema);

        if (Convert.ToInt32(Scalar("SELECT COUNT(*) FROM Tariffs")) == 0)
        {
            Execute("""
                INSERT INTO Tariffs (Name, Type, Price, FreeMinutes) VALUES
                    ('Godzinowa', 'HourlyTariff', 5, 15),
                    ('Dobowa',    'DailyTariff', 50, 0)
                """);
        }
    }

    /// <summary>Wykonuje SELECT i zamienia każdy wiersz na obiekt funkcją <paramref name="map"/>.</summary>
    public List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params (string Name, object? Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        using var reader = command.ExecuteReader();

        var result = new List<T>();
        while (reader.Read())
            result.Add(map(reader));
        return result;
    }

    /// <summary>Wykonuje INSERT / UPDATE / DELETE.</summary>
    public int Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteNonQuery();
    }

    /// <summary>Wykonuje INSERT i zwraca Id nowego wiersza.</summary>
    public int Insert(string sql, params (string Name, object? Value)[] parameters) =>
        Convert.ToInt32(Scalar(sql + "; SELECT last_insert_rowid();", parameters));

    /// <summary>Zwraca pojedynczą wartość (np. COUNT, SUM).</summary>
    public object? Scalar(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        object? value = command.ExecuteScalar();
        return value is DBNull ? null : value;
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static SqliteCommand CreateCommand(SqliteConnection connection, string sql,
        (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
}
