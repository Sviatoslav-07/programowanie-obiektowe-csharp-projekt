using ParkingApp.Data;
using ParkingApp.Tariffs;

namespace ParkingApp.Forms;

/// <summary>Okno CRUD taryf: lista, dodawanie, edycja i usuwanie.</summary>
public class TariffsForm : Form
{
    private readonly TariffRepository _tariffs;
    private readonly DataGridView _grid = MainForm.CreateGrid();
    private readonly TextBox _name = new() { Width = 220 };
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly Label _priceLabel = MainForm.CreateLabel("Cena:");
    private readonly NumericUpDown _price = new() { DecimalPlaces = 2, Increment = 0.5m, Maximum = 10000, Width = 220 };
    private readonly NumericUpDown _freeMinutes = new() { Maximum = 1440, Width = 220 };
    private List<Tariff> _list = [];

    public TariffsForm(TariffRepository tariffs)
    {
        _tariffs = tariffs;

        Text = "Taryfy";
        Font = new Font("Segoe UI", 9.5F);
        Size = new Size(820, 460);
        MinimumSize = new Size(650, 380);
        StartPosition = FormStartPosition.CenterParent;

        _type.Items.AddRange(["Godzinowa", "Dobowa"]);
        _type.SelectedIndexChanged += (_, _) => UpdateFieldsForType();
        _type.SelectedIndex = 0;

        var editor = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 250,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(10)
        };
        editor.Controls.Add(MainForm.CreateLabel("Nazwa:"));
        editor.Controls.Add(_name);
        editor.Controls.Add(MainForm.CreateLabel("Rodzaj taryfy:"));
        editor.Controls.Add(_type);
        editor.Controls.Add(_priceLabel);
        editor.Controls.Add(_price);
        editor.Controls.Add(MainForm.CreateLabel("Darmowe minuty:"));
        editor.Controls.Add(_freeMinutes);
        editor.Controls.Add(MainForm.CreateButton("Dodaj nową", AddNew));
        editor.Controls.Add(MainForm.CreateButton("Zapisz zmiany", SaveChanges));
        editor.Controls.Add(MainForm.CreateButton("Usuń", DeleteSelected));

        Controls.Add(_grid);
        Controls.Add(editor);

        _grid.SelectionChanged += (_, _) => ShowSelected();
        Load += (_, _) => Reload();
    }

    private bool IsHourly => _type.SelectedIndex == 0;

    private Tariff? Selected =>
        MainForm.GetSelectedId(_grid) is int id ? _list.FirstOrDefault(t => t.Id == id) : null;

    private void UpdateFieldsForType()
    {
        _priceLabel.Text = IsHourly ? "Cena za godzinę [zł]:" : "Cena za dobę [zł]:";
        _freeMinutes.Enabled = IsHourly;
    }

    private void Reload(int? selectId = null)
    {
        _list = _tariffs.GetAll();
        _grid.DataSource = _list.Select(t => new { t.Id, Nazwa = t.Name, Zasady = t.Description }).ToList();
        MainForm.HideIdColumn(_grid);
        if (_grid.Columns["Zasady"] is { } rules)
            rules.FillWeight = 250;
        if (selectId is not null)
            MainForm.SelectRowById(_grid, selectId.Value);
    }

    private void ShowSelected()
    {
        if (Selected is not { } tariff)
            return;

        _name.Text = tariff.Name;
        _type.SelectedIndex = tariff is HourlyTariff ? 0 : 1;
        _price.Value = Math.Min(tariff.Price, _price.Maximum);
        _freeMinutes.Value = tariff is HourlyTariff hourly ? hourly.FreeMinutes : 0;
    }

    private Tariff CreateFromEditor() => IsHourly
        ? new HourlyTariff(_name.Text, _price.Value, (int)_freeMinutes.Value)
        : new DailyTariff(_name.Text, _price.Value);

    private void AddNew()
    {
        try
        {
            Tariff tariff = CreateFromEditor();
            _tariffs.Add(tariff);
            Reload(tariff.Id);
        }
        catch (Exception ex)
        {
            MainForm.ShowError(this, ex);
        }
    }

    private void SaveChanges()
    {
        if (Selected is not { } selected)
        {
            MessageBox.Show(this, "Najpierw wybierz taryfę w tabeli.", Text);
            return;
        }

        try
        {
            // Rodzaj taryfy mógł się zmienić, więc tworzymy nowy obiekt z tym samym Id.
            Tariff tariff = CreateFromEditor();
            tariff.Id = selected.Id;
            _tariffs.Update(tariff);
            Reload(tariff.Id);
        }
        catch (Exception ex)
        {
            MainForm.ShowError(this, ex);
        }
    }

    private void DeleteSelected()
    {
        if (Selected is not { } tariff)
        {
            MessageBox.Show(this, "Najpierw wybierz taryfę w tabeli.", Text);
            return;
        }
        if (!MainForm.Confirm(this, $"Usunąć taryfę \"{tariff.Name}\"?"))
            return;

        try
        {
            _tariffs.Delete(tariff.Id);
            Reload();
        }
        catch (Exception ex)
        {
            MainForm.ShowError(this, ex);
        }
    }
}
