using ParkingApp.Data;
using ParkingApp.Models;

namespace ParkingApp.Forms;

/// <summary>Okno CRUD pojazdów: lista, dodawanie, edycja i usuwanie.</summary>
public class VehiclesForm : Form
{
    private readonly VehicleRepository _vehicles;
    private readonly DataGridView _grid = MainForm.CreateGrid();
    private readonly TextBox _plate = new() { CharacterCasing = CharacterCasing.Upper, MaxLength = 10, Width = 220 };
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList, FormattingEnabled = true, Width = 220 };
    private List<Vehicle> _list = [];

    public VehiclesForm(VehicleRepository vehicles)
    {
        _vehicles = vehicles;

        Text = "Pojazdy";
        Font = new Font("Segoe UI", 9.5F);
        Size = new Size(720, 440);
        MinimumSize = new Size(600, 360);
        StartPosition = FormStartPosition.CenterParent;

        _type.Items.AddRange(Vehicle.Types);
        _type.Format += (_, e) => e.Value = Vehicle.Create((string)e.ListItem!, "XX").TypeName;
        _type.SelectedIndex = 0;

        var editor = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 250,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(10)
        };
        editor.Controls.Add(MainForm.CreateLabel("Numer rejestracyjny:"));
        editor.Controls.Add(_plate);
        editor.Controls.Add(MainForm.CreateLabel("Typ pojazdu:"));
        editor.Controls.Add(_type);
        editor.Controls.Add(MainForm.CreateButton("Dodaj nowy", AddNew));
        editor.Controls.Add(MainForm.CreateButton("Zapisz zmiany", SaveChanges));
        editor.Controls.Add(MainForm.CreateButton("Usuń", DeleteSelected));

        Controls.Add(_grid);
        Controls.Add(editor);

        _grid.SelectionChanged += (_, _) => ShowSelected();
        Load += (_, _) => Reload();
    }

    private Vehicle? Selected =>
        MainForm.GetSelectedId(_grid) is int id ? _list.FirstOrDefault(v => v.Id == id) : null;

    private void Reload(int? selectId = null)
    {
        _list = _vehicles.GetAll();
        _grid.DataSource = _list.Select(v => new { v.Id, Numer = v.LicensePlate, Typ = v.TypeName }).ToList();
        MainForm.HideIdColumn(_grid);
        if (selectId is not null)
            MainForm.SelectRowById(_grid, selectId.Value);
    }

    private void ShowSelected()
    {
        if (Selected is not { } vehicle)
            return;
        _plate.Text = vehicle.LicensePlate;
        _type.SelectedItem = vehicle.GetType().Name;
    }

    private Vehicle CreateFromEditor() => Vehicle.Create((string)_type.SelectedItem!, _plate.Text);

    private void AddNew()
    {
        try
        {
            Vehicle vehicle = CreateFromEditor();
            _vehicles.Add(vehicle);
            Reload(vehicle.Id);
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
            MessageBox.Show(this, "Najpierw wybierz pojazd w tabeli.", Text);
            return;
        }

        try
        {
            // Typ mógł się zmienić, więc tworzymy nowy obiekt z tym samym Id.
            Vehicle vehicle = CreateFromEditor();
            vehicle.Id = selected.Id;
            _vehicles.Update(vehicle);
            Reload(vehicle.Id);
        }
        catch (Exception ex)
        {
            MainForm.ShowError(this, ex);
        }
    }

    private void DeleteSelected()
    {
        if (Selected is not { } vehicle)
        {
            MessageBox.Show(this, "Najpierw wybierz pojazd w tabeli.", Text);
            return;
        }
        if (!MainForm.Confirm(this, $"Usunąć pojazd {vehicle}?"))
            return;

        try
        {
            _vehicles.Delete(vehicle.Id);
            Reload();
        }
        catch (Exception ex)
        {
            MainForm.ShowError(this, ex);
        }
    }
}
