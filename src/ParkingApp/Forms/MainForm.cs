using Microsoft.Data.Sqlite;
using ParkingApp.Data;
using ParkingApp.Models;
using ParkingApp.Services;
using ParkingApp.Tariffs;

namespace ParkingApp.Forms;

/// <summary>
/// Główne okno. Zakładka "Parking": wjazd, wyjazd z opłatą, plan miejsc i lista pojazdów.
/// Zakładka "Historia": postoje z wybranego okresu i przychód.
/// </summary>
public class MainForm : Form
{
    internal const string DateFormat = "dd.MM.yyyy HH:mm";

    private static readonly Color FreeColor = Color.FromArgb(206, 239, 213);
    private static readonly Color OccupiedColor = Color.FromArgb(246, 193, 193);

    private readonly Database _db;
    private readonly VehicleRepository _vehicles;
    private readonly TariffRepository _tariffs;
    private readonly SessionRepository _sessions;
    private readonly ParkingService _parking;

    // Wjazd
    private readonly TextBox _plate = new() { CharacterCasing = CharacterCasing.Upper, MaxLength = 10, Font = new Font("Segoe UI", 12F) };
    private readonly ComboBox _vehicleType = new() { DropDownStyle = ComboBoxStyle.DropDownList, FormattingEnabled = true };
    private readonly ComboBox _spot = new() { DropDownStyle = ComboBoxStyle.DropDownList, FormattingEnabled = true };
    private readonly Label _lastOperation = new() { AutoSize = true, MaximumSize = new Size(250, 0), ForeColor = Color.FromArgb(0, 120, 60) };

    // Wyjazd
    private readonly Label _selected = new() { AutoSize = true, MaximumSize = new Size(250, 0) };
    private readonly ComboBox _tariff = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _tariffInfo = new() { AutoSize = true, MaximumSize = new Size(250, 0), ForeColor = SystemColors.GrayText };
    private readonly Label _fee = new() { AutoSize = true, Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = Color.FromArgb(0, 110, 60) };

    // Plan parkingu i lista pojazdów
    private readonly SplitContainer _split = new() { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
    private readonly FlowLayoutPanel _spotMap = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6) };
    private readonly DataGridView _activeGrid = CreateGrid();

    // Historia
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly DataGridView _historyGrid = CreateGrid();
    private readonly Label _historySummary = CreateLabel("", bold: true);

    private readonly ToolStripStatusLabel _status = new();
    private List<ParkingSession> _active = [];

    public MainForm(Database db)
    {
        _db = db;
        _vehicles = new VehicleRepository(db);
        _tariffs = new TariffRepository(db);
        _sessions = new SessionRepository(db);
        _parking = new ParkingService(_vehicles, _sessions);

        Text = "Parking — obsługa wjazdów i wyjazdów";
        Font = new Font("Segoe UI", 9.5F);
        Size = new Size(1180, 720);
        MinimumSize = new Size(950, 580);
        StartPosition = FormStartPosition.CenterScreen;

        // Lista typów zawiera nazwy klas (Car, Motorcycle), a wyświetla polskie nazwy.
        _vehicleType.Items.AddRange(Vehicle.Types);
        _vehicleType.Format += (_, e) => e.Value = Vehicle.Create((string)e.ListItem!, "XX").TypeName;
        _vehicleType.SelectedIndex = 0;
        _spot.Format += (_, e) => e.Value = e.ListItem is int n ? $"Miejsce {n}" : e.ListItem;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildParkingTab());
        tabs.TabPages.Add(BuildHistoryTab());
        tabs.SelectedIndexChanged += (_, _) => { if (tabs.SelectedIndex == 1) LoadHistory(); };

        // Przy dokowaniu: najpierw kontrolka Fill, potem paski na krawędziach.
        Controls.Add(tabs);
        Controls.Add(new StatusStrip { Items = { _status } });
        Controls.Add(BuildMenu());

        _plate.TextChanged += (_, _) => FillKnownVehicle();
        _plate.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; RegisterEntry(); } };
        _activeGrid.SelectionChanged += (_, _) => UpdateExitPanel();
        _tariff.SelectedIndexChanged += (_, _) => UpdateExitPanel();

        Load += (_, _) =>
        {
            _split.SplitterDistance = (int)(_split.Height * 0.55);
            LoadTariffs();
            RefreshParking();
        };
        // Tabela wybiera pierwszy wiersz dopiero po pokazaniu okna.
        Shown += (_, _) => UpdateExitPanel();
    }

    private ParkingSession? SelectedSession =>
        GetSelectedId(_activeGrid) is int id ? _active.FirstOrDefault(s => s.Id == id) : null;

    // ---------- Budowa okna ----------

    private MenuStrip BuildMenu()
    {
        var data = new ToolStripMenuItem("&Dane");
        data.DropDownItems.Add("Pojazdy...", null, (_, _) =>
        {
            using var form = new VehiclesForm(_vehicles);
            form.ShowDialog(this);
            RefreshParking();
        });
        data.DropDownItems.Add("Taryfy...", null, (_, _) =>
        {
            using var form = new TariffsForm(_tariffs);
            form.ShowDialog(this);
            LoadTariffs();
        });
        data.DropDownItems.Add(new ToolStripSeparator());
        data.DropDownItems.Add("Zamknij", null, (_, _) => Close());

        var help = new ToolStripMenuItem("&Pomoc");
        help.DropDownItems.Add("O programie", null, (_, _) => MessageBox.Show(this,
            "Aplikacja do obsługi parkingu\n\n" +
            "Monitorowanie wjazdów i wyjazdów pojazdów, przypisywanie miejsc " +
            "oraz naliczanie opłat według taryf czasowych.\n\n" +
            $"Plik bazy danych:\n{_db.FilePath}", "O programie"));

        var menu = new MenuStrip();
        menu.Items.AddRange([data, help]);
        return menu;
    }

    private TabPage BuildParkingTab()
    {
        var left = new TableLayoutPanel { Dock = DockStyle.Left, Width = 280, ColumnCount = 1, Padding = new Padding(10), AutoScroll = true };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        void Add(Control c)
        {
            c.Anchor = c is Label ? AnchorStyles.Left : AnchorStyles.Left | AnchorStyles.Right;
            left.Controls.Add(c);
        }

        Add(CreateHeader("Wjazd pojazdu"));
        Add(CreateLabel("Numer rejestracyjny:"));
        Add(_plate);
        Add(CreateLabel("Typ pojazdu:"));
        Add(_vehicleType);
        Add(CreateLabel("Miejsce:"));
        Add(_spot);
        Add(CreateButton("Zarejestruj wjazd", RegisterEntry, bold: true));
        Add(_lastOperation);

        Add(CreateHeader("Wyjazd"));
        Add(_selected);
        Add(CreateLabel("Taryfa:"));
        Add(_tariff);
        Add(_tariffInfo);
        Add(CreateLabel("Do zapłaty:"));
        Add(_fee);
        Add(CreateButton("Wyjazd i zapłata", RegisterExit, bold: true));

        var legend = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            Padding = new Padding(6, 2, 6, 4),
            ForeColor = SystemColors.GrayText,
            Text = "Zielone — wolne, czerwone — zajęte. Kliknij wolne miejsce, aby je wybrać, lub zajęte, aby wybrać pojazd."
        };
        var mapGroup = new GroupBox { Text = "Plan parkingu", Dock = DockStyle.Fill };
        mapGroup.Controls.Add(_spotMap);
        mapGroup.Controls.Add(legend);

        var listGroup = new GroupBox { Text = "Pojazdy na parkingu", Dock = DockStyle.Fill };
        listGroup.Controls.Add(_activeGrid);

        _split.Panel1.Controls.Add(mapGroup);
        _split.Panel2.Controls.Add(listGroup);

        var page = new TabPage("Parking");
        page.Controls.Add(_split);
        page.Controls.Add(left);
        return page;
    }

    private TabPage BuildHistoryTab()
    {
        _from.Value = DateTime.Today.AddDays(-7);
        _to.Value = DateTime.Today;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        bar.Controls.Add(CreateLabel("Od:"));
        bar.Controls.Add(_from);
        bar.Controls.Add(CreateLabel("Do:"));
        bar.Controls.Add(_to);
        bar.Controls.Add(CreateButton("Pokaż", LoadHistory));
        bar.Controls.Add(CreateButton("Usuń wpis", DeleteHistoryEntry));
        bar.Controls.Add(_historySummary);

        var page = new TabPage("Historia");
        page.Controls.Add(_historyGrid);
        page.Controls.Add(bar);
        return page;
    }

    // ---------- Zakładka Parking ----------

    private void RefreshParking()
    {
        int? selectedId = SelectedSession?.Id;
        DateTime now = DateTime.Now;

        _active = _parking.GetActiveSessions();
        _activeGrid.DataSource = _active.Select(s => new
        {
            s.Id,
            Miejsce = s.SpotNumber,
            Pojazd = s.Vehicle.LicensePlate,
            Typ = s.Vehicle.TypeName,
            Wjazd = s.EntryTime.ToString(DateFormat),
            Czas = FormatDuration(s.GetDuration(now))
        }).ToList();
        HideIdColumn(_activeGrid);
        if (selectedId is not null)
            SelectRowById(_activeGrid, selectedId.Value);

        // Plan parkingu: kafelek dla każdego miejsca.
        var bySpot = _active.ToDictionary(s => s.SpotNumber);
        _spotMap.SuspendLayout();
        foreach (Control old in _spotMap.Controls.Cast<Control>().ToList())
            old.Dispose();
        for (int number = 1; number <= _parking.SpotCount; number++)
            _spotMap.Controls.Add(CreateSpotTile(number, bySpot.GetValueOrDefault(number)));
        _spotMap.ResumeLayout();

        // Lista wolnych miejsc do wyboru przy wjeździe.
        List<int> free = _parking.GetFreeSpots();
        _spot.Items.Clear();
        _spot.Items.Add("(pierwsze wolne)");
        foreach (int number in free)
            _spot.Items.Add(number);
        _spot.SelectedIndex = 0;

        decimal revenue = _sessions.GetRevenue(DateTime.Today, DateTime.Today.AddDays(1));
        _status.Text = $"Miejsca: {_parking.SpotCount}   Wolne: {free.Count}   Zajęte: {_active.Count}   " +
                       $"Przychód dzisiaj: {revenue:0.00} zł";

        UpdateExitPanel();
    }

    private Button CreateSpotTile(int number, ParkingSession? session)
    {
        var tile = new Button
        {
            Width = 84,
            Height = 56,
            Margin = new Padding(4),
            FlatStyle = FlatStyle.Flat,
            BackColor = session is null ? FreeColor : OccupiedColor,
            Text = $"{number}\n{session?.Vehicle.LicensePlate ?? "wolne"}",
            Cursor = Cursors.Hand
        };
        tile.FlatAppearance.BorderColor = Color.Gray;
        tile.Click += (_, _) =>
        {
            if (session is not null)
                SelectRowById(_activeGrid, session.Id);
            else
                _spot.SelectedItem = number;
        };
        return tile;
    }

    private void LoadTariffs()
    {
        int? previous = (_tariff.SelectedItem as Tariff)?.Id;
        _tariff.Items.Clear();
        foreach (Tariff tariff in _tariffs.GetAll())
            _tariff.Items.Add(tariff);

        _tariff.SelectedItem = _tariff.Items.Cast<Tariff>().FirstOrDefault(t => t.Id == previous)
                               ?? _tariff.Items.Cast<Tariff>().FirstOrDefault();
        UpdateExitPanel();
    }

    /// <summary>Gdy pojazd jest już w bazie, jego typ jest wczytywany i blokowany.</summary>
    private void FillKnownVehicle()
    {
        Vehicle? known = Vehicle.NormalizePlate(_plate.Text).Length >= 2 ? _vehicles.GetByPlate(_plate.Text) : null;
        if (known is not null)
            _vehicleType.SelectedItem = known.GetType().Name;
        _vehicleType.Enabled = known is null;
    }

    private void RegisterEntry()
    {
        try
        {
            string type = (string)_vehicleType.SelectedItem!;
            int? spot = _spot.SelectedItem as int?;

            ParkingSession session = _parking.RegisterEntry(_plate.Text, type, spot);

            _lastOperation.Text = $"Wjazd: {session.Vehicle.LicensePlate} → miejsce {session.SpotNumber}";
            _plate.Clear();
            RefreshParking();
            SelectRowById(_activeGrid, session.Id);
            _plate.Focus();
        }
        catch (Exception ex)
        {
            ShowError(this, ex);
        }
    }

    private void UpdateExitPanel()
    {
        ParkingSession? session = SelectedSession;
        Tariff? tariff = _tariff.SelectedItem as Tariff;
        _tariffInfo.Text = tariff?.Description ?? "";

        if (session is null)
        {
            _selected.Text = "Wybierz pojazd na liście lub na planie.";
            _fee.Text = "—";
            return;
        }

        _selected.Text = $"{session.Vehicle}\nMiejsce {session.SpotNumber}, " +
                         $"czas: {FormatDuration(session.GetDuration(DateTime.Now))}";
        _fee.Text = tariff is null ? "brak taryfy" : $"{session.CalculateFee(DateTime.Now, tariff):0.00} zł";
    }

    private void RegisterExit()
    {
        ParkingSession? session = SelectedSession;
        if (session is null)
        {
            MessageBox.Show(this, "Najpierw wybierz pojazd na liście.", "Wyjazd");
            return;
        }
        if (_tariff.SelectedItem is not Tariff tariff)
        {
            MessageBox.Show(this, "Brak taryf. Dodaj taryfę w menu Dane → Taryfy.", "Wyjazd");
            return;
        }

        DateTime exitTime = DateTime.Now;
        decimal fee = session.CalculateFee(exitTime, tariff);
        if (!Confirm(this, $"Wyjazd pojazdu {session.Vehicle.LicensePlate}.\nPobrać opłatę {fee:0.00} zł?"))
            return;

        try
        {
            _parking.RegisterExit(session, tariff, exitTime);
            _lastOperation.Text = $"Wyjazd: {session.Vehicle.LicensePlate}, opłata {fee:0.00} zł";
            RefreshParking();
        }
        catch (Exception ex)
        {
            ShowError(this, ex);
        }
    }

    // ---------- Zakładka Historia ----------

    private void LoadHistory()
    {
        DateTime from = _from.Value.Date;
        DateTime to = _to.Value.Date.AddDays(1);
        DateTime now = DateTime.Now;

        List<ParkingSession> sessions = _sessions.GetByPeriod(from, to);
        _historyGrid.DataSource = sessions.Select(s => new
        {
            s.Id,
            Pojazd = s.Vehicle.LicensePlate,
            Typ = s.Vehicle.TypeName,
            Miejsce = s.SpotNumber,
            Wjazd = s.EntryTime.ToString(DateFormat),
            Wyjazd = s.ExitTime?.ToString(DateFormat) ?? "na parkingu",
            Czas = FormatDuration(s.GetDuration(now)),
            Taryfa = s.TariffName ?? "—",
            Opłata = s.Fee is decimal fee ? $"{fee:0.00} zł" : "—"
        }).ToList();
        HideIdColumn(_historyGrid);

        _historySummary.Text = $"Postojów: {sessions.Count}   Przychód: {_sessions.GetRevenue(from, to):0.00} zł";
    }

    private void DeleteHistoryEntry()
    {
        if (GetSelectedId(_historyGrid) is not int id || _sessions.GetById(id) is not { } session)
        {
            MessageBox.Show(this, "Najpierw wybierz postój w tabeli.", "Historia");
            return;
        }
        if (session.IsActive)
        {
            MessageBox.Show(this, "Nie można usunąć trwającego postoju — najpierw zarejestruj wyjazd.", "Historia");
            return;
        }
        if (!Confirm(this, $"Usunąć postój {session.Vehicle.LicensePlate} z {session.EntryTime.ToString(DateFormat)}?"))
            return;

        _sessions.Delete(id);
        LoadHistory();
        RefreshParking();
    }

    // ---------- Wspólne funkcje (używane też w innych oknach) ----------

    internal static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false,
        BackgroundColor = SystemColors.Window
    };

    internal static void HideIdColumn(DataGridView grid)
    {
        if (grid.Columns["Id"] is { } column)
            column.Visible = false;
    }

    internal static void SelectRowById(DataGridView grid, int id)
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.Cells["Id"].Value is int rowId && rowId == id)
            {
                grid.CurrentCell = row.Cells[1];
                return;
            }
        }
    }

    /// <summary>Id z ukrytej kolumny zaznaczonego wiersza (lub null, gdy nic nie zaznaczono).</summary>
    internal static int? GetSelectedId(DataGridView grid) =>
        grid.SelectedRows.Count > 0 && grid.SelectedRows[0].Cells["Id"].Value is int id ? id : null;

    internal static Label CreateLabel(string text, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        Margin = new Padding(3, 8, 3, 2),
        Font = bold ? new Font("Segoe UI", 9.5F, FontStyle.Bold) : null
    };

    internal static Button CreateButton(string text, Action onClick, bool bold = false)
    {
        var button = new Button { Text = text, AutoSize = true, Padding = new Padding(8, 2, 8, 2) };
        if (bold)
            button.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        button.Click += (_, _) => onClick();
        return button;
    }

    internal static bool Confirm(IWin32Window owner, string question) =>
        MessageBox.Show(owner, question, "Potwierdzenie", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>Pokazuje błąd w zrozumiałej formie.</summary>
    internal static void ShowError(IWin32Window? owner, Exception ex)
    {
        string message = ex switch
        {
            SqliteException { SqliteErrorCode: 19 } e when e.Message.Contains("FOREIGN KEY") =>
                "Nie można usunąć — rekord jest używany w historii postojów.",
            SqliteException { SqliteErrorCode: 19 } =>
                "Taki wpis już istnieje (powtórzony numer lub nazwa).",
            ArgumentException or InvalidOperationException => ex.Message,
            _ => $"Wystąpił nieoczekiwany błąd:\n{ex.Message}"
        };
        MessageBox.Show(owner, message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    internal static string FormatDuration(TimeSpan d) =>
        d.TotalDays >= 1
            ? $"{(int)d.TotalDays} d {d.Hours} h {d.Minutes:00} min"
            : $"{(int)d.TotalHours} h {d.Minutes:00} min";

    private static Label CreateHeader(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Margin = new Padding(3, 14, 3, 4),
        Font = new Font("Segoe UI", 11F, FontStyle.Bold)
    };
}
