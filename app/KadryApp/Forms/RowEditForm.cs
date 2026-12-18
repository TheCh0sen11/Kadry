using System.Data;
using System.Globalization;
using KadryApp.Data;

namespace KadryApp.Forms;

/// <summary>Универсальная форма добавления и редактирования записи справочника.</summary>
public sealed class RowEditForm : Form
{
    private sealed class ColInfo
    {
        public string Name = "";
        public string TypeName = "";     // typname
        public string Formatted = "";    // format_type
        public bool NotNull;
        public bool IsSerial;
        public bool IsPk;
        public bool IsEnum;
        public string? RefTable;
        public string? RefColumn;
    }

    private readonly string _table;
    private readonly string _pk;
    private readonly int? _id;
    private readonly List<ColInfo> _cols = new();
    private readonly Dictionary<string, Control> _editors = new();
    private readonly Dictionary<string, CheckBox> _nulls = new();
    private readonly Panel _body = new();
    private readonly string _caption = "";

    public RowEditForm(string table, string pk, int? id)
    {
        _table = table;
        _pk = pk;
        _id = id;

        var ent = Entities.All.FirstOrDefault(e => e.Table == table);
        _caption = ent?.Title ?? table;
        Text = (id == null ? "Добавление записи — " : "Редактирование записи — ") + _caption;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(680, 560);
        MinimumSize = new Size(520, 280);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        LoadColumns();
        BuildUi();
        if (id != null)
        {
            LoadValues();
            // после создания окна привязка списков сбрасывает выбор —
            // повторяем применение значений
            Load += (_, _) => ApplyValues();
        }
    }

    private void LoadColumns()
    {
        var dt = Db.Query("""
            SELECT a.attname                                            AS name,
                   CASE WHEN t.typtype = 'd' THEN bt.typname ELSE t.typname END AS typname,
                   format_type(a.atttypid, a.atttypmod)                  AS formatted,
                   a.attnotnull                                         AS notnull,
                   (a.attidentity <> '' OR coalesce(pg_get_expr(ad.adbin, ad.adrelid), '') LIKE 'nextval%') AS is_serial,
                   EXISTS (SELECT 1 FROM pg_constraint p WHERE p.conrelid = a.attrelid
                            AND p.contype = 'p' AND a.attnum = ANY (p.conkey))   AS is_pk,
                   (t.typtype = 'e')                                    AS is_enum,
                   (SELECT c.confrelid::regclass::text FROM pg_constraint c
                     WHERE c.conrelid = a.attrelid AND c.contype = 'f'
                       AND a.attnum = ANY (c.conkey) LIMIT 1)            AS ref_table,
                   (SELECT fa.attname FROM pg_constraint c
                      JOIN pg_attribute fa ON fa.attrelid = c.confrelid AND fa.attnum = c.confkey[1]
                     WHERE c.conrelid = a.attrelid AND c.contype = 'f'
                       AND a.attnum = ANY (c.conkey) LIMIT 1)            AS ref_column
              FROM pg_attribute a
              JOIN pg_type t ON t.oid = a.atttypid
              LEFT JOIN pg_type bt ON bt.oid = t.typbasetype
              LEFT JOIN pg_attrdef ad ON ad.adrelid = a.attrelid AND ad.adnum = a.attnum
             WHERE a.attrelid = @tbl::regclass AND a.attnum > 0 AND NOT a.attisdropped
             ORDER BY a.attnum
            """, ("tbl", Db.Schema + "." + _table));

        foreach (DataRow r in dt.Rows)
        {
            var c = new ColInfo
            {
                Name = r["name"].ToString()!,
                TypeName = r["typname"].ToString()!,
                Formatted = r["formatted"].ToString()!,
                NotNull = Convert.ToBoolean(r["notnull"]),
                IsSerial = Convert.ToBoolean(r["is_serial"]),
                IsPk = Convert.ToBoolean(r["is_pk"]),
                IsEnum = Convert.ToBoolean(r["is_enum"]),
                RefTable = r["ref_table"] == DBNull.Value ? null : r["ref_table"].ToString()!.Replace("kurs.", ""),
                RefColumn = r["ref_column"] == DBNull.Value ? null : r["ref_column"].ToString()
            };
            _cols.Add(c);
        }
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.FromArgb(60, 84, 108) };
        header.Controls.Add(new Label
        {
            Text = (_id == null ? "Новая запись" : "Изменение записи") + "  ·  " + _caption,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 15)
        });
        Controls.Add(header);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.FromArgb(244, 246, 248) };
        var ok = new Button
        {
            Text = "Сохранить",
            Location = new Point(380, 12),
            Size = new Size(110, 34),
            BackColor = Color.FromArgb(60, 110, 160),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        ok.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) => Save();
        var cancel = new Button
        {
            Text = "Отмена",
            Location = new Point(498, 12),
            Size = new Size(110, 34),
            DialogResult = DialogResult.Cancel
        };
        bottom.Controls.Add(ok);
        bottom.Controls.Add(cancel);
        Controls.Add(bottom);
        CancelButton = cancel;

        _body.Dock = DockStyle.Fill;
        _body.AutoScroll = true;
        _body.Padding = new Padding(14, 10, 14, 10);
        _body.BackColor = Color.White;
        Controls.Add(_body);

        int y = 12;
        foreach (var c in _cols)
        {
            if (c.IsSerial) continue;

            var lbl = new Label
            {
                Text = MainForm.Caption(c.Name) + (c.NotNull ? " *" : ""),
                Location = new Point(14, y + 4),
                Size = new Size(180, 22),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9f)
            };
            _body.Controls.Add(lbl);

            var editor = CreateEditor(c, out var nullBox, out int width);
            editor.Location = new Point(202, y);
            editor.Size = new Size(width, 26);
            editor.Tag = c;
            _body.Controls.Add(editor);
            _editors[c.Name] = editor;

            if (nullBox != null)
            {
                nullBox.Location = new Point(202 + width + 8, y + 3);
                nullBox.Tag = c.Name;
                nullBox.CheckedChanged += (_, _) =>
                {
                    editor.Enabled = !nullBox.Checked;
                    if (nullBox.Checked) ClearEditor(editor);
                };
                _body.Controls.Add(nullBox);
                _nulls[c.Name] = nullBox;
            }

            y += 34;
        }

        int rows = _cols.Count(c => !c.IsSerial);
        int need = 54 + rows * 34 + 76;
        if (need <= 700)
        {
            _body.AutoScroll = false;
            ClientSize = new Size(ClientSize.Width, need);
        }
        // панель с полями должна быть добавлена первой по z-порядку,
        // иначе она перекрывается заголовочной панелью
        Controls.SetChildIndex(_body, 0);
        _body.AutoScrollPosition = new Point(0, 0);

        if (_cols.All(c => c.IsSerial))
            _body.Controls.Add(new Label
            {
                Text = "Таблица не содержит редактируемых столбцов.",
                Location = new Point(14, 12),
                AutoSize = true
            });
    }

    private static void ClearEditor(Control c)
    {
        switch (c)
        {
            case TextBox tb: tb.Text = ""; break;
            case ComboBox cb: cb.SelectedIndex = -1; break;
            case CheckBox ch: ch.Checked = false; break;
        }
    }

    private Control CreateEditor(ColInfo c, out CheckBox? nullBox, out int width)
    {
        nullBox = null;
        width = 340;

        // внешний ключ — выпадающий список
        if (c.RefTable != null && c.RefColumn != null)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            var label = Db.LabelExpression(c.RefTable, c.RefColumn);
            var dt = Db.Query(
                $"SELECT {c.RefColumn} AS id, {label} AS label " +
                $"FROM kurs.{c.RefTable} ORDER BY 2");
            cb.DisplayMember = "label";
            cb.ValueMember = "id";
            cb.DataSource = dt;
            cb.SelectedIndex = -1;
            if (!c.NotNull)
            {
                nullBox = new CheckBox { Text = "не задано", AutoSize = true,
                                         Font = new Font("Segoe UI", 8.5f) };
            }
            return cb;
        }

        // перечисление
        if (c.IsEnum)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cb.Items.AddRange(Db.EnumValues(c.TypeName).ToArray());
            cb.SelectedIndex = -1;
            if (!c.NotNull)
                nullBox = new CheckBox { Text = "не задано", AutoSize = true,
                                         Font = new Font("Segoe UI", 8.5f) };
            return cb;
        }

        // логический
        if (c.TypeName == "bool")
            return new CheckBox { Text = "да", AutoSize = true };

        // дата
        if (c.TypeName is "date" or "timestamp" or "timestamptz")
        {
            var dp = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = c.TypeName == "date" ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm"
            };
            if (!c.NotNull)
                nullBox = new CheckBox { Text = "не задана", AutoSize = true,
                                         Font = new Font("Segoe UI", 8.5f) };
            return dp;
        }

        // числа
        if (c.TypeName is "int2" or "int4" or "int8" or "numeric" or "float4" or "float8")
        {
            var tb = new TextBox { TextAlign = HorizontalAlignment.Right };
            width = 160;
            if (!c.NotNull)
                nullBox = new CheckBox { Text = "не задано", AutoSize = true,
                                         Font = new Font("Segoe UI", 8.5f) };
            return tb;
        }

        // текст
        return new TextBox();
    }

    private DataRow? _row;

    private void LoadValues()
    {
        var dt = Db.Query($"SELECT * FROM kurs.{_table} WHERE {_pk} = @id", ("id", _id));
        if (dt.Rows.Count == 0) return;
        _row = dt.Rows[0];
        ApplyValues();
    }

    /// <summary>
    /// Перенести значения строки в редакторы. Вызывается и при загрузке,
    /// и повторно после показа формы: привязка списков создаётся заново
    /// при создании окна и сбрасывает выбранный элемент на первый.
    /// </summary>
    private void ApplyValues()
    {
        if (_row == null) return;
        var row = _row;

        foreach (var c in _cols)
        {
            if (!_editors.TryGetValue(c.Name, out var ed)) continue;
            var value = row[c.Name];
            var isNull = value == null || value == DBNull.Value;

            if (_nulls.TryGetValue(c.Name, out var nb))
            {
                nb.Checked = isNull;
                ed.Enabled = !isNull;
            }
            if (isNull) continue;

            switch (ed)
            {
                case TextBox tb:
                    tb.Text = c.TypeName is "numeric" or "float4" or "float8"
                        ? Convert.ToDecimal(value).ToString("0.00##", CultureInfo.InvariantCulture)
                        : value.ToString();
                    break;
                case ComboBox cb:
                    SelectComboValue(cb, c, value);
                    break;
                case DateTimePicker dp:
                    dp.Value = Db.ToDate(value);
                    break;
                case CheckBox ch:
                    ch.Checked = Convert.ToBoolean(value);
                    break;
            }
        }
    }

    /// <summary>
    /// Выбрать в списке значение из базы. Основной путь — SelectedValue,
    /// резервный — поиск по столбцу «id» (привязка не всегда готова,
    /// пока форма не показана).
    /// </summary>
    private static void SelectComboValue(ComboBox cb, ColInfo c, object value)
    {
        var idColumn = c.RefTable != null ? "id" : "";
        ComboHelper.Select(cb, idColumn, value);
    }

    private object? ReadValue(ColInfo c)
    {
        var ed = _editors[c.Name];
        if (_nulls.TryGetValue(c.Name, out var nb) && nb.Checked) return null;

        switch (ed)
        {
            case TextBox tb:
                var s = tb.Text.Trim();
                if (s.Length == 0) return null;
                if (c.TypeName is "int2" or "int4" or "int8" or "numeric"
                    or "float4" or "float8")
                {
                    // убираем разделители разрядов и приводим decimal к точке
                    s = s.Replace("\u00A0", "").Replace(" ", "").Replace(",", ".");
                }
                return s;
            case ComboBox cb:
                return ComboHelper.Selected(cb, c.RefTable != null ? "id" : "");
            case DateTimePicker dp:
                return dp.Value;
            case CheckBox ch:
                return ch.Checked;
        }
        return null;
    }

    /// <summary>Установить значение поля (для самопроверки и автотестов).</summary>
    public bool SetEditorText(string column, string text)
    {
        if (!_editors.TryGetValue(column, out var ed)) return false;
        if (ed is TextBox tb) { tb.Text = text; return true; }
        return false;
    }

    /// <summary>Значение, которое будет отправлено в БД (для самопроверки).</summary>
    public string ProbeValue(string column)
    {
        var c = _cols.FirstOrDefault(x => x.Name == column);
        if (c == null || !_editors.ContainsKey(column)) return "<нет поля>";
        var v = ReadValue(c);
        return v == null ? "<NULL>" : v.ToString()!;
    }

    private void Save()
    {
        try
        {
            var names = new List<string>();
            var pars = new List<string>();
            var values = new List<(string, object?)>();

            foreach (var c in _cols)
            {
                if (c.IsSerial) continue;
                if (!_editors.ContainsKey(c.Name)) continue;

                var v = ReadValue(c);
                if (v == null && c.NotNull)
                {
                    MessageBox.Show(this, $"Поле «{c.Name}» обязательно для заполнения.",
                        "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                names.Add(c.Name);
                // явное приведение к типу столбца: значения приходят из
                // текстового поля, а PostgreSQL не выполняет неявных
                // приведений text -> ENUM / домен / numeric
                var placeholder = $"@{c.Name}::{c.Formatted}";
                pars.Add(placeholder);
                values.Add(("@" + c.Name, v));
            }

            string sql;
            if (_id == null)
            {
                sql = $"INSERT INTO kurs.{_table} ({string.Join(", ", names)}) " +
                      $"VALUES ({string.Join(", ", pars)})";
            }
            else
            {
                var sets = names.Select((n, i) => $"{n} = {pars[i]}");
                sql = $"UPDATE kurs.{_table} SET {string.Join(", ", sets)} WHERE {_pk} = @pk_id";
                values.Add(("@pk_id", _id.Value));
            }

            Db.Execute(sql, values.ToArray());
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Не удалось сохранить запись:\n\n" + ex.Message,
                "Ошибка сохранения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
