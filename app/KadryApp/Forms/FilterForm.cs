using System.Data;
using System.Globalization;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Форма фильтрации записей текущей таблицы.</summary>
public sealed class FilterForm : Form
{
    private readonly DataTable _table;
    private readonly ComboBox _column = new();
    private readonly ComboBox _condition = new();
    private readonly ComboBox _value = new();
    private readonly Label _preview = new();

    public string FilterExpression { get; private set; } = "";

    private static readonly (string Title, string Op, bool IsLike)[] Conditions =
    {
        ("равно",                     "=",          false),
        ("не равно",                  "<>",         false),
        ("больше или равно",          ">=",         false),
        ("больше",                    ">",          false),
        ("меньше или равно",          "<=",         false),
        ("меньше",                    "<",          false),
        ("содержит",                  "LIKE",       true),
        ("не содержит",               "NOT LIKE",   true),
        ("начинается с",              "LIKE",       true),
        ("не начинается с",           "NOT LIKE",   true),
        ("заканчивается на",          "LIKE",       true),
        ("не заканчивается на",       "NOT LIKE",   true),
    };

    public FilterForm(DataTable table, string current)
    {
        _table = table;
        Text = "Фильтрация записей";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(560, 300);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = "Условие фильтрации",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 12)
        });
        Controls.Add(header);

        Controls.Add(new Label { Text = "Поле:", Location = new Point(20, 68), AutoSize = true });
        _column.Location = new Point(130, 64);
        _column.Size = new Size(390, 26);
        _column.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_column);

        Controls.Add(new Label { Text = "Условие:", Location = new Point(20, 108), AutoSize = true });
        _condition.Location = new Point(130, 104);
        _condition.Size = new Size(240, 26);
        _condition.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_condition);

        Controls.Add(new Label { Text = "Значение:", Location = new Point(20, 148), AutoSize = true });
        _value.Location = new Point(130, 144);
        _value.Size = new Size(390, 26);
        _value.DropDownStyle = ComboBoxStyle.DropDown;
        Controls.Add(_value);

        _preview.Location = new Point(20, 186);
        _preview.Size = new Size(520, 40);
        _preview.ForeColor = Color.FromArgb(60, 84, 108);
        _preview.Font = new Font("Consolas", 9f);
        Controls.Add(_preview);

        var ok = new Button
        {
            Text = "Применить",
            Location = new Point(310, 244),
            Size = new Size(110, 34),
            BackColor = Color.FromArgb(60, 110, 160),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        ok.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) => Apply();
        Controls.Add(ok);

        var cancel = new Button
        {
            Text = "Отмена",
            Location = new Point(428, 244),
            Size = new Size(110, 34),
            DialogResult = DialogResult.Cancel
        };
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;

        foreach (DataColumn c in _table.Columns)
            if (!c.ColumnName.StartsWith("id_"))
                _column.Items.Add(MainForm.Caption(c.ColumnName));

        foreach (var c in Conditions) _condition.Items.Add(c.Title);
        _condition.SelectedIndex = 6;

        _column.SelectedIndexChanged += (_, _) => LoadValues();
        _condition.SelectedIndexChanged += (_, _) => UpdatePreview();
        _value.TextChanged += (_, _) => UpdatePreview();

        if (_column.Items.Count > 0) _column.SelectedIndex = 0;

        if (!string.IsNullOrEmpty(current))
        {
            var info = new Label
            {
                Text = "Действует фильтр: " + current,
                Location = new Point(20, 226),
                Size = new Size(280, 20),
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8f)
            };
            Controls.Add(info);
        }
    }

    private void LoadValues()
    {
        _value.Items.Clear();
        _value.Text = "";
        if (_column.SelectedItem == null) return;
        var name = RealColumn(_column.SelectedItem.ToString()!);
        try
        {
            var dt = Db.Query(
                $"SELECT DISTINCT {Quote(name)}::text AS v FROM (SELECT * FROM ({BuildSource()}) s) t " +
                $"WHERE {Quote(name)} IS NOT NULL ORDER BY 1 LIMIT 200");
            foreach (DataRow r in dt.Rows) _value.Items.Add(r[0].ToString());
        }
        catch
        {
            // список подсказок не критичен
        }
        UpdatePreview();
    }

    private string BuildSource()
    {
        var ent = Data.Entities.All.FirstOrDefault(
            e => e.View == _table.TableName || e.Table == _table.TableName);
        return $"SELECT * FROM kurs.{_table.TableName}";
    }

    private string RealColumn(string caption)
    {
        foreach (DataColumn c in _table.Columns)
            if (MainForm.Caption(c.ColumnName) == caption) return c.ColumnName;
        return caption;
    }

    private static string Quote(string c) => "[" + c.Replace("]", "]]") + "]";

    private void UpdatePreview()
    {
        _preview.Text = BuildExpression();
    }

    private string BuildExpression()
    {
        if (_column.SelectedItem == null || _condition.SelectedIndex < 0) return "";
        var col = RealColumn(_column.SelectedItem.ToString()!);
        var cond = Conditions[_condition.SelectedIndex];
        var raw = _value.Text;

        if (string.IsNullOrWhiteSpace(raw) && !cond.IsLike) return "";

        string operand;
        var type = _table.Columns[col]?.DataType ?? typeof(string);
        var isNumeric = type == typeof(int) || type == typeof(long) ||
                        type == typeof(decimal) || type == typeof(double) ||
                        type == typeof(short) || type == typeof(float);
        var isDate = type == typeof(DateTime) || type == typeof(DateOnly);

        if (isDate && DateTime.TryParse(raw, out var d))
            operand = "#" + d.ToString("MM/dd/yyyy HH:mm:ss") + "#";
        else if (isNumeric && TryParseNumber(raw, out var num))
            operand = num.ToString(CultureInfo.InvariantCulture);
        else
            operand = "'" + raw.Replace("'", "''") + "'";

        // «содержит» применимо только к строкам: для чисел и дат
        // приводим значение к строке функцией Convert
        if (cond.IsLike)
        {
            var pattern = _condition.SelectedIndex switch
            {
                6 or 7 => "%" + raw + "%",
                8 or 9 => raw + "%",
                _ => "%" + raw
            };
            var target = (isNumeric || isDate)
                ? $"Convert({Quote(col)}, 'System.String')"
                : Quote(col);
            return $"{target} {cond.Op} '{pattern.Replace("'", "''")}'";
        }

        return $"{Quote(col)} {cond.Op} {operand}";
    }

    /// <summary>Число из поля ввода: допускается и точка, и запятая.</summary>
    private static bool TryParseNumber(string raw, out decimal value)
    {
        var s = raw.Replace("\u00A0", "").Replace(" ", "");
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value)
            || decimal.TryParse(s, NumberStyles.Any,
                                new CultureInfo("ru-RU"), out value);
    }

    /// <summary>Готовое выражение фильтра (для самопроверки).</summary>
    public string ProbeExpression() => BuildExpression();

    private void Apply()
    {
        var expr = BuildExpression();
        if (expr.Length == 0)
        {
            MessageBox.Show(this, "Укажите значение для фильтрации.", "Фильтрация",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        FilterExpression = expr;
        DialogResult = DialogResult.OK;
        Close();
    }

    public void ShotFill(string column, int conditionIndex, string value)
    {
        var caption = MainForm.Caption(column);
        if (_column.Items.Contains(caption)) _column.SelectedItem = caption;
        if (conditionIndex >= 0 && conditionIndex < _condition.Items.Count)
            _condition.SelectedIndex = conditionIndex;
        _value.Text = value;
        UpdatePreview();
    }
}
