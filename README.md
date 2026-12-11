# ParkingApp — Aplikacja do obsługi parkingu

Program monitorujący wjazdy i wyjazdy pojazdów, przypisywanie miejsc parkingowych
oraz naliczanie opłat według taryf czasowych.

## Funkcje

- **Wjazd** — przydział pierwszego wolnego miejsca lub wybór ręczny (z listy albo kliknięciem na planie);
  pojazd znany z bazy jest rozpoznawany po numerze rejestracyjnym.
- **Plan parkingu** — 20 ponumerowanych miejsc (zielone — wolne, czerwone — zajęte).
- **Wyjazd** — podgląd kwoty dla wybranej taryfy i zapis opłaty.
- **Taryfy czasowe** — godzinowa (z darmowymi minutami) i dobowa; motocykl płaci połowę stawki.
- **CRUD** — pojazdy, taryfy i postoje (historia z sumą przychodu, usuwanie wpisów).

## Technologie

- C# / .NET 10
- Windows Forms (GUI)
- SQLite (`Microsoft.Data.Sqlite`) — plik `parking.db` tworzony obok programu przy pierwszym uruchomieniu
- Git / GitHub

## Programowanie obiektowe

| Zasada | Gdzie w kodzie |
|---|---|
| Abstrakcja | klasy abstrakcyjne `Vehicle` i `Tariff`, interfejs `IRepository<T>` |
| Dziedziczenie | `Car`, `Motorcycle` ← `Vehicle`; `HourlyTariff`, `DailyTariff` ← `Tariff`; okna ← `Form` |
| Polimorfizm | `Tariff.CalculateFee` (każda taryfa liczy inaczej), `Vehicle.PriceMultiplier` i `TypeName`, repozytoria jako `IRepository<T>` |
| Hermetyzacja | walidacja w setterach (numer rejestracyjny, cena, nazwa), prywatne settery postoju — wyjazd tylko przez `ParkingSession.Close` |

## Struktura: 15 klas + interfejs `IRepository<T>` + `Program`

```
src/ParkingApp/
├── Models/      Vehicle (abstrakcyjna), Car, Motorcycle, ParkingSession
├── Tariffs/     Tariff (abstrakcyjna), HourlyTariff, DailyTariff
├── Data/        Database, IRepository<T>, VehicleRepository, TariffRepository, SessionRepository
├── Services/    ParkingService — logika wjazdu, wyjazdu i przydziału miejsc
├── Forms/       MainForm (zakładki Parking i Historia), VehiclesForm, TariffsForm
└── Program.cs   punkt startowy
```

## Uruchomienie

```
dotnet run --project src/ParkingApp
```

lub otworzyć `ParkingApp.slnx` w Visual Studio 2022+ i uruchomić (F5).
