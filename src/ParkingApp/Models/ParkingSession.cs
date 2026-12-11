using ParkingApp.Tariffs;

namespace ParkingApp.Models;

/// <summary>
/// Pojedynczy postój: pojazd na danym miejscu od wjazdu do wyjazdu.
/// Wyjazd i opłatę można zapisać tylko przez metodę Close.
/// </summary>
public class ParkingSession
{
    /// <summary>Nowy postój (wjazd).</summary>
    public ParkingSession(Vehicle vehicle, int spotNumber, DateTime entryTime)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (spotNumber <= 0)
            throw new ArgumentException("Numer miejsca musi być większy od zera.");

        Vehicle = vehicle;
        SpotNumber = spotNumber;
        EntryTime = entryTime;
    }

    /// <summary>Postój odczytany z bazy danych.</summary>
    internal ParkingSession(int id, Vehicle vehicle, int spotNumber, DateTime entryTime,
        DateTime? exitTime, string? tariffName, decimal? fee)
        : this(vehicle, spotNumber, entryTime)
    {
        Id = id;
        ExitTime = exitTime;
        TariffName = tariffName;
        Fee = fee;
    }

    public int Id { get; internal set; }

    public Vehicle Vehicle { get; }

    public int SpotNumber { get; }

    public DateTime EntryTime { get; }

    public DateTime? ExitTime { get; private set; }

    /// <summary>Nazwa taryfy użytej przy rozliczeniu.</summary>
    public string? TariffName { get; private set; }

    public decimal? Fee { get; private set; }

    public bool IsActive => ExitTime is null;

    public TimeSpan GetDuration(DateTime now) => (ExitTime ?? now) - EntryTime;

    /// <summary>
    /// Opłata wg taryfy z uwzględnieniem mnożnika pojazdu.
    /// Nie zmienia postoju — służy też do podglądu kwoty przed wyjazdem.
    /// </summary>
    public decimal CalculateFee(DateTime exitTime, Tariff tariff)
    {
        decimal fee = tariff.CalculateFee(EntryTime, exitTime) * Vehicle.PriceMultiplier;
        return Math.Round(fee, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Wyjazd: nalicza i zapisuje opłatę.</summary>
    public decimal Close(DateTime exitTime, Tariff tariff)
    {
        if (!IsActive)
            throw new InvalidOperationException("Ten postój jest już zakończony.");

        Fee = CalculateFee(exitTime, tariff);
        ExitTime = exitTime;
        TariffName = tariff.Name;
        return Fee.Value;
    }
}
