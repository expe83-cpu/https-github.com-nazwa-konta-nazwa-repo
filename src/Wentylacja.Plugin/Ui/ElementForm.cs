using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Wentylacja.Core.Catalog;
using Wentylacja.Core.Model;
using Wentylacja.Core.Sizing;

namespace Wentylacja.Ui;

internal sealed class ElementForm : Form
{
    private readonly CatalogItem _item;
    private readonly ComboBox _size = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 180 };
    private readonly ComboBox _view = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly TextBox _symbol = new() { Width = 180 };
    private readonly TextBox _number = new() { Width = 180 };
    private readonly TextBox _airflow = new() { Width = 180 };
    private readonly TextBox _zeta = new() { Width = 180 };
    private readonly TextBox _opening = new() { Width = 180 };
    private readonly TextBox _name = new() { Width = 180 };
    private readonly TextBox _catalog = new() { Width = 180 };
    private readonly TextBox _producer = new() { Width = 180 };
    private readonly TextBox _boq = new() { Width = 180 };
    private readonly CheckBox _countable = new() { Text = "Licz w zestawieniu", Checked = true, AutoSize = true };

    public ElementForm(CatalogItem item, DuctRecord? current = null)
    {
        _item = item;
        Text = item.Name;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);
        foreach (var size in item.Sizes)
            _size.Items.Add(size);
        if (_size.Items.Count > 0)
            _size.SelectedIndex = 0;
        _view.Items.AddRange(new object[] { "Rzut", "Bok", "Przekrój" });
        _view.SelectedIndex = 0;
        _zeta.Text = item.DefaultZeta.ToString("0.###", CultureInfo.InvariantCulture);
        _opening.Text = "100";
        _producer.Text = item.Producer;
        _catalog.Text = item.CatalogNumber;
        _name.Text = item.Name;
        if (current != null)
            LoadRecord(current);

        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(4)
        };
        panel.Controls.Add(Row("Wymiar", _size));
        panel.Controls.Add(Row("Widok", _view));
        panel.Controls.Add(Row("Symbol montażowy", _symbol));
        panel.Controls.Add(Row("Numer", _number));
        panel.Controls.Add(Row("Przepływ m³/h", _airflow));
        panel.Controls.Add(Row("Zeta", _zeta));
        if (item.Kind is DuctElementKind.Damper or DuctElementKind.FireDamper)
            panel.Controls.Add(Row("Otwarcie %", _opening));
        panel.Controls.Add(Row("Nazwa", _name));
        panel.Controls.Add(Row("Nr katalogowy", _catalog));
        panel.Controls.Add(Row("Producent", _producer));
        panel.Controls.Add(Row("Tekst przedmiaru", _boq));
        panel.Controls.Add(_countable);
        var ok = new Button { Text = "Wstaw", DialogResult = DialogResult.OK, Width = 120 };
        var cancel = new Button { Text = "Anuluj", DialogResult = DialogResult.Cancel, Width = 120 };
        var buttons = new FlowLayoutPanel { AutoSize = true };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
        Controls.Add(panel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public DuctRecord Apply(DuctRecord template)
    {
        var size = _size.Text.Trim();
        double width = template.WidthMm, height = template.HeightMm, diameter = template.DiameterMm;
        if (SizeText.TryParseDiameter(size, out var parsedDiameter))
            diameter = parsedDiameter;
        else if (SizeText.TryParseRectangular(size, out var parsedWidth, out var parsedHeight))
        {
            width = parsedWidth;
            height = parsedHeight;
        }

        NumberText.TryParseLoose(_zeta.Text, out var zeta);
        NumberText.TryParseLoose(_opening.Text, out var opening);
        double? flow = null;
        if (NumberText.TryParseLoose(_airflow.Text, out var parsedFlow) && parsedFlow > 0)
            flow = parsedFlow;
        return template with
        {
            CatalogId = _item.Id,
            ElementKind = _item.Kind,
            Shape = _item.Kind == DuctElementKind.Transition ? DuctShape.RectRound : _item.Shape,
            WidthMm = width,
            HeightMm = height,
            DiameterMm = diameter,
            ViewCode = _view.SelectedIndex switch { 1 => "SIDE", 2 => "SECTION", _ => "PLAN" },
            InstallationSymbol = _symbol.Text.Trim(),
            ElementNumber = _number.Text.Trim(),
            AirflowM3h = flow,
            Zeta = zeta,
            OpeningPercent = opening <= 0 ? 100 : opening,
            DisplayName = _name.Text.Trim(),
            CatalogNumber = _catalog.Text.Trim(),
            Producer = string.IsNullOrWhiteSpace(_producer.Text) ? "ogólny" : _producer.Text.Trim(),
            BoqText = _boq.Text.Trim(),
            Countable = _countable.Checked,
            IsTerminal = _item.IsTerminal,
            IsSource = _item.IsSource,
            NominalDropPa = _item.NominalDropPa,
            NominalFlowM3h = _item.NominalFlowM3h,
            ElbowAngleDeg = template.ElbowAngleDeg == 0 ? 90 : template.ElbowAngleDeg
        };
    }

    private void LoadRecord(DuctRecord record)
    {
        var label = record.Shape == DuctShape.Round ? "Ø" + NumberText.Flexible(record.DiameterMm) : NumberText.Flexible(record.WidthMm) + "x" + NumberText.Flexible(record.HeightMm);
        _size.Text = label;
        _view.SelectedIndex = record.ViewCode == "SIDE" ? 1 : record.ViewCode == "SECTION" ? 2 : 0;
        _symbol.Text = record.InstallationSymbol;
        _number.Text = record.ElementNumber;
        _airflow.Text = record.AirflowM3h is > 0 ? NumberText.Flexible(record.AirflowM3h.Value) : "";
        _zeta.Text = record.Zeta.ToString("0.###", CultureInfo.InvariantCulture);
        _opening.Text = record.OpeningPercent.ToString("0", CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(record.DisplayName))
            _name.Text = record.DisplayName;
        if (!string.IsNullOrWhiteSpace(record.CatalogNumber))
            _catalog.Text = record.CatalogNumber;
        if (!string.IsNullOrWhiteSpace(record.Producer))
            _producer.Text = record.Producer;
        _boq.Text = record.BoqText;
        _countable.Checked = record.Countable;
    }

    private static Control Row(string label, Control editor)
    {
        var panel = new Panel { Width = 360, Height = 28 };
        panel.Controls.Add(new Label { Text = label, Left = 0, Top = 6, Width = 150 });
        editor.Left = 160;
        editor.Top = 2;
        panel.Controls.Add(editor);
        return panel;
    }
}
