using System;
using System.Drawing;
using System.Windows.Forms;
using Wentylacja.Core.Calc;
using Wentylacja.Core.Labels;
using Wentylacja.Core.Model;
using Wentylacja.Core.Settings;
using Wentylacja.Core.Sizing;
using Wentylacja.Core.Systems;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace Wentylacja.Ui;

internal sealed class PaletteControl : UserControl
{
    private readonly RadioButton _rectangular = new() { Text = "Prostokątny", AutoSize = true };
    private readonly RadioButton _round = new() { Text = "Okrągły", AutoSize = true };
    private readonly ComboBox _preset = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox _width = new() { Width = 150 };
    private readonly TextBox _height = new() { Width = 150 };
    private readonly ComboBox _diameter = new() { Width = 150 };
    private readonly ComboBox _reducerKind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox _width2 = new() { Width = 150 };
    private readonly TextBox _height2 = new() { Width = 150 };
    private readonly ComboBox _diameter2 = new() { Width = 150 };
    private readonly TextBox _branchSize = new() { Width = 150 };
    private readonly TextBox _system = new() { Width = 150 };
    private readonly ComboBox _kind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly NumericUpDown _color = new() { Minimum = 1, Maximum = 255, Width = 150 };
    private readonly TextBox _airflow = new() { Width = 150 };
    private readonly TextBox _radius = new() { Width = 150 };
    private readonly ComboBox _angle = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox _turn = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox _units = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox _textHeight = new() { Width = 150 };
    private readonly CheckBox _centerline = new() { Text = "Rysuj oś", AutoSize = true };
    private readonly CheckBox _closeEnds = new() { Text = "Zamykaj końce", AutoSize = true };
    private readonly CheckBox _labelSystem = new() { Text = "System na opisie", AutoSize = true };
    private readonly CheckBox _labelFlow = new() { Text = "Przepływ na opisie", AutoSize = true };
    private readonly CheckBox _labelVelocity = new() { Text = "Prędkość na opisie", AutoSize = true };
    private readonly Label _preview = new() { AutoSize = false, Height = 72, Width = 280 };
    private bool _loading;

    public PaletteControl()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = SystemColors.Control;
        Font = new Font(Font.FontFamily, 9f);
        Build();
        LoadFrom(SettingsStore.Current);
    }

    public void LoadFrom(DuctSettings settings)
    {
        _loading = true;
        _rectangular.Checked = settings.Shape != DuctShape.Round;
        _round.Checked = settings.Shape == DuctShape.Round;
        _width.Text = NumberText.Flexible(settings.WidthMm);
        _height.Text = NumberText.Flexible(settings.HeightMm);
        _diameter.Text = NumberText.Flexible(settings.DiameterMm);
        _width2.Text = NumberText.Flexible(settings.Width2Mm);
        _height2.Text = NumberText.Flexible(settings.Height2Mm);
        _diameter2.Text = NumberText.Flexible(settings.Diameter2Mm);
        _branchSize.Text = settings.Shape == DuctShape.Round
            ? NumberText.Flexible(settings.BranchDiameterMm)
            : NumberText.Flexible(settings.BranchWidthMm) + "x" + NumberText.Flexible(settings.BranchHeightMm);
        _system.Text = settings.SystemTag;
        _kind.SelectedIndex = (int)settings.SystemKind;
        _color.Value = SystemPresets.NormalizeAci(settings.LayerColorAci);
        _airflow.Text = settings.AirflowM3h is > 0 ? NumberText.Flexible(settings.AirflowM3h.Value) : "";
        _radius.Text = NumberText.Flexible(settings.ElbowRadiusMm);
        _angle.SelectedIndex = settings.ElbowAngleDeg == 45 ? 1 : 0;
        _turn.SelectedIndex = settings.ElbowTurnLeft ? 0 : 1;
        _units.SelectedIndex = (int)settings.DrawingUnit;
        _textHeight.Text = NumberText.Flexible(settings.TextHeightMm);
        _centerline.Checked = settings.DrawCenterline;
        _closeEnds.Checked = settings.CloseEnds;
        _labelSystem.Checked = settings.LabelSystem;
        _labelFlow.Checked = settings.LabelAirflow;
        _labelVelocity.Checked = settings.LabelVelocity;
        _reducerKind.SelectedIndex = (int)settings.ReducerShape;
        _loading = false;
        UpdatePreview();
    }

    private void Build()
    {
        _preset.Items.AddRange(new object[]
        {
            "(własny)",
            "200x100",
            "250x150",
            "300x150",
            "400x200",
            "500x250",
            "600x300",
            "800x400",
            "1000x500",
            "1200x600"
        });
        _preset.SelectedIndex = 0;
        foreach (var size in RoundSizeSeries.Standard)
        {
            var text = NumberText.Flexible(size);
            _diameter.Items.Add(text);
            _diameter2.Items.Add(text);
        }

        _diameter.DropDownStyle = ComboBoxStyle.DropDown;
        _diameter2.DropDownStyle = ComboBoxStyle.DropDown;
        _kind.Items.AddRange(new object[] { "Nawiew", "Wywiew", "Wyciąg", "Inne" });
        _reducerKind.Items.AddRange(new object[] { "Prostokąt–prostokąt", "Koło–koło", "Prostokąt–koło" });
        _angle.Items.AddRange(new object[] { "90°", "45°" });
        _turn.Items.AddRange(new object[] { "W lewo", "W prawo" });
        _units.Items.AddRange(new object[] { "Rysunek w mm", "Rysunek w cm", "Rysunek w m" });
        _preview.TextAlign = ContentAlignment.TopLeft;

        var root = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(8),
            Width = 310
        };

        root.Controls.Add(Group("Kształt", _rectangular, _round));
        root.Controls.Add(Group(
            "Wymiar [mm]",
            Row("Typowy", _preset),
            Row("Szerokość", _width),
            Row("Wysokość", _height),
            Row("Średnica", _diameter)));
        root.Controls.Add(Group(
            "System",
            Row("Oznaczenie", _system),
            Row("Rodzaj", _kind),
            Row("Kolor ACI", _color),
            ButtonRow("Nawiew N1", () => ApplyPreset(SystemKind.Nawiew), "Wywiew W1", () => ApplyPreset(SystemKind.Wywiew), "Wyciąg EF1", () => ApplyPreset(SystemKind.Wyciag))));
        root.Controls.Add(Group(
            "Przepływ i opis",
            Row("m³/h", _airflow),
            _labelSystem,
            _labelFlow,
            _labelVelocity,
            _preview));
        root.Controls.Add(Group(
            "Rysowanie",
            Row("Promień osi", _radius),
            Row("Kolano", _angle),
            Row("Zwrot", _turn),
            Row("Jednostka", _units),
            Row("Tekst [mm]", _textHeight),
            _centerline,
            _closeEnds));
        root.Controls.Add(Group(
            "Kształtki — drugi wymiar",
            Row("Redukcja", _reducerKind),
            Row("Szer. końc.", _width2),
            Row("Wys. końc.", _height2),
            Row("Śr. końc.", _diameter2),
            Row("Odgałęzienie", _branchSize)));
        root.Controls.Add(CommandButton("Rysuj kanał", () => Send(CurrentShape() == DuctShape.Round ? "KANALO" : "KANALP")));
        root.Controls.Add(CommandButton("Kolano", () => Send("KOLANO")));
        root.Controls.Add(CommandButton("Trójnik", () => Send("TROJNIK")));
        root.Controls.Add(CommandButton("Redukcja", () => Send("REDUKCJA")));
        root.Controls.Add(CommandButton("Zaślepka", () => Send("ZASLEPKA")));
        root.Controls.Add(CommandButton("Zestawienie", () => Send("ZESTAWIENIE")));
        root.Controls.Add(CommandButton("Eksport CSV", () => Send("WENTCSV")));

        Controls.Add(root);
        Wire();
    }

    private void Wire()
    {
        _rectangular.CheckedChanged += (_, _) => UpdatePreview();
        _round.CheckedChanged += (_, _) => UpdatePreview();
        _preset.SelectedIndexChanged += (_, _) =>
        {
            if (_loading || _preset.SelectedIndex <= 0)
                return;
            if (!SizeText.TryParseRectangular(_preset.SelectedItem?.ToString(), out var width, out var height))
                return;
            _loading = true;
            _width.Text = NumberText.Flexible(width);
            _height.Text = NumberText.Flexible(height);
            _rectangular.Checked = true;
            _loading = false;
            UpdatePreview();
        };
        _kind.SelectedIndexChanged += (_, _) =>
        {
            if (_loading)
                return;
            var kind = SelectedKind();
            _color.Value = SystemPresets.DefaultColor(kind);
            if (string.IsNullOrWhiteSpace(_system.Text) || IsDefaultTag(_system.Text))
                _system.Text = SystemPresets.DefaultTag(kind);
            UpdatePreview();
        };
        foreach (var control in new Control[] { _width, _height, _diameter, _airflow, _radius, _system, _width2, _height2, _diameter2, _branchSize, _textHeight })
            control.TextChanged += (_, _) => UpdatePreview();
        _color.ValueChanged += (_, _) => UpdatePreview();
        _centerline.CheckedChanged += (_, _) => UpdatePreview();
        _closeEnds.CheckedChanged += (_, _) => UpdatePreview();
        _labelSystem.CheckedChanged += (_, _) => UpdatePreview();
        _labelFlow.CheckedChanged += (_, _) => UpdatePreview();
        _labelVelocity.CheckedChanged += (_, _) => UpdatePreview();
        _reducerKind.SelectedIndexChanged += (_, _) => UpdatePreview();
        _angle.SelectedIndexChanged += (_, _) => UpdatePreview();
        _turn.SelectedIndexChanged += (_, _) => UpdatePreview();
        _units.SelectedIndexChanged += (_, _) => UpdatePreview();
    }

    private void ApplyPreset(SystemKind kind)
    {
        _loading = true;
        _kind.SelectedIndex = (int)kind;
        _system.Text = SystemPresets.DefaultTag(kind);
        _color.Value = SystemPresets.DefaultColor(kind);
        _loading = false;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_loading)
            return;
        var rectangular = _rectangular.Checked;
        _width.Enabled = rectangular;
        _height.Enabled = rectangular;
        _preset.Enabled = rectangular;
        _diameter.Enabled = !rectangular;

        if (!TryRead(out var settings, out var error))
        {
            _preview.Text = error;
            return;
        }

        SettingsStore.Current = settings;
        var record = new DuctRecord
        {
            SystemTag = LayerNames.SanitizeTag(settings.SystemTag),
            Shape = settings.Shape == DuctShape.Round ? DuctShape.Round : DuctShape.Rectangular,
            WidthMm = settings.WidthMm,
            HeightMm = settings.HeightMm,
            DiameterMm = settings.DiameterMm,
            AirflowM3h = settings.AirflowM3h,
            ElementKind = DuctElementKind.Run
        };
        var velocity = AirflowMath.TryVelocity(record, out var speed)
            ? NumberText.Fixed(speed, 2) + " m/s"
            : "—";
        var series = settings.Shape == DuctShape.Round && !RoundSizeSeries.IsStandard(settings.DiameterMm)
            ? "\r\nŚrednica spoza typoszeregu (najbliższa Ø" + NumberText.Flexible(RoundSizeSeries.Nearest(settings.DiameterMm)) + ")."
            : "";
        _preview.Text = "Warstwa: " + LayerNames.ForSystem(settings.SystemTag)
            + "\r\nOpis: " + LabelText.Build(record, new LabelOptions
            {
                IncludeSystem = settings.LabelSystem,
                IncludeAirflow = settings.LabelAirflow,
                IncludeVelocity = settings.LabelVelocity
            })
            + "\r\nPrędkość: " + velocity + series;
    }

    private bool TryRead(out DuctSettings settings, out string error)
    {
        settings = SettingsStore.Current.Clone();
        error = "";
        settings.Shape = _round.Checked ? DuctShape.Round : DuctShape.Rectangular;
        settings.SystemTag = _system.Text.Trim();
        settings.SystemKind = SelectedKind();
        settings.LayerColorAci = (short)_color.Value;
        settings.DrawCenterline = _centerline.Checked;
        settings.CloseEnds = _closeEnds.Checked;
        settings.LabelSystem = _labelSystem.Checked;
        settings.LabelAirflow = _labelFlow.Checked;
        settings.LabelVelocity = _labelVelocity.Checked;
        settings.ElbowAngleDeg = _angle.SelectedIndex == 1 ? 45 : 90;
        settings.ElbowTurnLeft = _turn.SelectedIndex != 1;
        settings.DrawingUnit = (DrawingUnit)Math.Max(0, _units.SelectedIndex);
        settings.ReducerShape = (ReducerShape)Math.Max(0, _reducerKind.SelectedIndex);

        if (settings.Shape == DuctShape.Round)
        {
            if (!SizeText.TryParseDiameter(_diameter.Text, out var diameter))
            {
                error = "Podaj średnicę, np. 250.";
                return false;
            }

            settings.DiameterMm = diameter;
        }
        else
        {
            if (!NumberText.TryParseLoose(_width.Text, out var width) || !NumberText.TryParseLoose(_height.Text, out var height) || width <= 0 || height <= 0)
            {
                error = "Podaj szerokość i wysokość w mm, np. 400 i 200.";
                return false;
            }

            settings.WidthMm = width;
            settings.HeightMm = height;
        }

        if (!NumberText.TryParseLoose(_radius.Text, out var radius) || radius < 0)
        {
            error = "Promień osi nie może być ujemny. 0 = ostry narożnik.";
            return false;
        }

        settings.ElbowRadiusMm = radius;
        if (string.IsNullOrWhiteSpace(_airflow.Text))
            settings.AirflowM3h = null;
        else if (!NumberText.TryParseLoose(_airflow.Text, out var flow) || flow < 0)
        {
            error = "Przepływ podaj w m³/h albo zostaw puste.";
            return false;
        }
        else
            settings.AirflowM3h = flow > 0 ? flow : null;

        if (!NumberText.TryParseLoose(_textHeight.Text, out var textHeight) || textHeight <= 0)
        {
            error = "Wysokość tekstu musi być większa od zera.";
            return false;
        }

        settings.TextHeightMm = textHeight;
        if (NumberText.TryParseLoose(_width2.Text, out var width2) && width2 > 0)
            settings.Width2Mm = width2;
        if (NumberText.TryParseLoose(_height2.Text, out var height2) && height2 > 0)
            settings.Height2Mm = height2;
        if (SizeText.TryParseDiameter(_diameter2.Text, out var diameter2))
            settings.Diameter2Mm = diameter2;
        ReadBranch(settings);
        if (string.IsNullOrWhiteSpace(settings.SystemTag))
        {
            error = "Podaj oznaczenie systemu, np. N1.";
            return false;
        }

        return true;
    }

    private void ReadBranch(DuctSettings settings)
    {
        if (settings.Shape == DuctShape.Round)
        {
            if (SizeText.TryParseDiameter(_branchSize.Text, out var diameter))
                settings.BranchDiameterMm = diameter;
            return;
        }

        if (SizeText.TryParseRectangular(_branchSize.Text, out var width, out var height))
        {
            settings.BranchWidthMm = width;
            settings.BranchHeightMm = height;
        }
    }

    private void Send(string command)
    {
        if (!TryRead(out var settings, out var error))
        {
            MessageBox.Show(this, error, "Wentylacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SettingsStore.Replace(settings);
        var document = AcadApp.DocumentManager.MdiActiveDocument;
        if (document == null)
        {
            MessageBox.Show(this, "Brak aktywnego rysunku.", "Wentylacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        document.SendStringToExecute(command + " ", true, false, false);
    }

    private DuctShape CurrentShape() => _round.Checked ? DuctShape.Round : DuctShape.Rectangular;

    private SystemKind SelectedKind() => _kind.SelectedIndex switch
    {
        1 => SystemKind.Wywiew,
        2 => SystemKind.Wyciag,
        3 => SystemKind.Inne,
        _ => SystemKind.Nawiew
    };

    private static bool IsDefaultTag(string tag) =>
        tag.Equals("N1", StringComparison.OrdinalIgnoreCase)
        || tag.Equals("W1", StringComparison.OrdinalIgnoreCase)
        || tag.Equals("EF1", StringComparison.OrdinalIgnoreCase)
        || tag.Equals("S1", StringComparison.OrdinalIgnoreCase);

    private static GroupBox Group(string title, params Control[] rows)
    {
        var inner = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(4),
            Width = 292
        };
        foreach (var row in rows)
            inner.Controls.Add(row);
        return new GroupBox
        {
            Text = title,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Width = 300,
            Padding = new Padding(6),
            Controls = { inner }
        };
    }

    private static Control Row(string label, Control editor)
    {
        var panel = new Panel { Width = 284, Height = 28 };
        panel.Controls.Add(new Label
        {
            Text = label,
            AutoSize = false,
            Width = 110,
            Height = 22,
            Left = 0,
            Top = 4,
            TextAlign = ContentAlignment.MiddleLeft
        });
        editor.Left = 114;
        editor.Top = 2;
        editor.Width = 160;
        panel.Controls.Add(editor);
        return panel;
    }

    private static Control ButtonRow(string a, Action actionA, string b, Action actionB, string c, Action actionC)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Width = 284,
            Height = 64
        };
        panel.Controls.Add(SmallButton(a, actionA));
        panel.Controls.Add(SmallButton(b, actionB));
        panel.Controls.Add(SmallButton(c, actionC));
        return panel;
    }

    private static Button SmallButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 26, Margin = new Padding(0, 0, 4, 4) };
        button.Click += (_, _) => action();
        return button;
    }

    private static Button CommandButton(string text, Action action)
    {
        var button = new Button { Text = text, Width = 280, Height = 28, Margin = new Padding(0, 2, 0, 2) };
        button.Click += (_, _) => action();
        return button;
    }
}
