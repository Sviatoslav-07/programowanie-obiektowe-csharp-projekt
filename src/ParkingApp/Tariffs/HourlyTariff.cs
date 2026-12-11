namespace ParkingApp.Tariffs;

/// <summary>Opłata za każdą rozpoczętą godzinę, z darmowymi minutami na początku.</summary>
public class HourlyTariff : Tariff
{
    private int _freeMinutes;

    public HourlyTariff(string name, decimal pricePerHour, int freeMinutes = 0) : base(name, pricePerHour)
    {
        FreeMinutes = freeMinutes;
    }

    /// <summary>Postój nie dłuższy niż ta liczba minut jest bezpłatny.</summary>
    public int FreeMinutes
    {
        get => _freeMinutes;
        set
        {
            if (value < 0)
                throw new ArgumentException("Liczba darmowych minut nie może być ujemna.");
            _freeMinutes = value;
        }
    }

    public override string Description =>
        $"{Price:0.00} zł za każdą rozpoczętą godzinę, pierwsze {FreeMinutes} min gratis";

    protected override decimal CalculateFeeForDuration(TimeSpan duration)
    {
        if (duration.TotalMinutes <= FreeMinutes)
            return 0m;

        int startedHours = (int)Math.Ceiling(duration.TotalMinutes / 60.0);
        return startedHours * Price;
    }
}
