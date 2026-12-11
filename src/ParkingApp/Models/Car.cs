namespace ParkingApp.Models;

public class Car : Vehicle
{
    public Car(string licensePlate) : base(licensePlate)
    {
    }

    public override string TypeName => "Samochód osobowy";

    public override decimal PriceMultiplier => 1.0m;
}
