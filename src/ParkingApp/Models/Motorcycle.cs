namespace ParkingApp.Models;

/// <summary>Motocykl płaci połowę stawki.</summary>
public class Motorcycle : Vehicle
{
    public Motorcycle(string licensePlate) : base(licensePlate)
    {
    }

    public override string TypeName => "Motocykl";

    public override decimal PriceMultiplier => 0.5m;
}
