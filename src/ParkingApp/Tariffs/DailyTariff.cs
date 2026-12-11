namespace ParkingApp.Tariffs;

/// <summary>Opłata za każdą rozpoczętą dobę (minimum jedna doba).</summary>
public class DailyTariff : Tariff
{
    public DailyTariff(string name, decimal pricePerDay) : base(name, pricePerDay)
    {
    }

    public override string Description => $"{Price:0.00} zł za każdą rozpoczętą dobę";

    protected override decimal CalculateFeeForDuration(TimeSpan duration)
    {
        int days = Math.Max(1, (int)Math.Ceiling(duration.TotalDays));
        return days * Price;
    }
}
