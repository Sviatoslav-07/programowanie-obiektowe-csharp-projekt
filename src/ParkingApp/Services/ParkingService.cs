using ParkingApp.Data;
using ParkingApp.Models;
using ParkingApp.Tariffs;

namespace ParkingApp.Services;

/// <summary>
/// Logika parkingu: wjazd z przydziałem miejsca i wyjazd z naliczeniem opłaty.
/// Miejsca są ponumerowane od 1 do SpotCount.
/// </summary>
public class ParkingService
{
    private readonly VehicleRepository _vehicles;
    private readonly SessionRepository _sessions;

    public ParkingService(VehicleRepository vehicles, SessionRepository sessions, int spotCount = 20)
    {
        if (spotCount <= 0)
            throw new ArgumentException("Parking musi mieć co najmniej jedno miejsce.");

        _vehicles = vehicles;
        _sessions = sessions;
        SpotCount = spotCount;
    }

    public int SpotCount { get; }

    /// <summary>
    /// Rejestruje wjazd. Pojazd znany z bazy jest rozpoznawany po numerze,
    /// nowy zostaje zapisany z podanym typem.
    /// </summary>
    /// <param name="spotNumber">Wybrane miejsce lub null — wtedy pierwsze wolne.</param>
    public ParkingSession RegisterEntry(string licensePlate, string vehicleType, int? spotNumber = null,
        DateTime? entryTime = null)
    {
        Vehicle? vehicle = _vehicles.GetByPlate(licensePlate);
        if (vehicle is null)
        {
            vehicle = Vehicle.Create(vehicleType, licensePlate);
            _vehicles.Add(vehicle);
        }

        ParkingSession? active = _sessions.GetActiveByVehicle(vehicle.Id);
        if (active is not null)
            throw new InvalidOperationException(
                $"Pojazd {vehicle.LicensePlate} już stoi na miejscu {active.SpotNumber}.");

        List<int> freeSpots = GetFreeSpots();
        int spot;
        if (spotNumber is null)
        {
            if (freeSpots.Count == 0)
                throw new InvalidOperationException("Brak wolnych miejsc.");
            spot = freeSpots[0];
        }
        else if (freeSpots.Contains(spotNumber.Value))
        {
            spot = spotNumber.Value;
        }
        else
        {
            throw new InvalidOperationException($"Miejsce {spotNumber} jest zajęte lub nie istnieje.");
        }

        var session = new ParkingSession(vehicle, spot, entryTime ?? DateTime.Now);
        _sessions.Add(session);
        return session;
    }

    /// <summary>Wyjazd: nalicza opłatę wg taryfy, zapisuje ją i zwalnia miejsce.</summary>
    public decimal RegisterExit(ParkingSession session, Tariff tariff, DateTime? exitTime = null)
    {
        decimal fee = session.Close(exitTime ?? DateTime.Now, tariff);
        _sessions.Update(session);
        return fee;
    }

    /// <summary>Numery wolnych miejsc (miejsce jest zajęte, jeśli ma trwający postój).</summary>
    public List<int> GetFreeSpots()
    {
        var occupied = _sessions.GetActive().Select(s => s.SpotNumber).ToHashSet();
        return Enumerable.Range(1, SpotCount).Where(n => !occupied.Contains(n)).ToList();
    }

    public List<ParkingSession> GetActiveSessions() => _sessions.GetActive();

    public ParkingSession? FindActiveByPlate(string licensePlate)
    {
        Vehicle? vehicle = _vehicles.GetByPlate(licensePlate);
        return vehicle is null ? null : _sessions.GetActiveByVehicle(vehicle.Id);
    }
}
