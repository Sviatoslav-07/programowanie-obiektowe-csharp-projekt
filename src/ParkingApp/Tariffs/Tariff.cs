namespace ParkingApp.Tariffs;

/// <summary>
/// Abstrakcyjna taryfa czasowa. Wspólna część: nazwa, cena, walidacja czasu
/// i zaokrąglenie kwoty. Sposób liczenia opłaty definiuje każda podklasa.
/// </summary>
public abstract class Tariff
{
    private string _name = string.Empty;
    private decimal _price;

    protected Tariff(string name, decimal price)
    {
        Name = name;
        Price = price;
    }

    public int Id { get; internal set; }

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Nazwa taryfy nie może być pusta.");
            _name = value.Trim();
        }
    }

    /// <summary>Cena za jednostkę czasu (godzinę lub dobę — zależnie od taryfy).</summary>
    public decimal Price
    {
        get => _price;
        set
        {
            if (value < 0)
                throw new ArgumentException("Cena nie może być ujemna.");
            _price = value;
        }
    }

    /// <summary>Krótki opis zasad taryfy do wyświetlenia w interfejsie.</summary>
    public abstract string Description { get; }

    public decimal CalculateFee(DateTime entryTime, DateTime exitTime)
    {
        if (exitTime < entryTime)
            throw new ArgumentException("Czas wyjazdu nie może być wcześniejszy niż czas wjazdu.");

        decimal fee = CalculateFeeForDuration(exitTime - entryTime);
        return Math.Round(fee, 2, MidpointRounding.AwayFromZero);
    }

    protected abstract decimal CalculateFeeForDuration(TimeSpan duration);

    public override string ToString() => Name;
}
