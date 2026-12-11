using System.Text.RegularExpressions;

namespace ParkingApp.Models;

/// <summary>
/// Abstrakcyjna klasa bazowa pojazdu. Podklasy (Car, Motorcycle)
/// określają nazwę typu i mnożnik ceny.
/// </summary>
public abstract class Vehicle
{
    private static readonly Regex PlatePattern = new(@"^[A-Z0-9]{2,8}$");

    private string _licensePlate = string.Empty;

    protected Vehicle(string licensePlate)
    {
        LicensePlate = licensePlate;
    }

    /// <summary>Typy pojazdów zapisywane w bazie (kolumna Type).</summary>
    public static readonly string[] Types = [nameof(Car), nameof(Motorcycle)];

    public int Id { get; internal set; }

    /// <summary>Numer rejestracyjny — zapisywany bez spacji i myślników, wielkimi literami.</summary>
    public string LicensePlate
    {
        get => _licensePlate;
        set
        {
            string normalized = NormalizePlate(value);
            if (!PlatePattern.IsMatch(normalized))
                throw new ArgumentException("Numer rejestracyjny musi mieć 2–8 liter lub cyfr.");
            _licensePlate = normalized;
        }
    }

    /// <summary>Nazwa typu pojazdu wyświetlana w interfejsie.</summary>
    public abstract string TypeName { get; }

    /// <summary>Mnożnik opłaty zależny od typu pojazdu.</summary>
    public abstract decimal PriceMultiplier { get; }

    /// <summary>Tworzy odpowiednią podklasę na podstawie nazwy typu z bazy.</summary>
    public static Vehicle Create(string type, string licensePlate) => type switch
    {
        nameof(Car) => new Car(licensePlate),
        nameof(Motorcycle) => new Motorcycle(licensePlate),
        _ => throw new ArgumentException($"Nieznany typ pojazdu: {type}")
    };

    public static string NormalizePlate(string? plate) =>
        (plate ?? string.Empty).Replace(" ", "").Replace("-", "").ToUpperInvariant();

    public override string ToString() => $"{LicensePlate} ({TypeName})";
}
