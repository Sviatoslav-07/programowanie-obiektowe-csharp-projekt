using ParkingApp.Data;
using ParkingApp.Forms;

namespace ParkingApp;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Nieobsłużony błąd w oknie pokazuje komunikat zamiast zamykać program.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MainForm.ShowError(null, e.Exception);

        // Plik bazy leży obok pliku .exe i jest tworzony przy pierwszym uruchomieniu.
        var database = new Database(Path.Combine(AppContext.BaseDirectory, "parking.db"));
        database.Initialize();

        Application.Run(new MainForm(database));
    }
}
